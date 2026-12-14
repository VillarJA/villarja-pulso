using System.Text.Json;

namespace Pulso.Nucleo;

/// <summary>
/// Convierte lo que escriben Claude Code, Codex y los proveedores por archivo en <see cref="Uso"/>.
/// Funciones puras: se prueban sin procesos ni archivos.
/// </summary>
public static class Analizar
{
    /// <summary>
    /// Archivo de la linea de estado de Claude Code (scripts/statusline.mjs):
    /// {"rate_limits":{"five_hour":{"used_percentage":42,"resets_at":1797…},"seven_day":{…}},"actualizado":ms}
    /// </summary>
    public static Uso? ClaudeLineaDeEstado(string json, DateTimeOffset siNoHayHora)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (!r.TryGetProperty("rate_limits", out var rl) || rl.ValueKind != JsonValueKind.Object) return null;
        var leido = r.TryGetProperty("actualizado", out var a) && a.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeMilliseconds(a.GetInt64()) : siNoHayHora;
        return new Uso(
            Ventana(rl, "five_hour", "used_percentage", "resets_at", 1, "5 h"),
            Ventana(rl, "seven_day", "used_percentage", "resets_at", 1, "semana"),
            leido, "terminal");
    }

    /// <summary>
    /// Evento `rate_limit_event` de Claude Code en modo stream-json (lo que lee la sonda):
    /// rate_limit_info.unifiedWindows.{five_hour,seven_day}.{utilization 0-1, resetsAt}.
    /// </summary>
    public static Uso? ClaudeEventoDeLimite(string linea, DateTimeOffset ahora)
    {
        if (!linea.Contains("\"rate_limit_event\"", StringComparison.Ordinal)) return null;
        using var doc = JsonDocument.Parse(linea);
        var r = doc.RootElement;
        if (!r.TryGetProperty("type", out var t) || t.GetString() != "rate_limit_event") return null;
        if (!r.TryGetProperty("rate_limit_info", out var info) || !info.TryGetProperty("unifiedWindows", out var w)) return null;
        return new Uso(
            Ventana(w, "five_hour", "utilization", "resetsAt", 100, "5 h"),
            Ventana(w, "seven_day", "utilization", "resetsAt", 100, "semana"),
            ahora, "sonda");
    }

    /// <summary>Respuesta de `codex app-server` a account/rateLimits/read (id de la peticion aparte).</summary>
    public static Uso? CodexServidor(JsonElement resultado, DateTimeOffset ahora)
    {
        if (!resultado.TryGetProperty("rateLimits", out var rl) || rl.ValueKind != JsonValueKind.Object) return null;
        return new Uso(
            Ventana(rl, "primary", "usedPercent", "resetsAt", 1, "5 h"),
            Ventana(rl, "secondary", "usedPercent", "resetsAt", 1, "semana"),
            ahora, "en vivo",
            rl.TryGetProperty("planType", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null);
    }

    /// <summary>Linea de un registro de sesion de Codex (~/.codex/sessions) con `rate_limits`.</summary>
    public static Uso? CodexRegistro(string linea, DateTimeOffset leido)
    {
        if (!linea.Contains("\"rate_limits\"", StringComparison.Ordinal)) return null;
        using var doc = JsonDocument.Parse(linea);
        if (Buscar(doc.RootElement, "rate_limits") is not { } rl || rl.ValueKind != JsonValueKind.Object) return null;
        return new Uso(
            Ventana(rl, "primary", "used_percent", "resets_at", 1, "5 h"),
            Ventana(rl, "secondary", "used_percent", "resets_at", 1, "semana"),
            leido, "registro");
    }

    /// <summary>
    /// Proveedor por archivo (docs/proveedores.md). Formato:
    /// {"nombre":"Gemini","corta":{"usado":61,"reinicia":1797…,"ventana":"día"},"larga":{…},"actualizado":ms}
    /// `reinicia` en segundos Unix; `usado` de 0 a 100.
    /// </summary>
    public static (string Nombre, Uso Uso)? Archivo(string json, DateTimeOffset siNoHayHora)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (r.ValueKind != JsonValueKind.Object) return null;
        var nombre = r.TryGetProperty("nombre", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString()! : "Proveedor";
        var leido = r.TryGetProperty("actualizado", out var a) && a.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeMilliseconds(a.GetInt64()) : siNoHayHora;
        var corta = Ventana(r, "corta", "usado", "reinicia", 1, null);
        var larga = Ventana(r, "larga", "usado", "reinicia", 1, null);
        if (corta is null && larga is null) return null;
        return (nombre, new Uso(corta, larga, leido, "archivo",
            r.TryGetProperty("plan", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null));
    }

    static Limite? Ventana(JsonElement padre, string nombre, string usado, string reinicia, double escala, string? etiqueta)
    {
        if (!padre.TryGetProperty(nombre, out var v) || v.ValueKind != JsonValueKind.Object) return null;
        if (!v.TryGetProperty(usado, out var u) || u.ValueKind != JsonValueKind.Number) return null;
        DateTimeOffset? r = v.TryGetProperty(reinicia, out var t) && t.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(t.GetInt64()) : null;
        var ventana = v.TryGetProperty("ventana", out var vn) && vn.ValueKind == JsonValueKind.String ? vn.GetString() : etiqueta;
        return new Limite(u.GetDouble() * escala, r, ventana);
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
}
