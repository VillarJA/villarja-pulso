using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>Horario sin avisos y anclar a una esquina (docs/diseno/propuestas.md).</summary>
public sealed class ComodidadPruebas
{
    static DateTime H(int hora) => new(2026, 12, 15, hora, 30, 0);

    [Theory]
    [InlineData(23, true)]
    [InlineData(2, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(12, false)]
    [InlineData(21, false)]
    [InlineData(22, true)]
    public void SilencioCruzaLaMedianoche(int hora, bool calla) => Assert.Equal(calla, Silencio.Ahora(H(hora), 22, 7));

    [Theory]
    [InlineData(13, true)]
    [InlineData(14, false)]
    [InlineData(12, false)]
    public void SilencioDentroDelDia(int hora, bool calla) => Assert.Equal(calla, Silencio.Ahora(H(hora), 13, 14));

    [Fact]
    public void DeSerieSiempreAvisa()
    {
        var c = new Config();
        Assert.False(c.HorarioSinAvisos);
        Assert.False(c.EnSilencio(H(3)));
        c.HorarioSinAvisos = true;
        Assert.True(c.EnSilencio(H(3)));
        Assert.False(c.EnSilencio(H(10)));
    }

    [Fact]
    public void MismaHoraNoCalla() => Assert.False(Silencio.Ahora(H(5), 5, 5));

    [Theory]
    [InlineData("abajo-derecha", 1672, 842)]
    [InlineData("abajo-izquierda", 8, 842)]
    [InlineData("arriba-derecha", 1672, 8)]
    [InlineData("arriba-izquierda", 8, 8)]
    public void PosicionEnCadaEsquina(string esquina, double x, double y)
    {
        // Area de 1920x1040 (barra de tareas de 40), ventana de 240x190.
        var (px, py) = Anclaje.Posicion(esquina, 0, 0, 1920, 1040, 240, 190);
        Assert.Equal(x, px);
        Assert.Equal(y, py);
    }

    [Theory]
    [InlineData(1500, 800, "abajo-derecha")]
    [InlineData(100, 800, "abajo-izquierda")]
    [InlineData(1500, 50, "arriba-derecha")]
    [InlineData(100, 50, "arriba-izquierda")]
    public void SeAnclaALaMasCercana(double x, double y, string esquina) =>
        Assert.Equal(esquina, Anclaje.MasCercana(0, 0, 1920, 1040, x, y, 240, 190));

    [Fact]
    public void SegundoMonitor() =>
        Assert.Equal((1920 + 1920 - 240 - 8.0, 1040 - 190 - 8.0), Anclaje.Posicion("abajo-derecha", 1920, 0, 1920, 1040, 240, 190));
}
