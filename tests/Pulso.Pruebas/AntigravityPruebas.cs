using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>`agy usage --output-format json` (formato del PR #1 de Alex Oller).</summary>
public sealed class AntigravityPruebas
{
    static readonly DateTimeOffset Ahora = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    const string Json = """
        {"command":{"data":{"groups":[
          {"name":"Claude y GPT","buckets":[{"id":"claude-sonnet","name":"Claude","window":"5h","remaining_fraction":1.0,"reset_time":"1970-01-01T00:00:00Z"}]},
          {"name":"Gemini","buckets":[
            {"id":"gemini-pro","name":"Pro","window":"5h","remaining_fraction":0.62,"reset_time":"2026-12-15T15:00:00Z"},
            {"id":"gemini-pro","name":"Pro semana","window":"weekly","remaining_fraction":0.9,"reset_time":"2026-12-20T00:00:00Z"}]}
        ]}},"response":"Gemini\tPro\t62%\nGemini\tPro semana\t90%"}
        """;

    [Fact]
    public void TomaLaCuotaDeGemini()
    {
        var u = Analizar.Antigravity(Json, Ahora);
        Assert.NotNull(u);
        Assert.Equal(38, u.Corta!.Usado);
        Assert.Equal(new DateTimeOffset(2026, 12, 15, 15, 0, 0, TimeSpan.Zero), u.Corta.Reinicia);
        Assert.Equal(10, u.Larga!.Usado);
        Assert.Equal("agy usage", u.Fuente);
    }

    [Fact]
    public void AgotadaSinElCampoSeLeeDelTexto()
    {
        // Agotada: remaining_fraction viene omitido (0); la linea de texto si lo trae.
        const string json = """
            {"command":{"data":{"groups":[{"name":"Gemini","buckets":[
              {"id":"gemini-pro","name":"Pro","window":"5h","reset_time":"2026-12-15T15:00:00Z"}]}]}},
             "response":"Gemini\tPro\t0%"}
            """;
        Assert.Equal(100, Analizar.Antigravity(json, Ahora)!.Corta!.Usado);
    }

    [Fact]
    public void SinEstrenarNoTieneHoraDeRenovacion()
    {
        const string json = """
            {"command":{"data":{"groups":[{"name":"Claude y GPT","buckets":[
              {"id":"claude-sonnet","name":"Claude","window":"5h","remaining_fraction":1.0,"reset_time":"1970-01-01T00:00:00Z"}]}]}}}
            """;
        var u = Analizar.Antigravity(json, Ahora)!;
        Assert.Equal(0, u.Corta!.Usado);
        Assert.Null(u.Corta.Reinicia);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"command":{"data":{"groups":[]}}}""")]
    public void SinCuotasNull(string json) => Assert.Null(Analizar.Antigravity(json, Ahora));
}
