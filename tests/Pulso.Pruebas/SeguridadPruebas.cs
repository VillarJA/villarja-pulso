using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Pruebas;

/// <summary>Reglas de la auditoria de seguridad (docs/seguridad/auditoria.md).</summary>
[Collection("rutas")]
public sealed class SeguridadPruebas : IDisposable
{
    readonly string _antesConfig = Rutas.Config, _antesDatos = Rutas.Datos;
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-seg-" + Guid.NewGuid().ToString("N"));

    public SeguridadPruebas()
    {
        Rutas.Config = Path.Combine(_carpeta, "config");
        Rutas.Datos = Path.Combine(_carpeta, "datos");
    }

    [Fact]
    public void AisladaSoloConDatosYConfig()
    {
        // Revision de Codex (B2): con una sola variable comparte la configuracion de la instalada,
        // asi que no puede saltarse el mutex de instancia unica.
        var (d, c) = (Environment.GetEnvironmentVariable("PULSO_DATOS"), Environment.GetEnvironmentVariable("PULSO_CONFIG"));
        try
        {
            Environment.SetEnvironmentVariable("PULSO_DATOS", _carpeta);
            Environment.SetEnvironmentVariable("PULSO_CONFIG", null);
            Assert.False(Rutas.Aislada);
            Environment.SetEnvironmentVariable("PULSO_CONFIG", _carpeta);
            Assert.True(Rutas.Aislada);
        }
        finally
        {
            Environment.SetEnvironmentVariable("PULSO_DATOS", d);
            Environment.SetEnvironmentVariable("PULSO_CONFIG", c);
        }
    }

    [Fact]
    public void EnUnaCapturaNoSeEnciendeNiSeLeeNada()
    {
        // Revision de Codex (14-dic-2026, A2): el menu de una captura no debe gastar ni guardar.
        var config = new Config();
        config.Apagados.Add("codex");
        using var catalogo = new Catalogo(config, new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);
        catalogo.Encender("codex", true);
        Assert.Contains("codex", config.Apagados);
        Assert.False(File.Exists(Path.Combine(Rutas.Config, "config.json")));
        Assert.True(catalogo.ActualizarTodos().IsCompletedSuccessfully);
    }

    [Theory]
    [InlineData("sonnet")]
    [InlineData("haiku")]
    [InlineData("claude-sonnet-5-5")]
    [InlineData("opus[1m]")]
    public void AceptaNombresDeModelo(string m) => Assert.True(Config.ModeloValido(m));

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("sonnet & calc")]
    [InlineData("sonnet; rm -rf ~")]
    [InlineData("sonnet\" --dangerously-skip-permissions \"")]
    [InlineData("$(id)")]
    [InlineData("a|b")]
    public void RechazaModelosQueNoSonUnNombre(string? m) => Assert.False(Config.ModeloValido(m));

    [Fact]
    public void UnModeloManipuladoEnConfigVuelveASonnet()
    {
        Directory.CreateDirectory(Rutas.Config);
        File.WriteAllText(Path.Combine(Rutas.Config, "config.json"), """{"ModeloSonda":"sonnet & calc.exe"}""");
        Assert.Equal("sonnet", Config.Cargar().ModeloSonda);
    }

    [Fact]
    public void LaSondaYCodexNoCorrenEnLaCarpetaTemporalCompartida()
    {
        var temporal = Path.GetFullPath(Path.GetTempPath());
        Assert.StartsWith(Rutas.Datos, Rutas.Sonda);
        Assert.StartsWith(Rutas.Datos, Rutas.CodexTrabajo);
        Assert.NotEqual(temporal.TrimEnd(Path.DirectorySeparatorChar), Path.GetDirectoryName(Rutas.Sonda));
    }

    [Fact]
    public void LaCarpetaDeLaSondaEsSoloDelUsuario()
    {
        var ruta = Rutas.CarpetaPrivada(Rutas.Sonda);
        Assert.True(Directory.Exists(ruta));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(ruta));
    }

    [Fact]
    public async Task ElComandoLlegaEnteroAlInterprete()
    {
        // En Linux y macOS antes iba como -c "<comando>" y las comillas internas lo partian.
        string? linea = null;
        var cmd = OperatingSystem.IsWindows()
            ? "echo {\"a\":\"b c\"}"
            : "printf '%s\\n' '{\"a\":\"b c\"}'";
        await ProcesoCorto.Correr(cmd, Rutas.CarpetaPrivada(Rutas.Sonda), TimeSpan.FromSeconds(20),
            (l, _) => { linea = l; return Task.FromResult(true); });
        Assert.Equal("{\"a\":\"b c\"}", linea?.Trim());
    }

    [Theory]
    [InlineData("=HYPERLINK(\"http://x\")", "'=HYPERLINK(\"http://x\")")]
    [InlineData("+1", "'+1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("gemini", "gemini")]
    [InlineData("a;b\nc", "a,b c")]
    public void ElCsvNoDejaFormulasNiRompeColumnas(string entra, string sale) => Assert.Equal(sale, Historial.Celda(entra));

    public void Dispose()
    {
        Rutas.Config = _antesConfig;
        Rutas.Datos = _antesDatos;
        try { Directory.Delete(_carpeta, true); } catch { }
    }
}
