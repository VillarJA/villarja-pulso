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
    /// Salida de `agy usage --output-format json` (Antigravity; formato del PR #1 de Alex Oller):
    /// {"command":{"data":{"groups":[{"name":…,"buckets":[{"id":"gemini-…","name":…,"window":"5h"|"weekly",
    /// "remaining_fraction":0.62,"reset_time":"2026-…"}]}]}},"response":"texto"}. Se toma la cuota de
    /// Gemini (la que siempre sale); si no la hay, la primera. Si falta remaining_fraction (agotada,
    /// el 0 se omite), se lee de la linea de texto «grupo\tcuota\t62%».
    /// </summary>
    public static Uso? Antigravity(string json, DateTimeOffset ahora)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        var texto = r.TryGetProperty("response", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "" : "";
        if (!(r.TryGetProperty("command", out var c) && c.TryGetProperty("data", out var d) && d.TryGetProperty("groups", out var gs) && gs.ValueKind == JsonValueKind.Array))
            return null;
        JsonElement? elegido = null;
        foreach (var g in gs.EnumerateArray())
        {
            if (!g.TryGetProperty("buckets", out var bs) || bs.ValueKind != JsonValueKind.Array || bs.GetArrayLength() == 0) continue;
            elegido ??= g;
            if (Texto(bs[0], "id")?.StartsWith("gemini", StringComparison.OrdinalIgnoreCase) == true) { elegido = g; break; }
        }
        if (elegido is not { } grupo) return null;
        Limite? Ventana(string ventana, string etiqueta)
        {
            foreach (var b in grupo.GetProperty("buckets").EnumerateArray())
            {
                if (Texto(b, "window") != ventana) continue;
                double? queda = b.TryGetProperty("remaining_fraction", out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : null;
                if (queda is null)
                {
                    var linea = System.Text.RegularExpressions.Regex.Match(texto,
                        "(?m)^" + System.Text.RegularExpressions.Regex.Escape(Texto(grupo, "name") ?? "") + "\\t" +
                        System.Text.RegularExpressions.Regex.Escape(Texto(b, "name") ?? "") + "\\t([\\d.]+)%");
                    if (!linea.Success) return null;
                    queda = double.Parse(linea.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) / 100;
                }
                DateTimeOffset? reinicia = DateTimeOffset.TryParse(Texto(b, "reset_time"), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal, out var rt) && rt.ToUnixTimeSeconds() > 0 ? rt : null; // 1970: sin estrenar
                return new Limite(Math.Round(100 * (1 - Math.Clamp(queda.Value, 0, 1)), 1), reinicia, etiqueta);
            }
            return null;
        }
        var corta = Ventana("5h", "5 h");
        var larga = Ventana("weekly", "semana");
        return corta is null && larga is null ? null : new Uso(corta, larga, ahora, "agy usage");
    }

    /// <summary>
    /// `muse usage --json` (Muse Code, de Meta): {"schemaVersion":1,"allowance":{"tier":"…",
    /// "window":{"usedPercent":1,"resetsAtMs":…},"weekly":{…}},"reason":null,"hint":null}. `window` es
    /// la de 5 h. Si trae `reason`, la lectura se rechaza con `hint` (p. ej. sesion sin iniciar).
    /// Formato de una captura real publicada en las pruebas de ClaudeBar (PR #715).
    /// </summary>
    public static Uso? Muse(string json, DateTimeOffset ahora)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (r.ValueKind != JsonValueKind.Object) return null;
        if (Texto(r, "reason") is { Length: > 0 } motivo)
            throw new Proveedores.CuotaRechazada(Texto(r, "hint") is { Length: > 0 } pista ? pista : motivo);
        if (!r.TryGetProperty("schemaVersion", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version != 1) return null;
        if (!r.TryGetProperty("allowance", out var a) || a.ValueKind != JsonValueKind.Object) return null;
        Limite? Ventana(string clave, string etiqueta)
        {
            if (!a.TryGetProperty(clave, out var w) || w.ValueKind != JsonValueKind.Object) return null;
            if (!w.TryGetProperty("usedPercent", out var u) || u.ValueKind != JsonValueKind.Number) return null;
            var usado = u.GetDouble();
            if (!double.IsFinite(usado) || usado < 0 || usado > 100) return null;
            DateTimeOffset? reinicia = w.TryGetProperty("resetsAtMs", out var ms) && ms.ValueKind == JsonValueKind.Number && ms.TryGetInt64(out var msr) && msr > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(Math.Min(msr, 253402300799999)) : null;
            return new Limite(usado, reinicia, etiqueta);
        }
        var corta = Ventana("window", "5 h");
        var larga = Ventana("weekly", "semana");
        var leido = a.TryGetProperty("asOfMs", out var de) && de.ValueKind == JsonValueKind.Number && de.TryGetInt64(out var dms) && dms > 0 && dms < 253402300799999
            ? DateTimeOffset.FromUnixTimeMilliseconds(dms) : ahora;
        return corta is null && larga is null ? null : new Uso(corta, larga, leido > ahora ? ahora : leido, "muse usage", Texto(a, "tier"));
    }

    static string? Texto(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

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
