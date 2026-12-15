using System.Text.Json;

namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Codex: `codex app-server` (JSON-RPC por stdio, account/rateLimits/read) con la sesion que Codex
/// ya tiene; el proceso vive solo lo que dura la consulta. Si falla, el ultimo `rate_limits` de
/// ~/.codex/sessions. Consulta cada pocos minutos y unos segundos despues de que Codex escriba.
/// </summary>
public sealed class Codex(TimeSpan cada) : ProveedorBase("codex", "Codex")
{
    Timer? _reloj, _rebote;
    FileSystemWatcher? _vigia;
    readonly SemaphoreSlim _uno = new(1, 1);
    DateTime _ultima = DateTime.MinValue;

    public override void Iniciar()
    {
        SinDatos("Leyendo Codex…");
        _reloj = new Timer(_ => _ = Actualizar(), null, TimeSpan.FromSeconds(2), cada);
        if (!Directory.Exists(Rutas.CodexSesiones)) return;
        _vigia = new FileSystemWatcher(Rutas.CodexSesiones, "*.jsonl")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        _vigia.Changed += (_, _) => Rebotar();
        _vigia.Created += (_, _) => Rebotar();
    }

    // Codex escribe sin parar mientras trabaja: como mucho una consulta cada 30 s (no se espera a
    // que haya calma, que no llega).
    int _pendiente;
    void Rebotar()
    {
        if (Interlocked.Exchange(ref _pendiente, 1) == 1) return;
        _rebote?.Dispose();
        _rebote = new Timer(_ =>
        {
            Interlocked.Exchange(ref _pendiente, 0);
            if (DateTime.UtcNow - _ultima > TimeSpan.FromSeconds(30)) _ = Actualizar();
        }, null, TimeSpan.FromSeconds(8), Timeout.InfiniteTimeSpan);
    }

    public override async Task Actualizar()
    {
        if (!await _uno.WaitAsync(0)) return;
        try
        {
            _ultima = DateTime.UtcNow;
            // codex del PATH o el de la app de escritorio, las extensiones… (Ejecutables). Sin Codex
            // instalado no se lanza nada ni se repite «no responde»: se usa su registro si lo hay.
            var exe = Ejecutables.Buscar("codex");
            var uso = exe is null ? null : await DesdeServidor(exe);
            if (uso is not null) { Publicar(uso); return; }
            var respaldo = DesdeRegistros();
            if (respaldo is not null) Publicar(respaldo);
            if (exe is null)
            {
                if (respaldo is null) SinDatos("Codex no está instalado");
                return;
            }
            Ejecutables.Olvidar("codex");
            Fallo(respaldo is null ? "Codex no responde" : "Codex no responde: último dato de su registro");
        }
        catch (Exception e) { Fallo($"Codex: {e.Message}"); }
        finally { _uno.Release(); }
    }

    static async Task<Uso?> DesdeServidor(string exe)
    {
        Uso? uso = null;
        await ProcesoCorto.Correr(exe, ["app-server"], Rutas.CarpetaPrivada(Rutas.CodexTrabajo), TimeSpan.FromSeconds(20),
            async (linea, entrada) =>
            {
                using var doc = JsonDocument.Parse(linea);
                var r = doc.RootElement;
                if (!r.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number) return false;
                if (id.GetInt32() == 1)
                {
                    await entrada.WriteLineAsync("""{"method":"initialized"}""");
                    await entrada.WriteLineAsync("""{"id":2,"method":"account/rateLimits/read"}""");
                    await entrada.FlushAsync();
                    return false;
                }
                if (id.GetInt32() == 2 && r.TryGetProperty("result", out var res))
                    uso = Analizar.CodexServidor(res, DateTimeOffset.Now);
                return id.GetInt32() == 2;
            },
            async entrada => await entrada.WriteLineAsync(
                """{"id":1,"method":"initialize","params":{"clientInfo":{"name":"villarja-pulso","version":"0.3.0"}}}"""));
        return uso;
    }

    /// <summary>Ultimo `rate_limits` que Codex dejo en sus registros (solo el final del archivo).</summary>
    static Uso? DesdeRegistros()
    {
        if (!Directory.Exists(Rutas.CodexSesiones)) return null;
        var archivo = new DirectoryInfo(Rutas.CodexSesiones)
            .EnumerateFiles("*.jsonl", SearchOption.AllDirectories)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();
        if (archivo is null) return null;
        using var fs = new FileStream(archivo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        fs.Seek(Math.Max(0, fs.Length - 256 * 1024), SeekOrigin.Begin);
        using var lector = new StreamReader(fs);
        string? linea, ultima = null;
        while ((linea = lector.ReadLine()) is not null)
            if (linea.Contains("\"rate_limits\":{", StringComparison.Ordinal)) ultima = linea;
        try { return ultima is null ? null : Analizar.CodexRegistro(ultima, new DateTimeOffset(archivo.LastWriteTimeUtc)); }
        catch (JsonException) { return null; }
    }

    public override void Dispose()
    {
        _reloj?.Dispose();
        _rebote?.Dispose();
        _vigia?.Dispose();
    }
}
