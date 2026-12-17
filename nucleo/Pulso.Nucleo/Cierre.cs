using System.Security.Cryptography;
using System.Text;

namespace Pulso.Nucleo;

/// <summary>
/// «Pulso.exe --cerrar» pide al Pulso abierto desde la misma carpeta que se cierre solo (lo usan el
/// desinstalador y el instalador de Windows). Una señal con nombre por carpeta de instalacion: no
/// cierra otro Pulso (una copia aislada, una compilacion de desarrollo) ni depende de comparar
/// rutas. La instancia abierta espera la señal sin hilo propio ni CPU (RegisterWaitForSingleObject).
/// Solo Windows (las señales con nombre de .NET no existen en Linux ni macOS).
/// </summary>
public static class Cierre
{
    /// <summary>El nombre de la señal para una carpeta (minusculas, sin separador final).</summary>
    public static string Nombre(string carpeta)
    {
        var normal = Path.GetFullPath(carpeta).TrimEnd('\\', '/').ToLowerInvariant();
        return @"Local\VillarJA.Pulso.Cerrar." + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normal)))[..16];
    }

    /// <summary>La instancia abierta escucha; al llegar la señal llama a <paramref name="cerrar"/> una vez.</summary>
    public static IDisposable? Escuchar(Action cerrar, string? carpeta = null)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var senal = new EventWaitHandle(false, EventResetMode.ManualReset, Nombre(carpeta ?? AppContext.BaseDirectory));
        var espera = ThreadPool.RegisterWaitForSingleObject(senal, (_, _) => cerrar(), null, Timeout.Infinite, executeOnlyOnce: true);
        return new Oyente(senal, espera);
    }

    /// <summary>
    /// Pide el cierre y espera a que la instancia suelte la señal (hasta <paramref name="plazo"/>).
    /// True si habia una abierta y se cerro; false si no habia ninguna o no se cerro a tiempo.
    /// </summary>
    public static bool Pedir(TimeSpan plazo, string? carpeta = null)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var nombre = Nombre(carpeta ?? AppContext.BaseDirectory);
        if (!EventWaitHandle.TryOpenExisting(nombre, out var senal)) return false;
        using (senal) senal.Set();
        var hasta = DateTime.UtcNow + plazo;
        while (DateTime.UtcNow < hasta)
        {
            if (!EventWaitHandle.TryOpenExisting(nombre, out var sigue)) return true;
            sigue.Dispose();
            Thread.Sleep(100);
        }
        return false;
    }

    sealed class Oyente(EventWaitHandle senal, RegisteredWaitHandle espera) : IDisposable
    {
        public void Dispose()
        {
            espera.Unregister(null);
            senal.Dispose();
        }
    }
}
