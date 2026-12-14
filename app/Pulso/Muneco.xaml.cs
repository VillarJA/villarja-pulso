using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Un personaje con su cara: sprite (sin ojos) + ojos en vector, parpadeo, respiracion y «z».
/// Coste: nada se anima en reposo salvo un parpadeo de 170 ms cada 4-9 s; respira solo mientras su
/// servicio esta gastando. Un solo reloj de parpadeo para todos los muñecos.
/// </summary>
public partial class Muneco : UserControl
{
    static readonly DispatcherTimer Reloj = new();
    static readonly Random Azar = new();
    static event Action? Tic;
    static Muneco()
    {
        Reloj.Interval = TimeSpan.FromSeconds(4);
        Reloj.Tick += (_, _) => { Reloj.Interval = TimeSpan.FromMilliseconds(Azar.Next(4000, 9000)); Tic?.Invoke(); };
    }

    /// <summary>Animaciones de Windows desactivadas o --sin-parpadeo: quieto del todo.</summary>
    public static bool Quieto => Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-parpadeo") >= 0 || !SystemParameters.ClientAreaAnimation;

    /// <summary>Tamaño del widget (Ajustes): la textura del muñeco se dibuja a esa escala, nitida.</summary>
    public static double Escala { get; set; } = 1;

    Personaje? _personaje;
    string _clave = "";
    Animo _animo;
    bool _respirando, _gris;
    int _turno;

    public Muneco()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            Cache.RenderAtScale = VisualTreeHelper.GetDpi(this).DpiScaleX * Escala;
            Tic += AlTic;
            if (!Quieto && !Reloj.IsEnabled) Reloj.Start();
        };
        // Fuera del arbol, el reloj de respirar se para (si no, lo retiene y sigue corriendo).
        Unloaded += (_, _) => { Tic -= AlTic; Parar(); PararRespiracion(); _respirando = false; };
        _fotograma.Tick += (_, _) => SiguienteFotograma();
        _respiracion.Tick += (_, _) => PasoRespirar();
        _turno = Azar.Next(3);
    }

    /// <summary>Pinta el personaje para lo que queda (0-100). Solo cambia lo que hace falta.</summary>
    public void Poner(Personaje personaje, double queda, bool gris = false)
    {
        var usado = 100 - queda;
        var animo = Animos.De(usado);
        var clave = personaje.Clave(usado, animo);
        if (ReferenceEquals(personaje, _personaje) && clave == _clave && animo == _animo && gris == _gris) return;
        _personaje = personaje;
        _clave = clave;
        _animo = animo;
        _gris = gris;
        Parar();
        Sprite.Source = personaje.Imagen(clave);
        // Clawd en pixeles nitidos; los demas, suavizados.
        RenderOptions.SetBitmapScalingMode(Sprite, personaje is PersonajeClawd ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        RenderOptions.SetEdgeMode(Sprite, personaje is PersonajeClawd ? EdgeMode.Aliased : EdgeMode.Unspecified);
        // Sin datos o con error: el muñeco en gris (un efecto estatico, sin coste por fotograma).
        Sprite.Opacity = gris ? 0.55 : 1;
        Cara.Opacity = gris ? 0.5 : 1;
        Cara.Visibility = personaje.OjosPropios ? Visibility.Collapsed : Visibility.Visible;
        if (!personaje.OjosPropios) PonerOjos();
        else { Zeta.FontSize = Math.Max(11, Width / 8); Canvas.SetLeft(Zeta, Width * 0.72); Canvas.SetTop(Zeta, Width * 0.04); }
        if (_respirando) { _respirando = false; Respirar(true); }
    }

    public Animo Animo => _animo;

    void PonerOjos()
    {
        if (_personaje?.OjosDe(_clave) is not { } o) return;
        var lado = Width;
        var alto = o.Alto * lado;
        var (factor, giro, ancho) = _animo switch
        {
            Animo.Fresco => (1.0, 0.0, 0.56),
            Animo.Concentrado => (0.62, 0.0, 0.62),
            Animo.Cansado => (0.42, 7.0, 0.66),
            Animo.Agotado => (0.26, 14.0, 0.70),
            _ => (0.13, 0.0, 0.85),
        };
        var halo = Math.Max(3, lado / 16);
        foreach (var (ojo, x, y, g, signo) in new[] { (Ojo1, o.X1, o.Y1, Giro1, -1), (Ojo2, o.X2, o.Y2, Giro2, 1) })
        {
            var w = alto * ancho;
            var h = Math.Max(1.6, alto * factor);
            ojo.Width = w;
            ojo.Height = h;
            ojo.RadiusX = ojo.RadiusY = Math.Min(w, h) / 2;
            g.Angle = signo * giro; // los ojos cansados caen hacia fuera
            ((DropShadowEffect)ojo.Effect).BlurRadius = halo;
            Canvas.SetLeft(ojo, x * lado - w / 2);
            Canvas.SetTop(ojo, y * lado - h / 2 + (alto - h) * 0.25);
        }
        Zeta.FontSize = Math.Max(11, lado / 8);
        Canvas.SetLeft(Zeta, lado * 0.72);
        Canvas.SetTop(Zeta, lado * 0.04);
        Zeta.BeginAnimation(OpacityProperty, null);
        Zeta.Opacity = 0;
    }

    void AlTic()
    {
        // No todos a la vez: cada muñeco parpadea en su turno.
        _turno = (_turno + 1) % 3;
        if (_turno != 0 || !IsVisible || Quieto || _personaje is null) return;
        if (_animo == Animo.Dormido) { Cara.Visibility = Visibility.Visible; Dormir(); return; }
        if (_personaje.OjosPropios)
        {
            // Sin ojos en vector: las de Codex repasan su fila de reposo y Clawd cierra los ojos un momento.
            if (_reproduciendo) return;
            if (_personaje.Gesto("reposo", _clave) is { Count: > 0 } fila) { Reproducir(fila, 8, bucle: false); return; }
            if (_personaje.Parpadeo(_clave) is { } cerrado) Reproducir([cerrado, _personaje.Imagen(_clave)], 6, bucle: false);
            return;
        }
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(170), FillBehavior = FillBehavior.Stop };
        a.KeyFrames.Add(new EasingDoubleKeyFrame(0.08, KeyTime.FromPercent(0.45)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1)));
        Timeline.SetDesiredFrameRate(a, 30);
        Parpado1.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        Parpado2.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    /// <summary>Respira (1,5-2,5 px, mas lento cuanto mas cansado) mientras su servicio gasta.</summary>
    public void Respirar(bool activo)
    {
        if (Quieto || Array.IndexOf(Environment.GetCommandLineArgs(), "--sin-respirar") >= 0) activo = false;
        if (activo == _respirando) return;
        _respirando = activo;
        if (!activo) { PararRespiracion(); Parar(); return; }
        // Al cambiar de personaje respirando, el que tiene gesto de trabajo no sigue con la
        // respiracion del anterior (revision de Codex, 14-dic-2026, B1).
        PararRespiracion();
        // Clawd y las de Codex tienen su propio gesto de «trabajando» (pocos fotogramas por segundo:
        // cuesta menos que respirar a 15 fps).
        if (_personaje?.Gesto("trabajando", _clave) is { Count: > 0 } trabajo)
        {
            Reproducir(trabajo, _personaje is PersonajeClawd ? 3 : 8, bucle: true);
            return;
        }
        _respiraSegundos = _animo switch { Animo.Fresco => 1.7, Animo.Concentrado => 1.5, Animo.Cansado => 2.4, Animo.Agotado => 3.0, _ => 3.6 };
        _respiraAmplitud = Width / 55 * (_animo >= Animo.Agotado ? 0.6 : 1);
        _respiraInicio = DateTime.UtcNow;
        _ultimoPaso = double.NaN;
        _respiracion.Start();
    }

    // Antes, un reloj de animacion a 15 fps: redibujaba la ventana (transparente, se compone
    // entera) 15 veces por segundo, 8,6 % de un nucleo. Ahora un tic a 15 fps que solo cambia la
    // posicion cuando la gota avanza medio pixel de pantalla: unos 2 dibujos por segundo, igual de
    // suave a la vista (en Avalonia bajo de 16,2 % a 4,5 %).
    readonly DispatcherTimer _respiracion = new() { Interval = TimeSpan.FromMilliseconds(1000.0 / 15) };
    DateTime _respiraInicio;
    double _respiraSegundos, _respiraAmplitud, _ultimoPaso = double.NaN;

    void PasoRespirar()
    {
        // Ida y vuelta con aceleracion senoidal (lo que hacia SineEase EaseInOut con AutoReverse).
        var fase = (DateTime.UtcNow - _respiraInicio).TotalSeconds / _respiraSegundos % 2;
        var t = fase <= 1 ? fase : 2 - fase;
        var y = -_respiraAmplitud * (1 - Math.Cos(Math.PI * t)) / 2;
        var escala = VisualTreeHelper.GetDpi(this).DpiScaleY * Escala;
        y = Math.Round(y * escala * 2) / (escala * 2);
        if (y == _ultimoPaso) return;
        _ultimoPaso = y;
        Respira.Y = y;
    }

    void PararRespiracion()
    {
        _respiracion.Stop();
        Respira.Y = 0;
    }

    public void Detener() { PararRespiracion(); Parar(); }

    /// <summary>Al volver el servicio: un salto, si el personaje lo tiene (las de Codex).</summary>
    public void Celebrar()
    {
        if (Quieto || _personaje?.Gesto("salto", _clave) is not { Count: > 0 } salto) return;
        Reproducir(salto, 8, bucle: false);
    }

    // ---------- fotogramas (Clawd y Codex) ----------

    readonly DispatcherTimer _fotograma = new();
    IReadOnlyList<ImageSource> _fotos = [];
    int _foto;
    bool _bucle, _reproduciendo;

    void Reproducir(IReadOnlyList<ImageSource> fotos, int fps, bool bucle)
    {
        _fotos = fotos;
        _foto = 0;
        _bucle = bucle;
        _reproduciendo = true;
        _fotograma.Interval = TimeSpan.FromMilliseconds(1000.0 / fps);
        Sprite.Source = fotos[0];
        _fotograma.Start();
    }

    void SiguienteFotograma()
    {
        _foto++;
        if (_foto >= _fotos.Count)
        {
            if (_bucle) _foto = 0;
            else { Parar(); return; }
        }
        Sprite.Source = _fotos[_foto];
    }

    /// <summary>Para el gesto y deja la imagen fija del animo actual.</summary>
    void Parar()
    {
        _fotograma.Stop();
        if (_reproduciendo && _personaje is not null) Sprite.Source = _personaje.Imagen(_clave);
        _reproduciendo = false;
    }

    void Dormir()
    {
        var sb = new Storyboard { FillBehavior = FillBehavior.Stop };
        var op = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(4) };
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromPercent(0.25)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0.7)));
        op.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        var sube = new DoubleAnimation(Width / 30, -Width / 9, TimeSpan.FromSeconds(2.8));
        Timeline.SetDesiredFrameRate(sb, 20);
        Storyboard.SetTarget(op, Zeta); Storyboard.SetTargetProperty(op, new PropertyPath(OpacityProperty));
        Storyboard.SetTarget(sube, Zeta); Storyboard.SetTargetProperty(sube, new PropertyPath("RenderTransform.Y"));
        sb.Children.Add(op); sb.Children.Add(sube);
        sb.Begin();
    }
}
