using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Pulso.Fuentes;

/// <summary>
/// Limites de Codex. Pregunta a `codex app-server` (JSON-RPC por stdio, metodo
/// account/rateLimits/read) con la sesion que Codex ya tiene; el proceso vive solo lo que dura la
/// consulta. Si falla, lee el ultimo `rate_limits` de los registros de sesion de ~/.codex/sessions.
/// Consulta cada pocos minutos y, ademas, cuando Codex escribe en sus sesiones (se esta usando).
/// </summary>
public sealed class CodexFuente : IDisposable
{
    static readonly string Inicio = Environment.GetEnvironmentVariable("CODEX_HOME")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
    static readonly string Sesiones = Path.Combine(Inicio, "sessions");

    readonly Timer _reloj;
    readonly FileSystemWatcher? _vigia;
    readonly SemaphoreSlim _uno = new(1, 1);
    DateTime _ultima = DateTime.MinValue;
    Timer? _rebote;

    public event Action<Uso>? Cambio;
    public Uso? Ultimo { get; private set; }

    public CodexFuente(TimeSpan cada)
    {
        _reloj = new Timer(_ => _ = Leer(), null, TimeSpan.FromSeconds(2), cada);
        if (Directory.Exists(Sesiones))
        {
            _vigia = new FileSystemWatcher(Sesiones, "*.jsonl")
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            _vigia.Changed += (_, _) => Rebotar();
            _vigia.Created += (_, _) => Rebotar();
        }
    }

    // Codex escribe muchas lineas seguidas: una sola consulta, 8 s despues de la ultima, y como
    // mucho una cada 30 s.
    void Rebotar()
    {
        _rebote?.Dispose();
        _rebote = new Timer(_ =>
        {
            if (DateTime.UtcNow - _ultima > TimeSpan.FromSeconds(30)) _ = Leer();
        }, null, TimeSpan.FromSeconds(8), Timeout.InfiniteTimeSpan);
    }

    public async Task Leer()
    {
        if (!await _uno.WaitAsync(0)) return;
        try
        {
            _ultima = DateTime.UtcNow;
            var uso = await DesdeServidor() ?? DesdeRegistros();
            if (uso is null) return;
            Ultimo = uso;
            Cambio?.Invoke(uso);
        }
        catch (Exception e) { Registro.Escribir("codex", e); }
        finally { _uno.Release(); }
    }

    static async Task<Uso?> DesdeServidor()
    {
        var psi = new ProcessStartInfo("cmd.exe", "/d /c codex app-server")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var p = Process.Start(psi);
        if (p is null) return null;
        p.ErrorDataReceived += (_, _) => { };
        p.BeginErrorReadLine();
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            await p.StandardInput.WriteLineAsync(
                """{"id":1,"method":"initialize","params":{"clientInfo":{"name":"villarja-pulso","version":"0.1.0"}}}""");
            await p.StandardInput.FlushAsync();
            while (!limite.IsCancellationRequested)
            {
                var linea = await p.StandardOutput.ReadLineAsync(limite.Token);
                if (linea is null) return null;
                using var doc = JsonDocument.Parse(linea);
                var raiz = doc.RootElement;
                if (!raiz.TryGetProperty("id", out var id)) continue;
                if (id.GetInt32() == 1)
                {
                    await p.StandardInput.WriteLineAsync("""{"method":"initialized"}""");
                    await p.StandardInput.WriteLineAsync("""{"id":2,"method":"account/rateLimits/read"}""");
                    await p.StandardInput.FlushAsync();
                }
                else if (id.GetInt32() == 2)
                {
                    if (!raiz.TryGetProperty("result", out var r) || !r.TryGetProperty("rateLimits", out var rl))
                        return null;
                    return new Uso(
                        Ventana(rl, "primary", "usedPercent", "resetsAt"),
                        Ventana(rl, "secondary", "usedPercent", "resetsAt"),
                        DateTimeOffset.Now,
                        rl.TryGetProperty("planType", out var plan) ? plan.GetString() : null);
                }
            }
            return null;
        }
        catch (OperationCanceledException) { return null; }
        finally
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
        }
    }

    /// <summary>Ultimo `rate_limits` que Codex dejo en sus registros (sin red, sin procesos).</summary>
    static Uso? DesdeRegistros()
    {
        if (!Directory.Exists(Sesiones)) return null;
        var archivo = new DirectoryInfo(Sesiones)
            .EnumerateFiles("*.jsonl", SearchOption.AllDirectories)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();
        if (archivo is null) return null;
        using var fs = new FileStream(archivo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        // Solo el final del archivo: los registros pueden pesar megas.
        var desde = Math.Max(0, fs.Length - 256 * 1024);
        fs.Seek(desde, SeekOrigin.Begin);
        using var lector = new StreamReader(fs);
        string? linea, ultima = null;
        while ((linea = lector.ReadLine()) is not null)
            if (linea.Contains("\"rate_limits\":{")) ultima = linea;
        if (ultima is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(ultima);
            var rl = Buscar(doc.RootElement, "rate_limits");
            if (rl is null) return null;
            return new Uso(
                Ventana(rl.Value, "primary", "used_percent", "resets_at"),
                Ventana(rl.Value, "secondary", "used_percent", "resets_at"),
                new DateTimeOffset(archivo.LastWriteTimeUtc));
        }
        catch (JsonException) { return null; }
    }

    static JsonElement? Buscar(JsonElement e, string nombre)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        foreach (var p in e.EnumerateObject())
        {
            if (p.Name == nombre) return p.Value;
            if (Buscar(p.Value, nombre) is { } h) return h;
        }
        return null;
    }

    static Limite? Ventana(JsonElement rl, string nombre, string usado, string reinicia)
    {
        if (!rl.TryGetProperty(nombre, out var v) || v.ValueKind != JsonValueKind.Object) return null;
        if (!v.TryGetProperty(usado, out var u) || u.ValueKind != JsonValueKind.Number) return null;
        DateTimeOffset? r = v.TryGetProperty(reinicia, out var t) && t.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(t.GetInt64()).ToLocalTime() : null;
        return new Limite(u.GetDouble(), r);
    }

    public void Dispose()
    {
        _reloj.Dispose();
        _rebote?.Dispose();
        _vigia?.Dispose();
    }
}
