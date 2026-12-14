using System.Text.Json;
using Pulso.Nucleo;

namespace Pulso.Pruebas;

// Muestras reales del 13-dic-2026 (sin identificadores de sesion).
public class AnalizarPruebas
{
    static readonly DateTimeOffset Ahora = DateTimeOffset.FromUnixTimeSeconds(1797200000);

    [Fact]
    public void LineaDeEstadoDeClaude()
    {
        var json = """{"rate_limits":{"five_hour":{"used_percentage":42,"resets_at":1797208777},"seven_day":{"used_percentage":7,"resets_at":1797394957}},"actualizado":1797200557595,"modelo":"Opus 5.5"}""";
        var u = Analizar.ClaudeLineaDeEstado(json, Ahora)!;
        Assert.Equal(42, u.Corta!.Usado);
        Assert.Equal(7, u.Larga!.Usado);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1797208777), u.Corta.Reinicia);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797200557595), u.Leido);
        Assert.Equal("terminal", u.Fuente);
    }

    [Fact]
    public void LineaDeEstadoSinLimitesNoDaUso() =>
        Assert.Null(Analizar.ClaudeLineaDeEstado("""{"model":{"display_name":"Opus 5.5"}}""", Ahora));

    [Fact]
    public void EventoDeLimiteDeLaSonda()
    {
        var linea = """{"type":"rate_limit_event","rate_limit_info":{"status":"allowed","resetsAt":1797224400,"rateLimitType":"five_hour","overageStatus":"rejected","overageDisabledReason":"org_level_disabled","isUsingOverage":false,"unifiedWindows":{"five_hour":{"utilization":0.03,"resetsAt":1797224400,"status":"allowed"},"seven_day":{"utilization":0.08,"resetsAt":1797393600,"status":"allowed"}}},"uuid":"x","session_id":"x"}""";
        var u = Analizar.ClaudeEventoDeLimite(linea, Ahora)!;
        Assert.Equal(3, u.Corta!.Usado, 6);
        Assert.Equal(8, u.Larga!.Usado, 6);
        Assert.Equal("sonda", u.Fuente);
        Assert.Equal("5 h", u.Corta.Ventana);
    }

    [Fact]
    public void OtrasLineasDeLaSondaSeIgnoran()
    {
        Assert.Null(Analizar.ClaudeEventoDeLimite("""{"type":"system","subtype":"init"}""", Ahora));
        Assert.Null(Analizar.ClaudeEventoDeLimite("""{"type":"result","note":"rate_limit_event"}""", Ahora));
    }

    [Fact]
    public void RespuestaDelServidorDeCodex()
    {
        var res = JsonDocument.Parse("""{"ordinaryUsageAllowed":true,"rateLimits":{"limitId":"codex","primary":{"usedPercent":0,"windowDurationMins":300,"resetsAt":1797216186},"secondary":{"usedPercent":4,"windowDurationMins":10080,"resetsAt":1797679757},"planType":"plus"}}""").RootElement;
        var u = Analizar.CodexServidor(res, Ahora)!;
        Assert.Equal(0, u.Corta!.Usado);
        Assert.Equal(4, u.Larga!.Usado);
        Assert.Equal("plus", u.Plan);
        Assert.Equal("en vivo", u.Fuente);
    }

    [Fact]
    public void RegistroDeSesionDeCodex()
    {
        var linea = """{"timestamp":"2026-12-12T17:20:00Z","type":"event_msg","payload":{"type":"token_count","rate_limits":{"limit_id":"codex","primary":{"used_percent":6.0,"window_minutes":300,"resets_at":1797125139},"secondary":{"used_percent":4.0,"window_minutes":10080,"resets_at":1797679757},"credits":{"has_credits":false}}}}""";
        var u = Analizar.CodexRegistro(linea, Ahora)!;
        Assert.Equal(6, u.Corta!.Usado);
        Assert.Equal(4, u.Larga!.Usado);
        Assert.Equal("registro", u.Fuente);
    }

    [Fact]
    public void ProveedorPorArchivo()
    {
        var json = """{"nombre":"Gemini","corta":{"usado":61,"reinicia":1797236000,"ventana":"día"},"actualizado":1797199000000}""";
        var (nombre, u) = Analizar.Archivo(json, Ahora)!.Value;
        Assert.Equal("Gemini", nombre);
        Assert.Equal(61, u.Corta!.Usado);
        Assert.Equal("día", u.Corta.Ventana);
        Assert.Null(u.Larga);
        Assert.Equal("archivo", u.Fuente);
    }

    [Fact]
    public void ArchivoSinVentanasNoEsProveedor() =>
        Assert.Null(Analizar.Archivo("""{"nombre":"Vacío"}""", Ahora));
}
