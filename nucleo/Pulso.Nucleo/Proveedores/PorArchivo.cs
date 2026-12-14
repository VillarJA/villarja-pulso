using System.Text.Json;

namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Proveedor que lee un JSON de %LOCALAPPDATA%\VillarJA\Pulso\proveedores\&lt;id&gt;.json. Cualquier
/// herramienta (un script para Gemini, otro servicio) puede alimentar a Pulso escribiendo ese
/// archivo con el formato de docs/proveedores.md, sin recompilar el widget.
/// </summary>
public sealed class PorArchivo : ProveedorBase
{
    readonly string _ruta;
    FileSystemWatcher? _vigia;
    Timer? _rebote;

    public PorArchivo(string ruta) : base(Path.GetFileNameWithoutExtension(ruta).ToLowerInvariant(), Path.GetFileNameWithoutExtension(ruta)) => _ruta = ruta;

    /// <summary>Duracion de la ventana corta segun su etiqueta («día», «5 h»…); por defecto 24 h.</summary>
    public override TimeSpan VentanaCorta => (Actual.Uso?.Corta?.Ventana ?? "").ToLowerInvariant() switch
    {
        "5 h" or "5h" => TimeSpan.FromHours(5),
        "hora" or "1 h" => TimeSpan.FromHours(1),
        "semana" => TimeSpan.FromDays(7),
        "mes" => TimeSpan.FromDays(30),
        _ => TimeSpan.FromDays(1),
    };

    public static IEnumerable<string> Archivos() =>
        Directory.Exists(Rutas.ProveedoresPorArchivo) ? Directory.EnumerateFiles(Rutas.ProveedoresPorArchivo, "*.json") : [];

    public override void Iniciar()
    {
        _vigia = new FileSystemWatcher(Path.GetDirectoryName(_ruta)!, Path.GetFileName(_ruta))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        _vigia.Changed += (_, _) => Rebotar();
        _vigia.Created += (_, _) => Rebotar();
        _vigia.Renamed += (_, _) => Rebotar();
        _ = Actualizar();
    }

    void Rebotar()
    {
        _rebote?.Dispose();
        _rebote = new Timer(_ => _ = Actualizar(), null, TimeSpan.FromMilliseconds(400), Timeout.InfiniteTimeSpan);
    }

    public override Task Actualizar()
    {
        try
        {
            if (!File.Exists(_ruta)) { SinDatos("Esperando el archivo"); return Task.CompletedTask; }
            using var fs = new FileStream(_ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var lector = new StreamReader(fs);
            var r = Analizar.Archivo(lector.ReadToEnd(), new DateTimeOffset(File.GetLastWriteTimeUtc(_ruta)));
            if (r is null) { Fallo("Archivo sin ventanas reconocibles"); return Task.CompletedTask; }
            Nombre = r.Value.Nombre;
            Publicar(r.Value.Uso);
        }
        catch (Exception e) when (e is IOException or JsonException) { Fallo($"Archivo ilegible: {e.Message}"); }
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _vigia?.Dispose();
        _rebote?.Dispose();
    }
}
