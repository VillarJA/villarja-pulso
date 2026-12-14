using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>
/// Un personaje con su cara: sprite (sin ojos) + ojos en vector, parpadeo, respiracion y «z».
/// Igual que la WPF (app/Pulso/Muneco.xaml.cs), con una diferencia: aqui no hay relojes de
/// animacion; cada movimiento es un DispatcherTimer propio a 15-30 fps que se para solo. En reposo
/// solo corre el reloj compartido del parpadeo (un tic cada 4-9 s).
/// </summary>
public sealed class Muneco : Grid
{
    static readonly DispatcherTimer Reloj = new() { Interval = TimeSpan.FromSeconds(4) };
    static readonly Random Azar = new();
    static event Action? Tic;
    static Muneco()
    {
        Reloj.Tick += (_, _) => { Reloj.Interval = TimeSpan.FromMilliseconds(Azar.Next(4000, 9000)); Tic?.Invoke(); };
    }

    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    public static bool Quieto => Arg("--sin-parpadeo");

    readonly Image _sprite = new() { Stretch = Stretch.Uniform };
    readonly Canvas _cara = new() { IsHitTestVisible = false };
    readonly Border _ojo1 = Ojo(), _ojo2 = Ojo();
    readonly ScaleTransform _parpado1 = new(), _parpado2 = new();
    readonly RotateTransform _giro1 = new(), _giro2 = new();
    readonly TextBlock _zeta = new() { Text = "z", FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED)), Opacity = 0, RenderTransform = new TranslateTransform() };
    readonly TranslateTransform _respira = new();


    Personaje? _personaje;
    string _clave = "";
    Animo _animo;
    bool _respirando, _gris;
    int _turno;

    static Border Ojo() => new()
    {
        Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xF2)),
        RenderTransformOrigin = RelativePoint.Center,
    };

    public Muneco(double lado)
    {
        Width = Height = lado;
        HorizontalAlignment = HorizontalAlignment.Center;
        RenderTransform = _respira;
        _ojo1.RenderTransform = new TransformGroup { Children = { _parpado1, _giro1 } };
        _ojo2.RenderTransform = new TransformGroup { Children = { _parpado2, _giro2 } };
        _zeta.FontFamily = (FontFamily)Application.Current!.FindResource("Display")!;
        _cara.Children.Add(_ojo1);
        _cara.Children.Add(_ojo2);
        _cara.Children.Add(_zeta);
        Children.Add(_sprite);
        Children.Add(_cara);
        _turno = Azar.Next(3);
        _fotograma.Tick += (_, _) => SiguienteFotograma();
        _respiracion.Tick += (_, _) => PasoRespirar();
        _parpadeo.Tick += (_, _) => PasoParpadeo();
        _sueno.Tick += (_, _) => PasoDormir();
        AttachedToVisualTree += (_, _) => { Tic += AlTic; if (!Quieto && !Reloj.IsEnabled) Reloj.Start(); };
        DetachedFromVisualTree += (_, _) => { Tic -= AlTic; Detener(); };
    }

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
        _sprite.Source = personaje.Imagen(clave);
        RenderOptions.SetBitmapInterpolationMode(_sprite, personaje.Pixelado ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);
        _sprite.Opacity = gris ? 0.55 : 1;
        _cara.Opacity = gris ? 0.5 : 1;
        _ojo1.IsVisible = _ojo2.IsVisible = !personaje.OjosPropios;
        PonerOjos();
        if (_respirando) { _respirando = false; Respirar(true); }
    }

    public Animo Animo => _animo;

    void PonerOjos()
    {
        var lado = Width;
        _zeta.FontSize = Math.Max(11, lado / 8);
        Canvas.SetLeft(_zeta, lado * 0.72);
        Canvas.SetTop(_zeta, lado * 0.04);
        _zeta.Opacity = 0;
        _sueno.Stop();
        if (_personaje is null || _personaje.OjosPropios || _personaje.OjosDe(_clave) is not { } o) return;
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
        foreach (var (ojo, x, y, g, signo) in new[] { (_ojo1, o.X1, o.Y1, _giro1, -1), (_ojo2, o.X2, o.Y2, _giro2, 1) })
        {
            var w = alto * ancho;
            var h = Math.Max(1.6, alto * factor);
            ojo.Width = w;
            ojo.Height = h;
            ojo.CornerRadius = new CornerRadius(Math.Min(w, h) / 2);
            // El halo de la WPF (DropShadowEffect, desenfoque 8 al 85 %) como sombra sin desplazar.
            ojo.BoxShadow = new BoxShadows(new BoxShadow { Blur = halo, Color = Color.FromArgb(0xD9, 0xFF, 0xE6, 0xE0) });
            g.Angle = signo * giro;
            Canvas.SetLeft(ojo, x * lado - w / 2);
            Canvas.SetTop(ojo, y * lado - h / 2 + (alto - h) * 0.25);
        }
    }

    void AlTic()
    {
        _turno = (_turno + 1) % 3;
        if (_turno != 0 || !IsEffectivelyVisible || Quieto || _personaje is null) return;
        if (_animo == Animo.Dormido) { Dormir(); return; }
        if (_personaje.OjosPropios)
        {
            if (_reproduciendo) return;
            if (_personaje.Gesto("reposo", _clave) is { Count: > 0 } fila) { Reproducir(fila, 8, bucle: false); return; }
            if (_personaje.Parpadeo(_clave) is { } cerrado) Reproducir([cerrado, _personaje.Imagen(_clave)], 6, bucle: false);
            return;
        }
        _parpadeoInicio = DateTime.UtcNow;
        _parpadeo.Start();
    }

    // ---------- parpadeo: 170 ms a 30 fps ----------

    readonly DispatcherTimer _parpadeo = new() { Interval = TimeSpan.FromMilliseconds(33) };
    DateTime _parpadeoInicio;

    void PasoParpadeo()
    {
        var t = (DateTime.UtcNow - _parpadeoInicio).TotalMilliseconds / 170;
        double y;
        if (t >= 1) { y = 1; _parpadeo.Stop(); }
        else y = t < 0.45 ? 1 - (1 - 0.08) * (t / 0.45) : 0.08 + (1 - 0.08) * ((t - 0.45) / 0.55);
        _parpado1.ScaleY = _parpado2.ScaleY = y;
    }

    // ---------- respirar: tic a 15 fps, dibujo por medio pixel, solo mientras su servicio gasta ----------

    readonly DispatcherTimer _respiracion = new() { Interval = TimeSpan.FromMilliseconds(1000.0 / 15) };
    DateTime _respiraInicio;
    double _respiraSegundos, _respiraAmplitud;

    public void Respirar(bool activo)
    {
        if (Quieto || Arg("--sin-respirar")) activo = false;
        if (activo == _respirando) return;
        _respirando = activo;
        if (!activo) { PararRespiracion(); Parar(); return; }
        // Al cambiar de personaje respirando, el que tiene gesto de trabajo no debe seguir con la
        // respiracion del anterior (revision de Codex, B1).
        PararRespiracion();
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

    double _ultimoPaso = double.NaN;
    void PararRespiracion()
    {
        _respiracion.Stop();
        _respira.Y = 0;
    }

    void PasoRespirar()
    {
        // Ida y vuelta con aceleracion senoidal (como SineEase EaseInOut con AutoReverse).
        var fase = (DateTime.UtcNow - _respiraInicio).TotalSeconds / _respiraSegundos % 2;
        var t = fase <= 1 ? fase : 2 - fase;
        var y = -_respiraAmplitud * (1 - Math.Cos(Math.PI * t)) / 2;
        // Solo se redibuja cuando la gota avanza medio pixel de pantalla: con 1-2 px de amplitud son
        // unos 2 dibujos por segundo en vez de 15, y a la vista es igual de suave. Medido el 14-dic:
        // 4,5 % de un nucleo respirando (16,2 % redibujando a 15 fps; 26,2 % con una animacion del
        // compositor, que dibuja a la frecuencia de la pantalla).
        var escala = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        y = Math.Round(y * escala * 2) / (escala * 2);
        if (y == _ultimoPaso) return;
        _ultimoPaso = y;
        _respira.Y = y;
    }

    public void Detener()
    {
        PararRespiracion();
        _parpadeo.Stop();
        _sueno.Stop();
        _respirando = false;
        Parar();
    }

    public void Celebrar()
    {
        if (Quieto || _personaje?.Gesto("salto", _clave) is not { Count: > 0 } salto) return;
        Reproducir(salto, 8, bucle: false);
    }

    // ---------- fotogramas (Clawd y Codex) ----------

    readonly DispatcherTimer _fotograma = new();
    IReadOnlyList<IImage> _fotos = [];
    int _foto;
    bool _bucle, _reproduciendo;

    void Reproducir(IReadOnlyList<IImage> fotos, int fps, bool bucle)
    {
        _fotos = fotos;
        _foto = 0;
        _bucle = bucle;
        _reproduciendo = true;
        _fotograma.Interval = TimeSpan.FromMilliseconds(1000.0 / fps);
        _sprite.Source = fotos[0];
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
        _sprite.Source = _fotos[_foto];
    }

    void Parar()
    {
        _fotograma.Stop();
        if (_reproduciendo && _personaje is not null) _sprite.Source = _personaje.Imagen(_clave);
        _reproduciendo = false;
    }

    // ---------- dormido: una «z» que sube y se apaga (4 s a 20 fps) ----------

    readonly DispatcherTimer _sueno = new() { Interval = TimeSpan.FromMilliseconds(50) };
    DateTime _suenoInicio;

    void Dormir()
    {
        _suenoInicio = DateTime.UtcNow;
        _sueno.Start();
    }

    void PasoDormir()
    {
        var s = (DateTime.UtcNow - _suenoInicio).TotalSeconds;
        if (s >= 4) { _sueno.Stop(); _zeta.Opacity = 0; return; }
        var p = s / 4;
        _zeta.Opacity = p < 0.25 ? 0.9 * p / 0.25 : p < 0.7 ? 0.9 * (1 - (p - 0.25) / 0.45) : 0;
        var sube = Math.Min(1, s / 2.8);
        ((TranslateTransform)_zeta.RenderTransform!).Y = Width / 30 + (-Width / 9 - Width / 30) * sube;
    }
}
