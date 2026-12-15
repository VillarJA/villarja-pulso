using System.Diagnostics;

namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Un servicio con limites de uso (Claude Code, Codex, uno por archivo…). Cada uno sabe leer su
/// dato y avisa con <see cref="Cambio"/>; el widget no sabe de donde sale.
/// </summary>
public interface IProveedor : IDisposable
{
    string Id { get; }
    string Nombre { get; }
    /// <summary>Duracion de la ventana corta (para el ritmo): 5 h en Claude y Codex.</summary>
    TimeSpan VentanaCorta { get; }
    /// <summary>Como lo cuenta su propia app (para la medida «como cada servicio»).</summary>
    Medida MedidaNativa { get; }
    Lectura Actual { get; }
    event Action<Lectura>? Cambio;
    void Iniciar();
    /// <summary>Lee ya (menu «Actualizar ahora»). En Claude puede lanzar la sonda.</summary>
    Task Actualizar();
}

public abstract class ProveedorBase : IProveedor
{
    readonly Lock _cerrojo = new();

    protected ProveedorBase(string id, string nombre)
    {
        Id = id;
        Nombre = nombre;
        Actual = Lectura.Vacia(id, nombre);
    }

    public string Id { get; }
    public string Nombre { get; protected set; }
    public virtual TimeSpan VentanaCorta => TimeSpan.FromHours(5);
    public virtual Medida MedidaNativa => Medida.Queda;
    public Lectura Actual { get; private set; }
    public event Action<Lectura>? Cambio;

    public abstract void Iniciar();
    public abstract Task Actualizar();

    /// <summary>Publica un dato nuevo. Si ya hay uno mas reciente (de otra fuente), se ignora.</summary>
    protected void Publicar(Uso uso)
    {
        lock (_cerrojo)
        {
            if (Actual.Uso is { } previo && previo.Leido > uso.Leido) return;
            Actual = new Lectura(Id, Nombre, EstadoLectura.Ok, uso);
        }
        Cambio?.Invoke(Actual);
    }

    /// <summary>Marca un error sin perder el ultimo dato bueno.</summary>
    protected void Fallo(string mensaje)
    {
        lock (_cerrojo) Actual = Actual with { Estado = EstadoLectura.Error, Mensaje = mensaje };
        Registro.Escribir(Id, mensaje);
        Cambio?.Invoke(Actual);
    }

    /// <summary>Sin datos todavia, con una pista de que hacer.</summary>
    protected void SinDatos(string mensaje)
    {
        lock (_cerrojo)
        {
            if (Actual.Uso is not null) return;
            Actual = Lectura.Vacia(Id, Nombre, mensaje);
        }
        Cambio?.Invoke(Actual);
    }

    public virtual void Dispose() { }
}

/// <summary>
/// Lanza un programa corto (por su ruta completa, ver Ejecutables), le escribe lineas y lee su salida.
/// Sin interprete de ordenes: los argumentos van sueltos y nada se interpreta. Solo los .cmd de npm
/// (Windows) pasan por cmd.exe, que es la unica forma de lanzarlos; sus argumentos son textos fijos
/// de Pulso (lo unico variable, el modelo, se valida antes con Config.ModeloValido).
/// </summary>
public static class ProcesoCorto
{
    static ProcessStartInfo Inicio(string exe, IReadOnlyList<string> args, string carpeta)
    {
        Directory.CreateDirectory(carpeta);
        var esCmd = OperatingSystem.IsWindows() && (exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || exe.EndsWith(".bat", StringComparison.OrdinalIgnoreCase));
        var psi = new ProcessStartInfo(esCmd ? Path.Combine(Environment.SystemDirectory, "cmd.exe") : exe)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = carpeta,
        };
        if (esCmd) psi.Arguments = "/d /s /c \"" + string.Join(' ', [Citar(exe), .. args.Select(Citar)]) + "\"";
        else foreach (var a in args) psi.ArgumentList.Add(a);
        return psi;
    }

    /// <summary>Entre comillas si hace falta (para la linea de cmd.exe; los textos son de Pulso).</summary>
    static string Citar(string a) => a.Length > 0 && a.IndexOfAny([' ', '\t', '"', '&', '|', '<', '>', '^']) < 0 ? a : "\"" + a.Replace("\"", "\\\"") + "\"";

    /// <param name="alLeer">Recibe cada linea JSON; devuelve true para terminar ya.</param>
    /// <param name="alEmpezar">Escribe en la entrada del proceso al arrancar.</param>
    public static async Task<bool> Correr(string exe, IReadOnlyList<string> args, string carpeta, TimeSpan limite,
        Func<string, StreamWriter, Task<bool>> alLeer, Func<StreamWriter, Task>? alEmpezar = null)
    {
        using var p = Process.Start(Inicio(exe, args, carpeta)) ?? throw new InvalidOperationException($"No arranca: {exe}");
        p.ErrorDataReceived += (_, _) => { };
        p.BeginErrorReadLine();
        using var tope = new CancellationTokenSource(limite);
        try
        {
            if (alEmpezar is not null) { await alEmpezar(p.StandardInput); await p.StandardInput.FlushAsync(); }
            while (true)
            {
                var linea = await p.StandardOutput.ReadLineAsync(tope.Token);
                if (linea is null) return false;
                if (linea.Length == 0 || linea[0] != '{') continue;
                if (await alLeer(linea, p.StandardInput)) return true;
            }
        }
        catch (OperationCanceledException) { return false; }
        finally
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
        }
    }

    /// <summary>Toda la salida del programa (como mucho 1 MB), o null si no termina a tiempo.</summary>
    public static async Task<string?> Salida(string exe, IReadOnlyList<string> args, string carpeta, TimeSpan limite)
    {
        using var p = Process.Start(Inicio(exe, args, carpeta)) ?? throw new InvalidOperationException($"No arranca: {exe}");
        p.StandardInput.Close();
        p.ErrorDataReceived += (_, _) => { };
        p.BeginErrorReadLine();
        using var tope = new CancellationTokenSource(limite);
        try
        {
            var texto = new System.Text.StringBuilder();
            var bufer = new char[8192];
            int n;
            while ((n = await p.StandardOutput.ReadAsync(bufer.AsMemory(), tope.Token)) > 0)
            {
                texto.Append(bufer, 0, n);
                if (texto.Length > 1024 * 1024) return null;
            }
            await p.WaitForExitAsync(tope.Token);
            return texto.ToString();
        }
        catch (OperationCanceledException) { return null; }
        finally
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
        }
    }
}
