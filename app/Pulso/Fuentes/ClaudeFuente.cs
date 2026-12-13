using System;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace Pulso.Fuentes;

/// <summary>
/// Limites de Claude Code. Claude Code le pasa `rate_limits` (five_hour, seven_day) a su linea de
/// estado; el script `statusline.mjs` de este repo lo guarda en claude.json y aqui solo se vigila
/// ese archivo. Sin red y sin tocar credenciales. El dato se renueva cada vez que Claude Code
/// redibuja la linea de estado, es decir, mientras se usa.
/// </summary>
public sealed class ClaudeFuente : IDisposable
{
    public static readonly string Archivo = Path.Combine(Config.CarpetaDatos, "claude.json");

    readonly FileSystemWatcher _vigia;
    Timer? _rebote;

    public event Action<Uso>? Cambio;
    public Uso? Ultimo { get; private set; }

    public ClaudeFuente()
    {
        Directory.CreateDirectory(Config.CarpetaDatos);
        _vigia = new FileSystemWatcher(Config.CarpetaDatos, "claude.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        _vigia.Changed += (_, _) => Rebotar();
        _vigia.Created += (_, _) => Rebotar();
        _vigia.Renamed += (_, _) => Rebotar();
    }

    void Rebotar()
    {
        _rebote?.Dispose();
        _rebote = new Timer(_ => Leer(), null, TimeSpan.FromMilliseconds(400), Timeout.InfiniteTimeSpan);
    }

    public void Leer()
    {
        try
        {
            if (!File.Exists(Archivo)) return;
            using var fs = new FileStream(Archivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var doc = JsonDocument.Parse(fs);
            var r = doc.RootElement;
            var rl = r.GetProperty("rate_limits");
            var leido = r.TryGetProperty("actualizado", out var a) && a.ValueKind == JsonValueKind.Number
                ? DateTimeOffset.FromUnixTimeMilliseconds(a.GetInt64()).ToLocalTime()
                : new DateTimeOffset(File.GetLastWriteTimeUtc(Archivo));
            var uso = new Uso(Ventana(rl, "five_hour"), Ventana(rl, "seven_day"), leido);
            Ultimo = uso;
            Cambio?.Invoke(uso);
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException)
        {
            Registro.Escribir("claude", e);
        }
    }

    static Limite? Ventana(JsonElement rl, string nombre)
    {
        if (!rl.TryGetProperty(nombre, out var v) || v.ValueKind != JsonValueKind.Object) return null;
        if (!v.TryGetProperty("used_percentage", out var u) || u.ValueKind != JsonValueKind.Number) return null;
        DateTimeOffset? reinicia = v.TryGetProperty("resets_at", out var t) && t.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(t.GetInt64()).ToLocalTime() : null;
        return new Limite(u.GetDouble(), reinicia);
    }

    public void Dispose()
    {
        _rebote?.Dispose();
        _vigia.Dispose();
    }
}
