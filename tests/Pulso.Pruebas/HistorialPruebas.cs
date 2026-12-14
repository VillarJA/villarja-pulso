using Pulso.Nucleo;

namespace Pulso.Pruebas;

public sealed class HistorialPruebas : IDisposable
{
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-pruebas-" + Guid.NewGuid().ToString("N"));
    static readonly DateTimeOffset T0 = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
    static Uso U(double c, double l) => new(new Limite(c, T0.AddDays(1)), new Limite(l, T0.AddDays(7)), T0, "prueba");

    [Fact]
    public void SoloGuardaSiCambiaOCada15Minutos()
    {
        var h = new Historial(_carpeta);
        Assert.True(h.RegistrarUso("claude", U(10, 2), T0));
        Assert.False(h.RegistrarUso("claude", U(10.2, 2), T0.AddMinutes(1)));   // < 0,5 puntos
        Assert.True(h.RegistrarUso("claude", U(11, 2), T0.AddMinutes(2)));     // cambio
        Assert.True(h.RegistrarUso("claude", U(11, 2), T0.AddMinutes(20)));    // 15 min sin punto
        Assert.True(h.RegistrarUso("codex", U(11, 2), T0.AddMinutes(20)));     // otro proveedor
        Assert.Equal(4, h.Desde(T0.AddDays(-1)).Count);
    }

    [Fact]
    public void ResumenPorDiaYCsv()
    {
        var h = new Historial(_carpeta);
        h.RegistrarUso("claude", U(40, 5), T0);
        h.RegistrarUso("claude", U(90, 6), T0.AddHours(1));
        h.RegistrarSonda(0.004, true, T0.AddHours(1));
        h.RegistrarSonda(0.03, false, T0.AddHours(2));
        h.RegistrarWidget(1.9, 52, T0.AddHours(2));
        h.RegistrarIncidencia("codex", "Codex no responde", T0.AddHours(3));
        var puntos = h.Desde(T0.AddDays(-1));
        var dias = Historial.PorDia(puntos, TimeZoneInfo.Utc);
        var d = Assert.Single(dias);
        Assert.Equal(90, d.Proveedores["claude"].MaxCorta);
        Assert.Equal(6, d.Proveedores["claude"].MaxLarga);
        Assert.Equal(2, d.Sondas);
        Assert.Equal(0.034, d.UsdSondas, 6);
        Assert.Equal(52, d.MbMax);
        Assert.Equal(1, d.Errores);

        var csv = Historial.Csv(puntos, TimeZoneInfo.Utc);
        Assert.StartsWith("fecha;hora;clase;proveedor;", csv);
        Assert.Contains("2026-12-13;13:00:00;uso;claude;90;6;prueba", csv);
        Assert.Equal(7, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public void PodarBorraSoloMesesViejos()
    {
        var h = new Historial(_carpeta);
        h.RegistrarUso("claude", U(10, 1), new DateTimeOffset(2026, 8, 3, 0, 0, 0, TimeSpan.Zero));
        h.RegistrarUso("claude", U(20, 1), T0);
        Assert.Equal(1, h.Podar(90, T0));
        Assert.Single(h.Desde(DateTimeOffset.MinValue));
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }
}
