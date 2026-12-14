using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Pruebas;

/// <summary>Datos de ejemplo compartidos por las dos interfaces (WPF y Avalonia) en --captura.</summary>
public sealed class EjemplosPruebas
{
    sealed class Falso(string id) : ProveedorBase(id, id)
    {
        public override void Iniciar() { }
        public override Task Actualizar() => Task.CompletedTask;
    }

    [Fact]
    public void ClaudeUsa42YCodex12PorDefecto()
    {
        Assert.Equal(42, Ejemplos.Lectura(new Falso("claude")).Uso!.Corta!.Usado);
        Assert.Equal(12, Ejemplos.Lectura(new Falso("codex")).Uso!.Corta!.Usado);
    }

    [Fact]
    public void ElUsoForzadoSoloCambiaClaude()
    {
        Assert.Equal(85, Ejemplos.Lectura(new Falso("claude"), 85).Uso!.Corta!.Usado);
        Assert.Equal(12, Ejemplos.Lectura(new Falso("codex"), 85).Uso!.Corta!.Usado);
    }

    [Fact]
    public void ElHistorialDeEjemploCubre24Horas()
    {
        var h = Ejemplos.Historial();
        Assert.Equal(32, h.Count);
        Assert.True(h.Max(p => p.Cuando) - h.Min(p => p.Cuando) >= TimeSpan.FromHours(23.9));
    }

    [Theory]
    [InlineData(0.5, "<1 min")]
    [InlineData(42, "42 min")]
    [InlineData(125, "2 h 05 min")]
    [InlineData(60 * 24 * 3 + 240, "3 d 4 h")]
    public void FaltaEnTextoCorto(double minutos, string texto) => Assert.Equal(texto, Textos.Falta(TimeSpan.FromMinutes(minutos)));
}
