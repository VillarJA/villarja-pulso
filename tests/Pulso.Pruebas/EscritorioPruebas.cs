using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>Arranque en Linux: carpeta XDG y linea Exec del .desktop (revision de Codex, A1 y A4).</summary>
public sealed class EscritorioPruebas
{
    static readonly string Perfil = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "perfil"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("config")]
    [InlineData("./otra")]
    public void IgnoraXdgVacioORelativo(string? xdg) =>
        Assert.Equal(Path.Combine(Perfil, ".config"), Escritorio.CarpetaConfig(xdg, Perfil));

    [Fact]
    public void UsaXdgAbsoluto()
    {
        var xdg = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "xdg"));
        Assert.Equal(xdg, Escritorio.CarpetaConfig(xdg, Perfil));
    }

    [Theory]
    [InlineData("/opt/Pulso/Pulso.Avalonia", "\"/opt/Pulso/Pulso.Avalonia\"")]
    [InlineData("/home/a b/Pulso", "\"/home/a b/Pulso\"")]
    [InlineData("/x/\"q\"/p", "\"/x/\\\\\"q\\\\\"/p\"")]
    [InlineData("/x/$(id)/p", "\"/x/\\\\$(id)/p\"")]
    [InlineData("/x/`id`/p", "\"/x/\\\\`id\\\\`/p\"")]
    [InlineData("/x/100%/p", "\"/x/100%%/p\"")]
    [InlineData("/x/a\\b", "\"/x/a\\\\\\\\b\"")]
    public void EscapaLaRutaDeExec(string ruta, string esperado) => Assert.Equal(esperado, Escritorio.ArgumentoExec(ruta));

    [Theory]
    [InlineData("")]
    [InlineData("/x/a\nExec=calc")]
    [InlineData("/x/a\rb")]
    [InlineData("/x/a=b/Pulso")]
    public void RechazaRutasQueNoCabenEnUnaLinea(string ruta) => Assert.Null(Escritorio.ArgumentoExec(ruta));
}
