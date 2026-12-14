using Pulso.Nucleo;

namespace Pulso.Pruebas;

public class ModeloPruebas
{
    static readonly DateTimeOffset Ahora = new(2026, 12, 13, 20, 0, 0, TimeSpan.FromHours(-4));

    [Theory]
    [InlineData(0, Animo.Fresco)]
    [InlineData(39.9, Animo.Fresco)]
    [InlineData(40, Animo.Concentrado)]
    [InlineData(70, Animo.Cansado)]
    [InlineData(90, Animo.Agotado)]
    [InlineData(100, Animo.Dormido)]
    public void AnimoSegunUso(double uso, Animo esperado) => Assert.Equal(esperado, Animos.De(uso));

    [Fact]
    public void LaVentanaReiniciadaCuentaComoCero()
    {
        var l = new Limite(80, Ahora.AddMinutes(-1));
        Assert.Equal(0, l.UsadoEn(Ahora));
        Assert.Equal(80, new Limite(80, Ahora.AddMinutes(1)).UsadoEn(Ahora));
    }

    [Fact]
    public void ElPeorDeLasDosVentanasManda()
    {
        var u = new Uso(new Limite(20, null), new Limite(100, null), Ahora, "prueba");
        Assert.Equal(100, u.Peor);
    }

    [Fact]
    public void RitmoUniforme()
    {
        // Quedan 2 h de 5 h: ha pasado el 60 % de la ventana.
        var l = new Limite(42, Ahora.AddHours(2));
        Assert.Equal(60, Animos.Ritmo(l, TimeSpan.FromHours(5), Ahora)!.Value, 6);
        Assert.Null(Animos.Ritmo(new Limite(42, null), TimeSpan.FromHours(5), Ahora));
    }
}

public class QuedaPruebas
{
    static readonly DateTimeOffset Ahora = new(2026, 12, 13, 20, 0, 0, TimeSpan.FromHours(-4));

    [Fact]
    public void LoQueQuedaEsElComplemento()
    {
        var q = Queda.De(new Uso(new Limite(42, Ahora.AddHours(2)), new Limite(7, Ahora.AddDays(2)), Ahora, "p"), Ahora);
        Assert.Equal(58, q.Corta);
        Assert.Equal(93, q.Larga);
        Assert.Equal(58, q.Minimo);
        Assert.Equal(Ahora.AddHours(2), q.Vuelve);
    }

    [Fact]
    public void SemanaAgotadaDejaTodoACeroYVuelveConLaSemana()
    {
        var q = Queda.De(new Uso(new Limite(10, Ahora.AddHours(2)), new Limite(100, Ahora.AddDays(2)), Ahora, "p"), Ahora);
        Assert.Equal(0, q.Corta);
        Assert.Equal(0, q.Minimo);
        Assert.Equal(Ahora.AddDays(2), q.Vuelve);
    }
}

public class MedidaPruebas
{
    [Theory]
    [InlineData("queda", Medida.Usado, Medida.Queda)]
    [InlineData("usado", Medida.Queda, Medida.Usado)]
    [InlineData("servicio", Medida.Usado, Medida.Usado)]
    [InlineData("servicio", Medida.Queda, Medida.Queda)]
    public void PreferenciaYNativa(string pref, Medida nativa, Medida esperada) => Assert.Equal(esperada, Medidas.Elegir(pref, nativa));

    [Fact]
    public void ValorSegunMedida()
    {
        Assert.Equal(58, Medidas.Valor(Medida.Queda, 58));
        Assert.Equal(42, Medidas.Valor(Medida.Usado, 58));
    }
}

public class AvisoPruebas
{
    [Theory]
    [InlineData(null, 10.0, Aviso.Ninguno)]   // primera lectura
    [InlineData(45.0, 28.0, Aviso.BajoUmbral)]
    [InlineData(28.0, 20.0, Aviso.Ninguno)]     // ya estaba bajo: no se repite
    [InlineData(5.0, 0.0, Aviso.Agotado)]
    [InlineData(0.0, 100.0, Aviso.Volvio)]
    [InlineData(0.0, 0.0, Aviso.Ninguno)]
    public void SoloEnLosCruces(double? antes, double ahora, Aviso esperado) => Assert.Equal(esperado, Avisos.Que(antes, ahora, 30));
}

public class ProyeccionPruebas
{
    static readonly DateTimeOffset Ahora = new(2026, 12, 13, 15, 0, 0, TimeSpan.FromHours(-4));
    static List<(DateTimeOffset, double)> Serie(params (int min, double usado)[] p) => p.Select(x => (Ahora.AddMinutes(x.min), x.usado)).ToList();

    [Fact]
    public void AGastoConstanteSeAgotaAntesDelReinicio()
    {
        // 40 → 70 % en 30 min: 1 %/min; faltan 30 % → a las 15:30. Reinicio a las 17:00.
        var c = Proyeccion.Agotamiento(Serie((-30, 40), (-15, 55), (0, 70)), Ahora.AddHours(2), Ahora);
        Assert.Equal(Ahora.AddMinutes(30), c);
    }

    [Fact]
    public void SiLlegaAlReinicioNoHayProyeccion() =>
        Assert.Null(Proyeccion.Agotamiento(Serie((-30, 40), (0, 42)), Ahora.AddHours(1), Ahora));

    [Fact]
    public void SinGastoOConPocoTramoNoHayProyeccion()
    {
        Assert.Null(Proyeccion.Agotamiento(Serie((-30, 40), (0, 40)), Ahora.AddHours(2), Ahora));
        Assert.Null(Proyeccion.Agotamiento(Serie((-5, 40), (0, 60)), Ahora.AddHours(2), Ahora));
    }

    [Fact]
    public void TrasUnReinicioSoloCuentaLaVentanaNueva()
    {
        // 90 % y luego reinicio a 5 %: el tramo nuevo (5 → 25 en 20 min) da 1 %/min → +75 min.
        var c = Proyeccion.Agotamiento(Serie((-50, 85), (-40, 90), (-20, 5), (0, 25)), Ahora.AddHours(3), Ahora);
        Assert.Equal(Ahora.AddMinutes(75), c);
    }
}
