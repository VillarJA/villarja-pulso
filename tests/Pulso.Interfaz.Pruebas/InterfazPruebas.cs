using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Pulso.Av;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Interfaz.Pruebas;

/// <summary>La app de Avalonia sin pantalla, dibujando de verdad con Skia (para poder capturar).</summary>
public static class Aplicacion
{
    // Una sola sesion para todas las pruebas: Avalonia se inicia una vez por proceso.
    static readonly Lazy<HeadlessUnitTestSession> Sesion = new(() => HeadlessUnitTestSession.StartNew(typeof(Aplicacion)));

    /// <summary>Corre la prueba en el hilo de la interfaz de Avalonia.</summary>
    public static Task En(Action prueba) => Sesion.Value.Dispatch(prueba, TestContext.Current.CancellationToken);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .WithInterFont();
}

/// <summary>
/// La interfaz Avalonia en cualquier sistema (en la CI, Linux): cada vista, cada personaje propio y
/// las ventanas de Ajustes e Historial se dibujan con los datos de ejemplo del nucleo, sin
/// proveedores ni sondas (modo captura) y en una carpeta de datos temporal. Las capturas quedan en
/// PULSO_CAPTURAS (o en «capturas» junto a las pruebas) para mirarlas.
/// </summary>
public sealed class InterfazPruebas : IDisposable
{
    static readonly string Salida = Environment.GetEnvironmentVariable("PULSO_CAPTURAS") is { Length: > 0 } s
        ? s : Path.Combine(AppContext.BaseDirectory, "capturas");
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-interfaz-" + Guid.NewGuid().ToString("N"));
    readonly string _antesDatos = Rutas.Datos, _antesConfig = Rutas.Config;

    public InterfazPruebas()
    {
        Rutas.Datos = Path.Combine(_carpeta, "datos");
        Rutas.Config = Path.Combine(_carpeta, "config");
        Directory.CreateDirectory(Salida);
    }

    static void Argumentos(params string[] extra) => Captura.A = ["Pulso.Avalonia", "--captura", "prueba.png", .. extra];

    /// <summary>Deja correr el dibujo y devuelve el fotograma, que no puede estar vacio ni ser liso.</summary>
    static void Capturar(TopLevel t, string nombre)
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
        var foto = t.CaptureRenderedFrame();
        Assert.NotNull(foto);
        Assert.True(foto.PixelSize.Width > 50 && foto.PixelSize.Height > 50, $"{nombre}: {foto.PixelSize}");
        var ruta = Path.Combine(Salida, nombre + ".png");
#pragma warning disable CS0618 // Save(string) obsoleto en Avalonia 12, sin alternativa PNG publica aun
        foto.Save(ruta);
#pragma warning restore CS0618
        Assert.True(new FileInfo(ruta).Length > 2000, $"{nombre}: la captura sale casi vacia");
    }

    static void Cerrar(MainWindow w) { w.Cerrar(); w.Close(); }

    [Theory]
    [InlineData("duo")]
    [InlineData("lista")]
    [InlineData("tira")]
    [InlineData("compacta")]
    [InlineData("minima")]
    public Task CadaVistaSeDibuja(string vista) => Aplicacion.En(() =>
    {
        Argumentos("--vista", vista);
        var w = new MainWindow();
        w.Show();
        Capturar(w, $"vista-{vista}");
        Cerrar(w);
    });

    [Theory]
    [InlineData("gota")]
    [InlineData("vela")]
    [InlineData("reloj")]
    [InlineData("luciernaga")]
    [InlineData("pulso")]
    [InlineData("bit")]
    [InlineData("clawd")]
    public Task CadaPersonajeSeDibuja(string personaje) => Aplicacion.En(() =>
    {
        // Los de Codex no: se descargan de su sitio la primera vez (no en las pruebas).
        Argumentos("--personaje", personaje, "--uso", "62");
        var w = new MainWindow();
        w.Show();
        Capturar(w, $"personaje-{personaje}");
        Cerrar(w);
    });

    /// <summary>Versiones de prueba para el «Acerca de»: una novedad pendiente o ninguna.</summary>
    sealed class VersionesFalsas(Novedad? pendiente) : IVersiones
    {
        public int Actualizaciones;
        public Version Actual => new(0, 14, 0);
        public string Compilacion => "abc1234";
        public Novedad? Pendiente => pendiente;
        public bool Instalando => false;
        public bool PuedeActualizar => true;
        public Task<(Novedad? Novedad, bool Ok)> Comprobar() => Task.FromResult((pendiente, true));
        public Task Actualizar() { Actualizaciones++; return Task.CompletedTask; }
    }

    [Fact]
    public Task AcercaDeDiceLaVersionYOfreceLaNueva() => Aplicacion.En(() =>
    {
        var n = new Novedad(new Version(0, 15, 0), $"https://github.com/{Actualizacion.Repo}/releases/tag/v0.15.0", "z", "s");
        var v = new VersionesFalsas(n);
        var a = new AcercaDe(v, ISistema.Actual, "gota");
        a.Show();
        Dispatcher.UIThread.RunJobs();
        Capturar(a, "ventana-acerca");
        var textos = a.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.Contains("Versión 0.14.0", textos);
        Assert.Contains("Hay una versión nueva: 0.15.0", textos);
        var boton = a.GetVisualDescendants().OfType<Button>().First(b => (b.Content as string) == "Actualizar ahora");
        boton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, v.Actualizaciones);
        a.Close();
    });

    [Fact]
    public Task AjustesSeDibujanYAplican() => Aplicacion.En(() =>
    {
        Argumentos("--ventana", "ajustes");
        var config = Config.Cargar();
        var catalogo = new Catalogo(config, new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);
        var aplicados = 0;
        var a = new Ajustes(config, catalogo, new Historial(Path.Combine(_carpeta, "historial")), ISistema.Actual, () => aplicados++);
        a.Show();
        Capturar(a, "ventana-ajustes");

        // Elegir «Lista» la guarda y la aplica, sin «Guardar».
        var lista = a.GetVisualDescendants().OfType<RadioButton>().First(r => (r.Content as string) == "Lista");
        lista.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("lista", config.Vista);
        Assert.True(aplicados > 0);
        Assert.Equal("lista", Config.Cargar().Vista);
        a.Close();
        catalogo.Dispose();
    });

    [Fact]
    public Task HistorialSeDibujaConSusDosPestanas() => Aplicacion.En(() =>
    {
        Argumentos("--ventana", "historial");
        var config = Config.Cargar();
        var catalogo = new Catalogo(config, new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);
        var h = new HistorialVentana(new Historial(Path.Combine(_carpeta, "historial")), catalogo.Encendidos, ISistema.Actual, Ejemplos.Historial);
        h.Show();
        Capturar(h, "ventana-historial-24h");
        Assert.Contains(h.GetVisualDescendants(), v => v is Grafica);

        var semana = h.GetVisualDescendants().OfType<RadioButton>().First(r => (r.Content as string) == "7 días");
        semana.IsChecked = true;
        Capturar(h, "ventana-historial-7d");
        Assert.Contains(h.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Por día");
        h.Close();
        catalogo.Dispose();
    });

    [Fact]
    public Task HistorialVacioLoDice() => Aplicacion.En(() =>
    {
        var config = Config.Cargar();
        var catalogo = new Catalogo(config, new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);
        var h = new HistorialVentana(new Historial(Path.Combine(_carpeta, "historial-vacio")), catalogo.Encendidos, ISistema.Actual);
        h.Show();
        Capturar(h, "ventana-historial-vacio");
        Assert.Contains(h.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Aún no hay historial");
        h.Close();
        catalogo.Dispose();
    });

    public void Dispose()
    {
        Rutas.Datos = _antesDatos;
        Rutas.Config = _antesConfig;
        Captura.A = Environment.GetCommandLineArgs();
        try { Directory.Delete(_carpeta, recursive: true); } catch (IOException) { }
    }
}
