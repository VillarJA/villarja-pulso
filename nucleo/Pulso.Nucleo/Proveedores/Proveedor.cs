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

/// <summary>Lanza un comando corto (cmd /c), le escribe lineas y lee su salida linea a linea.</summary>
public static class ProcesoCorto
{
    /// <param name="alLeer">Recibe cada linea; devuelve true para terminar ya.</param>
    /// <param name="alEmpezar">Escribe en la entrada del proceso al arrancar.</param>
    public static async Task<bool> Correr(string comando, string carpeta, TimeSpan limite,
        Func<string, StreamWriter, Task<bool>> alLeer, Func<StreamWriter, Task>? alEmpezar = null)
    {
        Directory.CreateDirectory(carpeta);
        // Por el interprete de ordenes para encontrar `claude`/`codex` en el PATH (en Windows son .cmd).
        // `comando` es siempre un texto fijo de Pulso; lo unico variable (el modelo) se valida antes.
        var psi = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = carpeta,
        };
        if (OperatingSystem.IsWindows()) psi.Arguments = $"/d /c {comando}";
        else { psi.ArgumentList.Add("-c"); psi.ArgumentList.Add(comando); }
        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"No arranca: {comando}");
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
}
