using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Pulso.Fuentes;
using Forms = System.Windows.Forms;

namespace Pulso;

public partial class MainWindow : Window
{
    readonly Config _config = Config.Cargar();
    readonly ClaudeFuente _claude = new();
    readonly CodexFuente _codex;
    readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    readonly DispatcherTimer _parpadeo = new();
    readonly DispatcherTimer _guardarPosicion = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly Random _azar = new();
    readonly Forms.NotifyIcon _bandeja;
    Personaje _personaje;
    Animo _animo = Animo.Fresco;
    string _clave = "";
    // Actividad: el uso subio hace poco. Solo entonces respira (animar sin parar cuesta CPU).
    double _antClaude = -1, _antCodex = -1;
    DateTime _ultimaSubida = DateTime.MinValue;
    bool _respirando;
    static readonly TimeSpan Actividad = TimeSpan.FromMinutes(2);

    public MainWindow()
    {
        InitializeComponent();
        _personaje = Personaje.Cargar(_config.Personaje);
        _codex = new CodexFuente(TimeSpan.FromMinutes(Math.Max(1, _config.MinutosCodex)));

        Topmost = _config.SiempreVisible;
        AplicarSoloMuneco();
        Loaded += (_, _) => { CacheMuneco.RenderAtScale = VisualTreeHelper.GetDpi(this).DpiScaleX; Colocar(); };
        LocationChanged += (_, _) => { _guardarPosicion.Stop(); _guardarPosicion.Start(); };
        _guardarPosicion.Tick += (_, _) => { _guardarPosicion.Stop(); _config.X = Left; _config.Y = Top; _config.Guardar(); };

        _claude.Cambio += _ => Dispatcher.BeginInvoke(Actualizar);
        _codex.Cambio += _ => Dispatcher.BeginInvoke(Actualizar);
        _claude.Leer();

        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        _parpadeo.Tick += (_, _) => Parpadear();
        ProgramarParpadeo();
        _parpadeo.Start();
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--capas") < 0)
            SourceInitialized += (_, _) => Vidrio.Aplicar(this);

        MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 1) try { DragMove(); } catch (InvalidOperationException) { } };
        Muneco.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { _config.SoloMuneco = !_config.SoloMuneco; _config.Guardar(); AplicarSoloMuneco(); e.Handled = true; } };
        ContextMenu = CrearMenu();

        _bandeja = new Forms.NotifyIcon
        {
            Icon = CargarIcono(),
            Text = "Villar JA Pulso",
            Visible = true,
        };
        _bandeja.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) { Show(); Activate(); }
            else if (e.Button == Forms.MouseButtons.Right) { Activate(); ContextMenu!.IsOpen = true; }
        };

        if (SinCache) Muneco.CacheMode = null;
        // --activo: simula uso subiendo (para medir el consumo mientras respira).
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--activo") >= 0) _ultimaSubida = DateTime.Now.AddYears(1);
        if (SinParpadeo) _parpadeo.IsEnabled = false;
        if (SinEfectos) { Panel.Effect = null; Ojo1.Effect = null; Ojo2.Effect = null; }
        Actualizar();
        CapturaSiSePide();
    }

    /// <summary>
    /// Pulso.exe --captura salida.png [--personaje id] [--uso n]: guarda una imagen del widget y sale.
    /// Sirve para revisar el diseno sin capturar el escritorio.
    /// </summary>
    void CapturaSiSePide()
    {
        var a = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(a, "--captura");
        if (i < 0 || i + 1 >= a.Length) return;
        var ruta = a[i + 1];
        var p = Array.IndexOf(a, "--personaje");
        if (p > 0 && p + 1 < a.Length) _personaje = Personaje.Cargar(a[p + 1]);
        var u = Array.IndexOf(a, "--uso");
        double? forzado = u > 0 && u + 1 < a.Length && double.TryParse(a[u + 1], System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null;
        _bandeja.Visible = false;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            if (forzado is { } f)
            {
                var ahora = DateTimeOffset.Now;
                var uso = new Uso(new Limite(f, ahora.AddHours(2)), new Limite(f / 3, ahora.AddDays(3)), ahora, "prueba");
                MedClaude.Mostrar(uso);
                _animo = Animos.De(f);
                _clave = _personaje.Clave(f, _animo);
                Sprite.Source = _personaje.Imagen(_clave);
                PonerOjos();
            }
            Respira.BeginAnimation(TranslateTransform.YProperty, null);
            UpdateLayout();
            var dpi = VisualTreeHelper.GetDpi(this);
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(
                (int)(Raiz.ActualWidth * 2 + 56), (int)(Raiz.ActualHeight * 2 + 56), 192, 192, PixelFormats.Pbgra32);
            var fondo = new DrawingVisual();
            using (var dc = fondo.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x5B, 0x6E, 0x8C)), null, new Rect(0, 0, bmp.Width, bmp.Height));
            }
            bmp.Render(fondo);
            bmp.Render(this);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using (var fs = System.IO.File.Create(ruta)) enc.Save(fs);
            Cerrar();
        };
        t.Start();
    }

    static System.Drawing.Icon CargarIcono()
    {
        var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/pulso.ico"))?.Stream;
        return s is null ? System.Drawing.SystemIcons.Application : new System.Drawing.Icon(s);
    }

    void Colocar()
    {
        var area = SystemParameters.WorkArea;
        if (_config.X is { } x && _config.Y is { } y
            && x > SystemParameters.VirtualScreenLeft - 50 && x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
            && y > SystemParameters.VirtualScreenTop - 50 && y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
        {
            Left = x; Top = y;
        }
        else
        {
            Left = area.Right - ActualWidth - 8;
            Top = area.Bottom - ActualHeight - 8;
        }
    }

    void AplicarSoloMuneco()
    {
        var solo = _config.SoloMuneco;
        Datos.Visibility = solo ? Visibility.Collapsed : Visibility.Visible;
        ColDatos.Width = solo ? new GridLength(0) : new GridLength(176);
        Panel.Visibility = solo ? Visibility.Collapsed : Visibility.Visible;
        Contenido.Margin = solo ? new Thickness(0) : new Thickness(10, 8, 18, 12);
    }

    // ---------- datos ----------

    void Actualizar()
    {
        var claude = _claude.Ultimo;
        var codex = _codex.Ultimo;
        MedClaude.Mostrar(claude);
        MedCodex.Mostrar(codex);

        // El muñeco sigue al servicio mas apretado: lo que queda es lo del que menos tiene.
        var usado = Math.Max(claude?.Peor ?? 0, codex?.Peor ?? 0);
        // Solo cuenta como actividad que el uso de un servicio suba respecto a su lectura anterior
        // (la primera lectura de cada uno no cuenta).
        if (Subio(claude, ref _antClaude) | Subio(codex, ref _antCodex)) _ultimaSubida = DateTime.Now;
        var animo = Animos.De(usado);
        var clave = _personaje.Clave(usado, animo);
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
        var texto = $"Claude {Pct(claude)} · Codex {Pct(codex)}";
        _bandeja.Text = texto.Length > 120 ? texto[..120] : texto;
        Muneco.ToolTip = $"{texto}\nDoble clic: {(_config.SoloMuneco ? "mostrar el panel" : "solo el muñeco")}";
    }

    static bool Subio(Uso? u, ref double anterior)
    {
        if (u is null) return false;
        var v = (u.CincoHoras?.Usado ?? 0) + (u.Semanal?.Usado ?? 0);
        var subio = anterior >= 0 && v > anterior + 0.01;
        anterior = v;
        return subio;
    }

    static string Pct(Uso? u) => u?.CincoHoras is { } l ? $"{Math.Round(l.UsadoAhora)}%" : "–";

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
            // Los ojos cansados caen: el borde de fuera mas bajo.
            g.Angle = signo * giro;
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
        if (!IsVisible) return;
        if (_animo == Animo.Dormido) { Dormir(); return; }
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(170), FillBehavior = FillBehavior.Stop };
        a.KeyFrames.Add(new EasingDoubleKeyFrame(0.08, KeyTime.FromPercent(0.45)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1)));
        Timeline.SetDesiredFrameRate(a, 30);
        Parpado1.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        Parpado2.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    /// <summary>Respiracion: 2-3 px arriba y abajo a 20 fps; mas lenta cuanto mas cansado.</summary>
    static readonly bool SinRespirar = Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-respirar") >= 0;
    static readonly bool SinParpadeo = Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-parpadeo") >= 0;
    static readonly bool SinCache = Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-cache") >= 0;
    static readonly bool SinEfectos = Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-efectos") >= 0;

    /// <summary>
    /// Respira (2-3 px arriba y abajo a 15 fps, mas lento cuanto mas cansado) solo mientras el uso
    /// sube: asi se ve que esta trabajando. En reposo queda quieto y solo parpadea.
    /// </summary>
    void Respirar(bool activo)
    {
        if (SinRespirar || SinParpadeo) activo = false;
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
        var personajes = new MenuItem { Header = "Personaje" };
        foreach (var id in Personaje.Todos)
        {
            var item = new MenuItem { Header = Personaje.Titulo(id), IsCheckable = true, IsChecked = id == _personaje.Id, Tag = id };
            item.Click += (_, _) => CambiarPersonaje(id, personajes);
            personajes.Items.Add(item);
        }
        menu.Items.Add(personajes);

        var siempre = new MenuItem { Header = "Siempre visible", IsCheckable = true, IsChecked = _config.SiempreVisible };
        siempre.Click += (_, _) => { _config.SiempreVisible = siempre.IsChecked; Topmost = siempre.IsChecked; _config.Guardar(); };
        menu.Items.Add(siempre);

        var solo = new MenuItem { Header = "Solo el muñeco", IsCheckable = true };
        menu.Opened += (_, _) => solo.IsChecked = _config.SoloMuneco;
        solo.Click += (_, _) => { _config.SoloMuneco = solo.IsChecked; _config.Guardar(); AplicarSoloMuneco(); };
        menu.Items.Add(solo);

        var inicio = new MenuItem { Header = "Iniciar con Windows", IsCheckable = true };
        menu.Opened += (_, _) => inicio.IsChecked = Config.IniciaConWindows;
        inicio.Click += (_, _) => Config.IniciaConWindows = inicio.IsChecked;
        menu.Items.Add(inicio);

        menu.Items.Add(new Separator());
        var leer = new MenuItem { Header = "Actualizar ahora" };
        leer.Click += async (_, _) => { _claude.Leer(); await _codex.Leer(); };
        menu.Items.Add(leer);
        var ocultar = new MenuItem { Header = "Ocultar (queda en la bandeja)" };
        ocultar.Click += (_, _) => Hide();
        menu.Items.Add(ocultar);
        var salir = new MenuItem { Header = "Salir" };
        salir.Click += (_, _) => Cerrar();
        menu.Items.Add(salir);
        return menu;
    }

    void CambiarPersonaje(string id, MenuItem padre)
    {
        foreach (MenuItem m in padre.Items) m.IsChecked = (string)m.Tag == id;
        _config.Personaje = id;
        _config.Guardar();
        _personaje = Personaje.Cargar(id);
        _clave = "";
        Actualizar();
    }

    void Cerrar()
    {
        _config.X = Left; _config.Y = Top; _config.Guardar();
        _bandeja.Visible = false;
        _bandeja.Dispose();
        _claude.Dispose();
        _codex.Dispose();
        Application.Current.Shutdown();
    }
}
