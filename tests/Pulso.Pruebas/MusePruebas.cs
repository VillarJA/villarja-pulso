using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Pruebas;

/// <summary>`muse usage --json` (Muse Code). La respuesta buena es la captura real publicada por ClaudeBar.</summary>
public sealed class MusePruebas
{
    static readonly DateTimeOffset Ahora = DateTimeOffset.FromUnixTimeMilliseconds(1794636900000);

    const string Real = """{"schemaVersion":1,"allowance":{"tier":"Muse Code High Usage","window":{"usedPercent":1,"resetsAtMs":1794651434000},"weekly":{"usedPercent":7,"resetsAtMs":1794787200000},"asOfMs":1794636810548,"source":"mint"},"reason":null,"hint":null}""";

    [Fact]
    public void LeeLasDosVentanasYElPlan()
    {
        var u = Analizar.Muse(Real, Ahora)!;
        Assert.Equal(1, u.Corta!.Usado);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1794651434), u.Corta.Reinicia);
        Assert.Equal(7, u.Larga!.Usado);
        Assert.Equal("Muse Code High Usage", u.Plan);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1794636810548), u.Leido);
    }

    [Fact]
    public void SoloLaSemanal()
    {
        var u = Analizar.Muse("""{"schemaVersion":1,"allowance":{"window":null,"weekly":{"usedPercent":20,"resetsAtMs":null}}}""", Ahora)!;
        Assert.Null(u.Corta);
        Assert.Equal(20, u.Larga!.Usado);
        Assert.Null(u.Larga.Reinicia);
    }

    [Fact]
    public void SinSesionEnsenaLaPista()
    {
        var e = Assert.Throws<CuotaRechazada>(() => Analizar.Muse("""{"schemaVersion":1,"allowance":null,"reason":"not_logged_in","hint":"Ejecuta muse login"}""", Ahora));
        Assert.Equal("Ejecuta muse login", e.Message);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{"schemaVersion":2,"allowance":{"window":{"usedPercent":1}}}""")]
    [InlineData("""{"schemaVersion":1,"allowance":{"window":{"usedPercent":101}}}""")]
    [InlineData("""{"schemaVersion":1,"allowance":{"window":{"usedPercent":"1"}}}""")]
    [InlineData("""{"schemaVersion":1.5,"allowance":{"window":{"usedPercent":1}}}""")]
    public void LoRaroNoSeInventa(string json) => Assert.Null(Analizar.Muse(json, Ahora));
}
