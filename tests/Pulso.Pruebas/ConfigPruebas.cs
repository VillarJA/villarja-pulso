using Pulso.Nucleo;

namespace Pulso.Pruebas;

[Collection("rutas")]
public sealed class ConfigPruebas : IDisposable
{
    readonly string _antes = Rutas.Config;
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-config-" + Guid.NewGuid().ToString("N"));

    public ConfigPruebas() => Rutas.Config = _carpeta;

    [Fact]
    public void SinArchivoVienenLosValoresDeSerie()
    {
        var c = Config.Cargar();
        Assert.Equal("gota", c.Personaje);
        Assert.Equal("duo", c.Vista);
        Assert.Equal("queda", c.Medida);
        Assert.True(c.SondaClaude);
        Assert.True(c.Encendido("claude"));
    }

    [Fact]
    public void DeSerieDetrasYSinApartarse()
    {
        // docs/diseno/posicion.md: detras de las ventanas, aunque la config vieja dijera SiempreVisible.
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), """{"SiempreVisible":true}""");
        var c = Config.Cargar();
        Assert.Equal("detras", c.Posicion);
        Assert.False(c.Apartarse);
    }

    [Theory]
    [InlineData("abajo", "acoplado", "abajo")]
    [InlineData("arriba", "acoplado", "arriba")]
    [InlineData("encima", "encima", "abajo")]
    [InlineData("detras", "detras", "abajo")]
    [InlineData("otra-cosa", "detras", "abajo")]
    public void ElegirPosicionYVerla(string elegida, string posicion, string borde)
    {
        var c = new Config();
        c.ElegirPosicion(elegida);
        Assert.Equal(posicion, c.Posicion);
        Assert.Equal(borde, c.Borde);
        Assert.Equal(posicion == "acoplado" ? borde : posicion, c.PosicionVisible());
    }

    [Fact]
    public void HorasYEsquinaNoValidasVuelvenALoDeSerie()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), """{"SinAvisosDesde":25,"SinAvisosHasta":-1,"Esquina":"centro"}""");
        var c = Config.Cargar();
        Assert.Equal(22, c.SinAvisosDesde);
        Assert.Equal(7, c.SinAvisosHasta);
        Assert.Equal("", c.Esquina);
        Assert.False(c.HorarioSinAvisos);
    }

    [Fact]
    public void BordeNoValidoVuelveAbajo()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), """{"Posicion":"acoplado","Borde":"izquierda"}""");
        var c = Config.Cargar();
        Assert.Equal("acoplado", c.Posicion);
        Assert.Equal("abajo", c.Borde);
    }

    [Theory]
    [InlineData("encima", "encima")]
    [InlineData("detras", "detras")]
    [InlineData("arriba", "detras")]
    [InlineData("", "detras")]
    public void PosicionValida(string guardada, string esperada)
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), $$"""{"Posicion":"{{guardada}}","Apartarse":true}""");
        var c = Config.Cargar();
        Assert.Equal(esperada, c.Posicion);
        Assert.True(c.Apartarse);
    }

    [Fact]
    public void MigraSoloMunecoDeLaVersionAnterior()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), """{"Personaje":"bit","SoloMuneco":true}""");
        var c = Config.Cargar();
        Assert.Equal("minima", c.Vista);
        Assert.Equal("bit", c.Personaje);
        c.Guardar();
        Assert.DoesNotContain("SoloMuneco", File.ReadAllText(Path.Combine(_carpeta, "config.json")));
    }

    [Fact]
    public void LaVistaCompletaDeLa02PasaALista()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Path.Combine(_carpeta, "config.json"), """{"Vista":"completa","Medida":"rara"}""");
        var c = Config.Cargar();
        Assert.Equal("lista", c.Vista);
        Assert.Equal("queda", c.Medida);
    }

    [Fact]
    public void PersonajePorProveedorConRespaldo()
    {
        var c = Config.Cargar();
        c.Personajes["codex"] = "bit";
        c.Guardar();
        var d = Config.Cargar();
        Assert.Equal("bit", d.PersonajeDe("codex"));
        Assert.Equal("gota", d.PersonajeDe("claude"));
    }

    [Fact]
    public void GuardaYCarga()
    {
        var c = Config.Cargar();
        c.Apagados.Add("codex");
        c.MinutosSonda = 10;
        c.Guardar();
        var d = Config.Cargar();
        Assert.False(d.Encendido("codex"));
        Assert.Equal(TimeSpan.FromMinutes(10), d.Sonda.Cada);
    }

    public void Dispose()
    {
        Rutas.Config = _antes;
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }
}
