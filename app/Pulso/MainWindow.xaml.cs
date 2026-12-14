using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;
using Forms = System.Windows.Forms;

namespace Pulso;

public partial class MainWindow : Window
{
    readonly Config _config = Config.Cargar();
    readonly Historial _historial = new();
    readonly Catalogo _catalogo;
    readonly Dictionary<string, Medidor> _filas = new();
    readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    readonly DispatcherTimer _parpadeo = new();
    readonly DispatcherTimer _guardarPosicion = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DispatcherTimer _medirme = new() { Interval = TimeSpan.FromMinutes(15) };
    readonly Random _azar = new();
    readonly Forms.NotifyIcon _bandeja;
    Personaje _personaje;
    Animo _animo = Animo.Fresco;
    string _clave = "";
    // Actividad: el uso subio hace poco. Solo entonces respira (animar sin parar cuesta CPU).
    readonly Dictionary<string, double> _anterior = new();
    DateTime _ultimaSubida = DateTime.MinValue;
    bool _respirando;
    static readonly TimeSpan Actividad = TimeSpan.FromMinutes(2);
    // Medida del propio consumo (CPU media entre dos medidas).
    TimeSpan _cpuAntes;
    DateTime _cuandoAntes = DateTime.UtcNow;

    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    static readonly bool SinRespirar = Arg("--sin-respirar");
    static readonly bool SinParpadeo = Arg("--sin-parpadeo");
    // Si Windows tiene las animaciones desactivadas, no respira ni parpadea.
    static bool Quieto => SinParpadeo || !SystemParameters.ClientAreaAnimation;

    public MainWindow()
    {
        InitializeComponent();
        _personaje = Personaje.Cargar(Captura.Personaje ?? _config.Personaje);
        if (Captura.Vista is { } v) _config.Vista = v;
        _catalogo = new Catalogo(_config, _historial);

        Topmost = _config.SiempreVisible;
        AplicarVista();
        Loaded += (_, _) => { CacheMuneco.RenderAtScale = VisualTreeHelper.GetDpi(this).DpiScaleX; Colocar(); };
        LocationChanged += (_, _) => { if (!Captura.Activa) { _guardarPosicion.Stop(); _guardarPosicion.Start(); } };
        _guardarPosicion.Tick += (_, _) => { _guardarPosicion.Stop(); _config.X = Left; _config.Y = Top; _config.Guardar(); };
        if (!Arg("--capas")) SourceInitialized += (_, _) => Vidrio.Aplicar(this);

        _catalogo.Cambio += _ => Dispatcher.BeginInvoke(Actualizar);
        _catalogo.Lista += () => Dispatcher.BeginInvoke(() => { RehacerFilas(); Actualizar(); });

        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        _parpadeo.Tick += (_, _) => Parpadear();
        ProgramarParpadeo();
        if (!Quieto) _parpadeo.Start();
        _cpuAntes = Process.GetCurrentProcess().TotalProcessorTime;
        _medirme.Tick += (_, _) => Medirme();
        _medirme.Start();

        MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 1) try { DragMove(); } catch (InvalidOperationException) { } };
        Muneco.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount != 2) return;
            _config.Vista = _config.Vista == "minima" ? "completa" : "minima";
            _config.Guardar();
            AplicarVista();
            e.Handled = true;
        };
        ContextMenu = CrearMenu();

        _bandeja = new Forms.NotifyIcon { Icon = CargarIcono(), Text = "Villar JA Pulso", Visible = true };
        _bandeja.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) { Show(); Activate(); }
            else if (e.Button == Forms.MouseButtons.Right) { Activate(); ContextMenu!.IsOpen = true; }
        };

        if (Arg("--sin-cache")) Muneco.CacheMode = null;
        // --activo: simula uso subiendo (para medir el consumo mientras respira).
        if (Arg("--activo")) _ultimaSubida = DateTime.Now.AddYears(1);

        if (!Captura.Activa) _historial.Podar(_config.DiasHistorial);
        _catalogo.Iniciar(arrancar: !Captura.Activa);
        RehacerFilas();
        Actualizar();
        Captura.SiSePide(this);
    }

    static System.Drawing.Icon CargarIcono()
    {
        var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/pulso.ico"))?.Stream;
        return s is null ? System.Drawing.SystemIcons.Application : new System.Drawing.Icon(s);
    }

    void Colocar()
    {
        if (_config.X is { } x && _config.Y is { } y
            && x > SystemParameters.VirtualScreenLeft - 50 && x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
            && y > SystemParameters.VirtualScreenTop - 50 && y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
        {
            Left = x; Top = y;
        }
        else
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - ActualWidth - 8;
            Top = area.Bottom - ActualHeight - 8;
        }
    }

    void AplicarVista()
    {
        var minima = _config.Vista == "minima";
        Datos.Visibility = minima ? Visibility.Collapsed : Visibility.Visible;
        ColDatos.Width = minima ? new GridLength(0) : new GridLength(_config.Vista == "compacta" ? 150 : 190);
        Panel.Visibility = minima ? Visibility.Collapsed : Visibility.Visible;
        Contenido.Margin = minima ? new Thickness(0) : new Thickness(10, 8, 18, 12);
        foreach (var m in _filas.Values) m.Compacto = _config.Vista == "compacta";
    }

    // ---------- datos ----------

    void RehacerFilas()
    {
        Filas.Children.Clear();
        _filas.Clear();
        var primero = true;
        foreach (var p in _catalogo.Encendidos)
        {
            var m = new Medidor { Margin = new Thickness(0, primero ? 0 : 12, 0, 0), Compacto = _config.Vista == "compacta" };
            _filas[p.Id] = m;
            Filas.Children.Add(m);
            primero = false;
        }
        Vacio.Visibility = _filas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Actualizar()
    {
        var ahora = DateTimeOffset.Now;
        var encendidos = _catalogo.Encendidos;
        foreach (var p in encendidos)
            if (_filas.TryGetValue(p.Id, out var m)) m.Mostrar(Lecturas.Para(p, Captura.Activa), p.VentanaCorta);

        // Muñeco: sigue al proveedor con menos margen (lo que queda del mas apretado).
        var conDatos = encendidos.Select(p => Lecturas.Para(p, Captura.Activa)).Where(l => l.Uso is not null).ToList();
        var queda = conDatos.Count == 0 ? 100 : conDatos.Min(l => Queda.De(l.Uso!, ahora).Minimo);
        foreach (var p in conDatos)
        {
            var v = p.Uso!.Peor;
            if (_anterior.TryGetValue(p.Proveedor, out var antes) && v > antes + 0.01) _ultimaSubida = DateTime.Now;
            _anterior[p.Proveedor] = v;
        }
        var animo = Animos.De(100 - queda);
        var clave = _personaje.Clave(100 - queda, animo);
        if (clave != _clave || animo != _animo)
        {
            _animo = animo;
            _clave = clave;
            Sprite.Source = _personaje.Imagen(clave);
            PonerOjos();
            _respirando = false;
        }
        Respirar(DateTime.Now - _ultimaSubida < Actividad);
        Estado.Text = animo switch
        {
            Animo.Fresco => "con energía",
            Animo.Concentrado => "a buen ritmo",
            Animo.Cansado => "cansándose",
            Animo.Agotado => "casi sin energía",
            _ => "descansando",
        };

        var textos = encendidos.Select(p => p.Actual.Uso is { } u ? $"{p.Nombre}: queda {Math.Round(Queda.De(u, ahora).Corta ?? 0)}%" : $"{p.Nombre}: –");
        var texto = string.Join(" · ", textos);
        _bandeja.Text = texto.Length > 120 ? texto[..120] : texto;
        Muneco.ToolTip = $"{texto}\nDoble clic: {(_config.Vista == "minima" ? "mostrar el panel" : "solo el muñeco")}";
    }

    void Medirme()
    {
        var p = Process.GetCurrentProcess();
        var cpu = p.TotalProcessorTime;
        var ahora = DateTime.UtcNow;
        var pct = (cpu - _cpuAntes).TotalMilliseconds / (ahora - _cuandoAntes).TotalMilliseconds * 100;
        _cpuAntes = cpu;
        _cuandoAntes = ahora;
        _historial.RegistrarWidget(pct, p.PrivateMemorySize64 / 1024.0 / 1024.0);
    }

    // ---------- cara ----------

    void PonerOjos()
    {
        var o = _personaje.OjosDe(_clave);
        var lado = Muneco.Width;
        var alto = o.Alto * lado;
        var (factor, giro, ancho) = _animo switch
        {
            Animo.Fresco => (1.0, 0.0, 0.56),
            Animo.Concentrado => (0.62, 0.0, 0.62),
            Animo.Cansado => (0.42, 7.0, 0.66),
            Animo.Agotado => (0.26, 14.0, 0.70),
            _ => (0.13, 0.0, 0.85),
        };
        foreach (var (ojo, x, y, g, signo) in new[] { (Ojo1, o.X1, o.Y1, Giro1, -1), (Ojo2, o.X2, o.Y2, Giro2, 1) })
        {
            var w = alto * ancho;
            var h = Math.Max(2.2, alto * factor);
            ojo.Width = w;
            ojo.Height = h;
            ojo.RadiusX = ojo.RadiusY = Math.Min(w, h) / 2;
            g.Angle = signo * giro; // los ojos cansados caen hacia fuera
            Canvas.SetLeft(ojo, x * lado - w / 2);
            Canvas.SetTop(ojo, y * lado - h / 2 + (alto - h) * 0.25);
        }
        Zeta.BeginAnimation(OpacityProperty, null);
        Zeta.Opacity = 0;
    }

    void ProgramarParpadeo() => _parpadeo.Interval = TimeSpan.FromMilliseconds(_azar.Next(4000, 9000));

    void Parpadear()
    {
        ProgramarParpadeo();
        if (!IsVisible || Quieto) return;
        if (_animo == Animo.Dormido) { Dormir(); return; }
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(170), FillBehavior = FillBehavior.Stop };
        a.KeyFrames.Add(new EasingDoubleKeyFrame(0.08, KeyTime.FromPercent(0.45)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1)));
        Timeline.SetDesiredFrameRate(a, 30);
        Parpado1.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        Parpado2.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    /// <summary>
    /// Respira (2-3 px arriba y abajo a 15 fps, mas lento cuanto mas cansado) solo mientras el uso
    /// sube: asi se ve que esta trabajando. En reposo queda quieto y solo parpadea.
    /// </summary>
    void Respirar(bool activo)
    {
        if (SinRespirar || Quieto) activo = false;
        if (activo == _respirando) return;
        _respirando = activo;
        if (!activo)
        {
            Respira.BeginAnimation(TranslateTransform.YProperty, null);
            return;
        }
        var segundos = _animo switch { Animo.Fresco => 1.7, Animo.Concentrado => 1.5, Animo.Cansado => 2.4, Animo.Agotado => 3.0, _ => 3.6 };
        var a = new DoubleAnimation(0, _animo >= Animo.Agotado ? -1.5 : -2.5, TimeSpan.FromSeconds(segundos))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        Timeline.SetDesiredFrameRate(a, 15);
        Respira.BeginAnimation(TranslateTransform.YProperty, a);
    }

    void Dormir()
    {
        // Una «z» que sube y se desvanece; se repite con el temporizador del parpadeo, sin bucle.
        var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
        var op = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(4) };
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromPercent(0.25)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0.7)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        var sube = new DoubleAnimation(4, -14, TimeSpan.FromSeconds(2.8));
        Timeline.SetDesiredFrameRate(sb, 20);
        Storyboard.SetTarget(op, Zeta); Storyboard.SetTargetProperty(op, new PropertyPath(OpacityProperty));
        Storyboard.SetTarget(sube, Zeta); Storyboard.SetTargetProperty(sube, new PropertyPath("RenderTransform.Y"));
        sb.Children.Add(op); sb.Children.Add(sube);
        sb.Begin();
    }

    // ---------- menu ----------

    ContextMenu CrearMenu()
    {
        var menu = new ContextMenu { Style = (Style)FindResource("MenuOscuro") };

        var proveedores = new MenuItem { Header = "Proveedores" };
        menu.Opened += (_, _) =>
        {
            proveedores.Items.Clear();
            foreach (var p in _catalogo.Todos)
            {
                var item = new MenuItem { Header = p.Nombre, IsCheckable = true, IsChecked = _config.Encendido(p.Id) };
                item.Click += (_, _) => _catalogo.Encender(p.Id, item.IsChecked);
                proveedores.Items.Add(item);
            }
            proveedores.Items.Add(new Separator());
            var carpeta = new MenuItem { Header = "Añadir por archivo… (abre la carpeta)" };
            carpeta.Click += (_, _) => AbrirCarpeta(Rutas.ProveedoresPorArchivo);
            proveedores.Items.Add(carpeta);
        };
        menu.Items.Add(proveedores);

        var sonda = new MenuItem { Header = $"Sonda de Claude (cada {_config.MinutosSonda} min si lo usas)", IsCheckable = true };
        menu.Opened += (_, _) => sonda.IsChecked = _config.SondaClaude;
        sonda.Click += (_, _) => { _config.SondaClaude = sonda.IsChecked; _config.Guardar(); };
        menu.Items.Add(sonda);

        var vista = new MenuItem { Header = "Vista" };
        foreach (var (id, titulo) in new[] { ("completa", "Completa"), ("compacta", "Compacta"), ("minima", "Solo el muñeco") })
        {
            var item = new MenuItem { Header = titulo, IsCheckable = true, Tag = id };
            item.Click += (_, _) => { _config.Vista = id; _config.Guardar(); AplicarVista(); };
            vista.Items.Add(item);
        }
        menu.Opened += (_, _) => { foreach (MenuItem m in vista.Items) m.IsChecked = (string)m.Tag == _config.Vista; };
        menu.Items.Add(vista);

        var personajes = new MenuItem { Header = "Personaje" };
        foreach (var id in Personaje.Todos)
        {
            var item = new MenuItem { Header = Personaje.Titulo(id), IsCheckable = true, Tag = id };
            item.Click += (_, _) => CambiarPersonaje(id);
            personajes.Items.Add(item);
        }
        menu.Opened += (_, _) => { foreach (MenuItem m in personajes.Items) m.IsChecked = (string)m.Tag == _personaje.Id; };
        menu.Items.Add(personajes);

        var siempre = new MenuItem { Header = "Siempre visible", IsCheckable = true };
        menu.Opened += (_, _) => siempre.IsChecked = _config.SiempreVisible;
        siempre.Click += (_, _) => { _config.SiempreVisible = siempre.IsChecked; Topmost = siempre.IsChecked; _config.Guardar(); };
        menu.Items.Add(siempre);

        var inicio = new MenuItem { Header = "Iniciar con Windows", IsCheckable = true };
        menu.Opened += (_, _) => inicio.IsChecked = Inicio.ConWindows;
        inicio.Click += (_, _) => Inicio.ConWindows = inicio.IsChecked;
        menu.Items.Add(inicio);

        menu.Items.Add(new Separator());
        var historial = new MenuItem { Header = "Historial de consumo" };
        var csv = new MenuItem { Header = "Exportar CSV (últimos 30 días)" };
        csv.Click += (_, _) => ExportarCsv();
        var carpetaHist = new MenuItem { Header = "Abrir la carpeta del historial" };
        carpetaHist.Click += (_, _) => AbrirCarpeta(Rutas.Historial);
        historial.Items.Add(csv);
        historial.Items.Add(carpetaHist);
        menu.Items.Add(historial);

        var leer = new MenuItem { Header = "Actualizar ahora" };
        leer.Click += async (_, _) => await _catalogo.ActualizarTodos();
        menu.Items.Add(leer);
        var ocultar = new MenuItem { Header = "Ocultar (queda en la bandeja)" };
        ocultar.Click += (_, _) => Hide();
        menu.Items.Add(ocultar);
        var salir = new MenuItem { Header = "Salir" };
        salir.Click += (_, _) => Cerrar();
        menu.Items.Add(salir);
        return menu;
    }

    static void AbrirCarpeta(string ruta)
    {
        Directory.CreateDirectory(ruta);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{ruta}\"") { UseShellExecute = true });
    }

    void ExportarCsv()
    {
        var puntos = _historial.Desde(DateTimeOffset.Now.AddDays(-30));
        var ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"pulso-consumo-{DateTime.Now:yyyy-MM-dd}.csv");
        // Con BOM: Excel lo abre en UTF-8 y respeta las tildes.
        File.WriteAllText(ruta, Historial.Csv(puntos), new System.Text.UTF8Encoding(true));
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{ruta}\"") { UseShellExecute = true });
    }

    void CambiarPersonaje(string id)
    {
        _config.Personaje = id;
        _config.Guardar();
        _personaje = Personaje.Cargar(id);
        _clave = "";
        Actualizar();
    }

    internal void Cerrar()
    {
        _config.X = Left; _config.Y = Top; _config.Guardar();
        _bandeja.Visible = false;
        _bandeja.Dispose();
        _catalogo.Dispose();
        Application.Current.Shutdown();
    }

    internal FrameworkElement RaizVisual => Raiz;
    internal void QuitarBandeja() => _bandeja.Visible = false;
    internal void Detener() => Respira.BeginAnimation(TranslateTransform.YProperty, null);
}
