using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Pruebas;

/// <summary>
/// Restos de vigilar.ps1 (rama del PR #1): apagaba Codex si no lo encontraba y solo el lo volvia a
/// encender; sin el, Codex se quedaba apagado aunque se instalara (Alex Oller, 21-dic-2026).
/// </summary>
[Collection("rutas")]
public sealed class RestosVigilarPruebas : IDisposable
{
    readonly string _antesConfig = Rutas.Config, _antesDatos = Rutas.Datos;
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-vig-" + Guid.NewGuid().ToString("N"));

    public RestosVigilarPruebas()
    {
        Rutas.Config = Path.Combine(_carpeta, "config");
        Rutas.Datos = Path.Combine(_carpeta, "datos");
        Directory.CreateDirectory(Rutas.Datos);
    }

    [Fact]
    public void EnciendeLoQueApagoVigilarYNoLoQueApagoElUsuario()
    {
        File.WriteAllText(RestosVigilar.ArchivoDetectados, """{ "Automaticos": ["codex", "claude"] }""");
        var config = new Config();
        config.Apagados.AddRange(["codex", "muse"]);

        Assert.Equal(["codex"], RestosVigilar.EncenderLoApagadoPorVigilar(config));
        Assert.Equal(["muse"], config.Apagados);
        Assert.False(File.Exists(RestosVigilar.ArchivoDetectados));
        Assert.Equal(["muse"], Config.Cargar().Apagados);
    }

    [Fact]
    public void SinArchivoOConUnoRotoNoPasaNada()
    {
        var config = new Config();
        config.Apagados.Add("codex");
        Assert.Empty(RestosVigilar.EncenderLoApagadoPorVigilar(config));
        File.WriteAllText(RestosVigilar.ArchivoDetectados, "{ roto");
        Assert.Empty(RestosVigilar.EncenderLoApagadoPorVigilar(config));
        Assert.Equal(["codex"], config.Apagados);
    }

    [Fact]
    public void UnaCapturaNoLoToca()
    {
        File.WriteAllText(RestosVigilar.ArchivoDetectados, """{ "Automaticos": ["codex"] }""");
        var config = new Config();
        config.Apagados.Add("codex");
        using var catalogo = new Catalogo(config, new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);
        Assert.Contains("codex", config.Apagados);
        Assert.True(File.Exists(RestosVigilar.ArchivoDetectados));
    }

    [Theory]
    [InlineData("powershell.exe -WindowStyle Hidden -File \"C:\\x\\scripts\\vigilar.ps1\"", "\"C:\\P\\Pulso.exe\"")]
    [InlineData("\"C:\\P\\Pulso.exe\"", null)]
    [InlineData(null, null)]
    public void ElArranqueQueLanzaVigilarPasaAPulso(string? valor, string? esperado) =>
        Assert.Equal(esperado, RestosVigilar.ArranqueCorregido(valor, @"C:\P\Pulso.exe"));

    public void Dispose()
    {
        Rutas.Config = _antesConfig;
        Rutas.Datos = _antesDatos;
        try { Directory.Delete(_carpeta, true); } catch (IOException) { }
    }
}
