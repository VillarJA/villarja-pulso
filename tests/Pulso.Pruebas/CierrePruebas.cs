using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>«Pulso.exe --cerrar»: la señal por carpeta (lo usan el instalador y el desinstalador).</summary>
public sealed class CierrePruebas
{
    [Fact]
    public void ElNombreDependeSoloDeLaCarpeta()
    {
        var a = Path.Combine(Path.GetTempPath(), "Pulso A");
        Assert.Equal(Cierre.Nombre(a), Cierre.Nombre(a.ToUpperInvariant() + Path.DirectorySeparatorChar));
        Assert.NotEqual(Cierre.Nombre(a), Cierre.Nombre(a + "2"));
        Assert.StartsWith(@"Local\VillarJA.Pulso.Cerrar.", Cierre.Nombre(a));
    }

    [Fact]
    public void LaInstanciaDeEsaCarpetaSeCierraYNingunaOtra()
    {
        if (!OperatingSystem.IsWindows()) { Assert.False(Cierre.Pedir(TimeSpan.Zero)); return; }
        var carpeta = Path.Combine(Path.GetTempPath(), "pulso-cierre-" + Guid.NewGuid().ToString("N"));
        var otra = carpeta + "-otra";
        var cerrada = new ManualResetEventSlim();
        IDisposable? oyente = null;
        oyente = Cierre.Escuchar(() => { cerrada.Set(); oyente?.Dispose(); }, carpeta);
        using var ajena = Cierre.Escuchar(() => throw new InvalidOperationException("no era esta"), otra);
        Assert.True(Cierre.Pedir(TimeSpan.FromSeconds(5), carpeta));
        Assert.True(cerrada.IsSet);
        Assert.False(Cierre.Pedir(TimeSpan.FromMilliseconds(200), carpeta)); // ya no hay ninguna
    }
}
