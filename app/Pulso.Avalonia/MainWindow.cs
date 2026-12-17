using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Av;

/// <summary>
/// El widget en Avalonia: las mismas cinco vistas que la WPF (app/Pulso/MainWindow.xaml.cs), el
/// menu, la proyeccion, los avisos, la medicion propia y las ventanas de Ajustes e Historial.
/// </summary>
public sealed partial class MainWindow : Window
{
    readonly Config _config = Config.Cargar();
    readonly Historial _historial = new();
    readonly Catalogo _catalogo;
    readonly ISistema _sistema = ISistema.Actual;
    readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    readonly DispatcherTimer _guardarPosicion = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DispatcherTimer _medirme = new() { Interval = TimeSpan.FromMinutes(15) };
    readonly DispatcherTimer _pantalla = new() { Interval = TimeSpan.FromSeconds(5) };
    readonly Dictionary<string, double> _quedaAntes = new();

    sealed record Tarjeta(IProveedor Proveedor, Muneco? Muneco, Medidor Medidor);
    readonly List<Tarjeta> _tarjetas = [];
    // Solo el muñeco: el punto de estado debajo de cada personaje.
    readonly List<Ellipse> _puntosMinimo = [];
    Tendencia? _tendencia;
    DateTime _tendenciaLeida = DateTime.MinValue;
    readonly TextBlock _estado = new() { FontSize = 12, Foreground = Tinta.Suave, HorizontalAlignment = HorizontalAlignment.Right };

    readonly Dictionary<string, (double Valor, string Fuente)> _anterior = new();
    readonly Dictionary<string, DateTime> _subida = new();
    static readonly TimeSpan Actividad = TimeSpan.FromMinutes(2);
    TimeSpan _cpuAntes;
    DateTime _cuandoAntes = DateTime.UtcNow;

    readonly Border _panel;
    readonly ContentControl _vista = new() { Focusable = false };
    readonly LayoutTransformControl _escala;
    bool _ocultoPorPantalla, _atajoRegistrado;

    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;
    internal TrayIcon? Bandeja { get; set; }

    public MainWindow()
    {
        if (Captura.Vista is { } v) _config.Vista = v;
        if (Captura.Medida is { } m) _config.Medida = m;
        if (Captura.Tamano is { } tam) _config.Tamano = tam;
        _catalogo = new Catalogo(_config, _historial);

        Title = "Villar JA Pulso";
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        CanResize = false;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = (FontFamily)Application.Current!.FindResource("Texto")!;

        // Panel carbon con la cuna roja de la marca (como la WPF).
        var cuna = new Rectangle
        {
            Opacity = 0.5,
            Fill = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.6, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0x00, 0x3A, 0x11, 0x19), 0.45),
                    new GradientStop(Color.FromArgb(0x40, 0x3A, 0x11, 0x19), 0.78),
                    new GradientStop(Color.FromArgb(0x66, 0xC4, 0x12, 0x30), 1),
                },
            },
        };
        _panel = new Border
        {
            CornerRadius = new CornerRadius(22),
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            BorderBrush = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF), 0), new GradientStop(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF), 0.5), new GradientStop(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), 1) },
            },
            Child = cuna,
        };
        // La sombra va en un borde aparte: con ClipToBounds en el panel, la recortaria.
        var sombra = new Border { CornerRadius = new CornerRadius(22), BoxShadow = BoxShadows.Parse("0 6 24 0 #73000000") };
        var raiz = new Grid { Margin = new Thickness(14), Children = { sombra, _panel, _vista } };
        _escala = new LayoutTransformControl { Child = raiz };
        Content = _escala;
        _sombra = sombra;

        Topmost = _config.Posicion == "encima" || Captura.Activa;
        AplicarOpacidad();
        AplicarTamano();
        Opened += (_, _) => { _sistema.Preparar(this); Colocar(); IniciarAtajo(); AlFondo(); };
        // Apartarse al pasar el raton (opcional; solo donde el sistema sabe dejar pasar los clics).
        PointerEntered += (_, _) => Apartarse();
        _apartado.Tick += (_, _) => { if (_sistema.DebeVolver(this)) Volver(); };
        // --probar-aviso: un aviso de muestra a los 3 s (para ver como sale, sin esperar un umbral).
        IniciarActualizaciones();
        if (Arg("--probar-aviso"))
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (_, _) => { t.Stop(); _sistema.Avisar("Claude: queda 28 %", "Va por debajo del 30 %. Aviso de prueba."); Asomar(activar: false); };
            t.Start();
        }
        // Detras (de serie): al usar otra ventana vuelve al fondo; un aviso lo asoma 10 s.
        Deactivated += (_, _) => { _asomado = false; AlFondo(); };
        _asomo.Tick += (_, _) => { _asomo.Stop(); if (!IsActive) { _asomado = false; AlFondo(); } };
        // Alt+F4 o el sistema cierran la ventana: con ShutdownMode.OnExplicitShutdown la app seguiria
        // viva sin ventana. Se cancela ese cierre y se sale por Cerrar (revision de Codex, B4).
        Closing += (_, e) => { if (_cerrando) return; e.Cancel = true; Avalonia.Threading.Dispatcher.UIThread.Post(Cerrar); };
        PositionChanged += (_, _) => { if (!Captura.Activa) { _guardarPosicion.Stop(); _guardarPosicion.Start(); } };
        _guardarPosicion.Tick += (_, _) =>
        {
            _guardarPosicion.Stop();
            // Anclado: al soltarlo tras arrastrar se queda en la esquina mas cercana.
            if (_config.Esquina != "" && EsquinaMasCercana() is { } e && e != _config.Esquina) _config.Esquina = e;
            if (_config.Esquina != "") Anclar();
            _config.X = Position.X; _config.Y = Position.Y; _config.Guardar();
        };
        SizeChanged += (_, _) => { if (_config.Esquina != "") Anclar(); };
        Screens.Changed += (_, _) => Dispatcher.UIThread.Post(Colocar);

        _catalogo.Cambio += _ => Dispatcher.UIThread.Post(Actualizar);
        Personaje.Listo += ArmarVista;
        _catalogo.Lista += () => Dispatcher.UIThread.Post(ArmarVista);

        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        _cpuAntes = Process.GetCurrentProcess().TotalProcessorTime;
        _medirme.Tick += (_, _) => Medirme();
        if (!Captura.Activa) _medirme.Start();
        _pantalla.Tick += (_, _) => RevisarPantallaCompleta();
        if (!Captura.Activa && _sistema.SabePantallaCompleta) _pantalla.Start();

        // Arrastrar mueve; doble clic alterna «solo el muñeco».
        PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) { AlternarMinima(); e.Handled = true; return; }
            BeginMoveDrag(e);
        };
        ContextMenu = CrearMenu();
        if (Arg("--activo")) foreach (var id in new[] { "claude", "codex" }) _subida[id] = DateTime.Now.AddYears(1);

        if (!Captura.Activa) _historial.Podar(_config.DiasHistorial);
        CargarReciente();
        _catalogo.Iniciar(arrancar: !Captura.Activa);
        ArmarVista();
    }

    readonly Border _sombra;

    /// <summary>Anclado a una esquina del area de trabajo de su monitor (docs/diseno/propuestas.md).</summary>
    void Anclar()
    {
        if (_config.Esquina == "" || (Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } p || Bounds.Width <= 0) return;
        var a = p.WorkingArea;
        var (x, y) = Anclaje.Posicion(_config.Esquina, a.X, a.Y, a.Width, a.Height, Bounds.Width * p.Scaling, Bounds.Height * p.Scaling);
        var nueva = new PixelPoint((int)x, (int)y);
        if (nueva != Position) Position = nueva;
    }

    string? EsquinaMasCercana()
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } p) return null;
        var a = p.WorkingArea;
        return Anclaje.MasCercana(a.X, a.Y, a.Width, a.Height, Position.X, Position.Y, Bounds.Width * p.Scaling, Bounds.Height * p.Scaling);
    }

    void Colocar()
    {
        if (_config.Esquina != "") { Anclar(); return; }
        var pantalla = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (_config.X is { } x && _config.Y is { } y && Screens.All.Any(s => s.Bounds.Contains(new PixelPoint((int)x + 50, (int)y + 50))))
            Position = new PixelPoint((int)x, (int)y);
        else if (pantalla is not null)
        {
            var area = pantalla.WorkingArea;
            var escala = pantalla.Scaling;
            Position = new PixelPoint(area.Right - (int)(Bounds.Width * escala) - 8, area.Bottom - (int)(Bounds.Height * escala) - 8);
        }
    }

    void AlternarMinima()
    {
        if (_config.Vista == "minima") _config.Vista = _config.VistaAnterior;
        else { _config.VistaAnterior = _config.Vista; _config.Vista = "minima"; }
        if (!Captura.Activa) _config.Guardar();
        ArmarVista();
    }

    static string Corto(IProveedor p) => p.Id == "claude" ? "Claude" : p.Nombre;
    Personaje PersonajeDe(string proveedor) => Personaje.Cargar(Captura.Personaje ?? _config.PersonajeDe(proveedor));
    static Lectura LecturaDe(IProveedor p) => Captura.Activa ? Ejemplos.Lectura(p, Captura.Forzado) : p.Actual;

    Ajustes? _ajustes;
    HistorialVentana? _ventanaHistorial;

    internal void AbrirAjustes()
    {
        if (_ajustes is { IsVisible: true }) { _ajustes.Activate(); return; }
        _ajustes = new Ajustes(_config, _catalogo, _historial, _sistema, () => Dispatcher.UIThread.Post(AplicarConfig));
        _ajustes.Show();
    }

    internal void AbrirHistorial()
    {
        if (_ventanaHistorial is { IsVisible: true }) { _ventanaHistorial.Activate(); return; }
        _ventanaHistorial = new HistorialVentana(_historial, _catalogo.Encendidos, _sistema, Captura.Activa ? Ejemplos.Historial : null);
        _ventanaHistorial.Show();
    }

    /// <summary>Aplica un cambio de Ajustes: vista, transparencia, posicion, tamaño, atajo, personajes…</summary>
    void AplicarConfig()
    {
        AplicarPosicion();
        AplicarOpacidad();
        AplicarTamano();
        if (_config.Atajo && !_atajoRegistrado) IniciarAtajo();
        else if (!_config.Atajo && _atajoRegistrado) { _sistema.QuitarAtajo(this); _atajoRegistrado = false; }
        ArmarVista();
        Dispatcher.UIThread.Post(Colocar); // por si cambio la esquina
    }

    void AplicarOpacidad()
    {
        byte a = _config.Opacidad switch { "medio" => 0xD9, "vidrio" => 0xB8, _ => 0xF2 };
        _panel.Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromArgb(a, 0x1C, 0x1C, 0x1C), 0), new GradientStop(Color.FromArgb(a, 0x12, 0x12, 0x12), 1) },
        };
    }

    void AplicarTamano()
    {
        var s = _config.Tamano / 100.0;
        _escala.LayoutTransform = s == 1 ? null : new ScaleTransform(s, s);
    }

    Control Cabecera(Thickness margen)
    {
        var g = new Grid { Margin = margen };
        g.Children.Add(new TextBlock { Text = "PULSO", FontFamily = (FontFamily)Application.Current!.FindResource("Display")!, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Tinta.Fuerte });
        (_estado.Parent as Panel)?.Children.Remove(_estado);
        g.Children.Add(_estado);
        return g;
    }

    void ArmarVista()
    {
        foreach (var t in _tarjetas) t.Muneco?.Detener();
        _tarjetas.Clear();
        _puntosMinimo.Clear();
        _tendencia = null;
        var provs = _catalogo.Encendidos;
        var vista = _config.Vista;
        _panel.IsVisible = _sombra.IsVisible = vista != "minima";
        _panel.CornerRadius = _sombra.CornerRadius = new CornerRadius(vista == "tira" ? 14 : 22);

        if (provs.Count == 0 && vista != "minima")
        {
            var vacio = new StackPanel { Width = 280 };
            vacio.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
            vacio.Children.Add(new TextBlock { Text = "Ningún proveedor encendido.", Margin = new Thickness(18, 12, 18, 16), FontSize = 12, Foreground = Tinta.Suave });
            _vista.Content = vacio;
            Actualizar();
            return;
        }

        _vista.Content = vista switch
        {
            "lista" => VistaLista(provs),
            "tira" => VistaTira(provs),
            "compacta" => VistaCompacta(provs),
            "minima" => VistaMinima(provs),
            _ => VistaDuo(provs),
        };
        Actualizar();
    }

    Control VistaDuo(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel();
        raiz.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
        var cols = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 4, 10, 16) };
        foreach (var p in provs)
        {
            var mu = new Muneco(96);
            var me = new Medidor { Disposicion = Disposicion.Columna, Width = 128, Margin = new Thickness(0, 2, 0, 0) };
            cols.Children.Add(new StackPanel { Width = 156, Children = { mu, me } });
            _tarjetas.Add(new Tarjeta(p, mu, me));
        }
        raiz.Children.Add(cols);
        return raiz;
    }

    Control VistaLista(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Width = 360 };
        raiz.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
        var filas = new StackPanel { Margin = new Thickness(14, 6, 18, 16) };
        foreach (var p in provs)
        {
            var g = new Grid { Margin = new Thickness(0, filas.Children.Count == 0 ? 0 : 10, 0, 0), ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            var mu = new Muneco(72) { VerticalAlignment = VerticalAlignment.Center };
            var me = new Medidor { Disposicion = Disposicion.Fila, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(me, 1);
            g.Children.Add(mu);
            g.Children.Add(me);
            filas.Children.Add(g);
            _tarjetas.Add(new Tarjeta(p, mu, me));
        }
        raiz.Children.Add(filas);
        return raiz;
    }

    Control VistaTira(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 6, 12, 6) };
        raiz.Children.Add(new LayoutTransformControl
        {
            LayoutTransform = new RotateTransform(-90),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Child = new TextBlock { Text = "PULSO", FontFamily = (FontFamily)Application.Current!.FindResource("Display")!, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Tinta.Fuerte },
        });
        foreach (var p in provs)
        {
            raiz.Children.Add(Divisor());
            var mu = new Muneco(72) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) };
            var me = new Medidor { Disposicion = Disposicion.Chip, Width = 200, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            raiz.Children.Add(mu);
            raiz.Children.Add(me);
            _tarjetas.Add(new Tarjeta(p, mu, me));
        }
        raiz.Children.Add(Divisor());
        _tendencia = new Tendencia { Width = 96, Height = 44, Margin = new Thickness(10, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
        _tendenciaLeida = DateTime.MinValue;
        raiz.Children.Add(_tendencia);
        return raiz;
    }

    static Rectangle Divisor() => new() { Width = 1, Fill = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)), Margin = new Thickness(0, 8, 0, 8) };

    Control VistaCompacta(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Width = 250, Margin = new Thickness(16, 12, 16, 14) };
        foreach (var p in provs)
        {
            var me = new Medidor { Disposicion = Disposicion.Compacta, Margin = new Thickness(0, raiz.Children.Count == 0 ? 0 : 8, 0, 0) };
            raiz.Children.Add(me);
            _tarjetas.Add(new Tarjeta(p, null, me));
        }
        return raiz;
    }

    // Solo los muñecos, uno por servicio, cada uno con su punto de estado debajo (como la WPF).
    Control VistaMinima(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var p in provs)
        {
            var col = new StackPanel { Width = 112 };
            var mu = new Muneco(104);
            var punto = new Ellipse { Width = 9, Height = 9, Margin = new Thickness(0, 2, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            col.Children.Add(mu);
            col.Children.Add(punto);
            raiz.Children.Add(col);
            _tarjetas.Add(new Tarjeta(p, mu, new Medidor()));
            _puntosMinimo.Add(punto);
        }
        return raiz;
    }

    // ---------- datos ----------

    void Actualizar()
    {
        var ahora = DateTimeOffset.Now;
        Lectura? peor = null;
        double quedaPeor = 101;
        foreach (var t in _tarjetas)
        {
            var p = t.Proveedor;
            var l = LecturaDe(p);
            var medida = Medidas.Elegir(_config.Medida, p.MedidaNativa);
            var agotara = l.Uso is { } ua ? Agotara(p.Id, ua) : null;
            t.Medidor.Mostrar(l, p.VentanaCorta, medida, _config.Vista is "duo" or "tira" or "compacta" ? Corto(p) : null, _config.Umbral, agotara);
            if (agotara is { } ag) AvisarProyeccion(p.Id, p.Nombre, ag, l.Uso?.Corta?.Reinicia);
            var queda = l.Uso is { } u ? Queda.De(u, ahora).Minimo : 100;
            if (l.Uso is not null) Avisar(p, queda, l);
            if (l.Uso is { } uu)
            {
                var v = uu.Peor;
                if (_anterior.TryGetValue(p.Id, out var antes) && antes.Fuente == uu.Fuente && v > antes.Valor + 0.01) _subida[p.Id] = DateTime.Now;
                _anterior[p.Id] = (v, uu.Fuente);
                if (queda < quedaPeor) { quedaPeor = queda; peor = l; }
            }
            if (t.Muneco is { } mu)
            {
                mu.Poner(PersonajeDe(p.Id), queda, gris: l.Uso is null || l.Estado == EstadoLectura.Error);
                mu.Respirar(Activo(p.Id));
            }
        }

        // Solo el muñeco: el punto de cada servicio (gris sin datos, rojo bajo el umbral).
        for (var i = 0; i < _puntosMinimo.Count && i < _tarjetas.Count; i++)
        {
            var t = _tarjetas[i];
            var l = LecturaDe(t.Proveedor);
            var q = l.Uso is { } u ? Queda.De(u, ahora).Minimo : (double?)null;
            _puntosMinimo[i].Fill = q is null ? Tinta.Quieto : q <= _config.Umbral ? Tinta.RojoPunto : Tinta.Fuerte;
            ToolTip.SetTip(_puntosMinimo[i], $"{t.Proveedor.Nombre}: {(q is null ? "sin datos" : $"queda {Math.Round(q.Value)} %")}");
        }

        var quien = peor is null ? "" : Corto(_tarjetas.First(t => t.Proveedor.Id == peor.Proveedor).Proveedor);
        _estado.Text = _refrescando ? "actualizando…" : DateTime.Now - _refrescado < AlDia ? "al día" : peor is null ? "" : Animos.De(100 - quedaPeor) switch
        {
            Animo.Fresco => "con energía",
            Animo.Concentrado => "a buen ritmo",
            Animo.Cansado => $"{quien} se cansa",
            Animo.Agotado => $"{quien} casi sin energía",
            _ => $"{quien} descansando",
        };

        if (_tendencia is not null && DateTime.Now - _tendenciaLeida > TimeSpan.FromMinutes(5))
        {
            _tendenciaLeida = DateTime.Now;
            _tendencia.Poner(_tarjetas.Select(t => t.Proveedor.Id), Captura.Activa ? Ejemplos.Historial() : _historial.Desde(DateTimeOffset.Now.AddHours(-24)));
        }

        var texto = string.Join(" · ", _tarjetas.Select(t => LecturaDe(t.Proveedor)).Select(l => l.Uso is { } u ? $"{l.Nombre}: queda {Math.Round(Queda.De(u, ahora).Corta ?? 0)}%" : $"{l.Nombre}: –"));
        if (Bandeja is not null) Bandeja.ToolTipText = texto.Length > 120 ? texto[..120] : texto;
        ToolTip.SetTip(this, $"{texto}\nDoble clic: {(_config.Vista == "minima" ? "volver al panel" : "solo el muñeco")} · Clic derecho: menú");
    }

    void Avisar(IProveedor p, double queda, Lectura l)
    {
        var antes = _quedaAntes.TryGetValue(p.Id, out var a) ? a : (double?)null;
        _quedaAntes[p.Id] = queda;
        // Horario sin avisos (opcional): el cruce queda anotado y no se repite despues.
        if (!_config.Avisos || Captura.Activa || _config.EnSilencio(DateTime.Now)) return;
        var vuelve = l.Uso is { } u && Queda.De(u, DateTimeOffset.Now).Vuelve is { } v && v > DateTimeOffset.Now ? $" Vuelve en {Textos.Falta(v - DateTimeOffset.Now)}." : "";
        var aviso = Avisos.Que(antes, queda, _config.Umbral);
        var (titulo, texto) = aviso switch
        {
            Aviso.BajoUmbral => ($"{p.Nombre}: queda {Math.Round(queda)} %", $"Va por debajo del {_config.Umbral} %.{vuelve}"),
            Aviso.Agotado => ($"{p.Nombre} se agotó", $"Sin margen hasta que se renueve.{vuelve}"),
            Aviso.Volvio => ($"{p.Nombre} ya volvió", $"Queda {Math.Round(queda)} %."),
            _ => (null, null),
        };
        if (titulo is not null && texto is not null) { _sistema.Avisar(titulo, texto); Asomar(activar: false); }
        if (aviso == Aviso.Volvio) foreach (var t in _tarjetas) if (t.Proveedor.Id == p.Id) t.Muneco?.Celebrar();
    }

    bool Activo(string id) => _refrescando || _subida.TryGetValue(id, out var t) && DateTime.Now - t < Actividad;

    // «Actualizar ahora»: mientras los proveedores leen, los muñecos respiran (la misma animación por
    // pasos de cuando un servicio gasta, nada nuevo en reposo) y el estado dice «actualizando…»; al
    // terminar, «al día» unos segundos. Dos clics seguidos no lanzan dos lecturas.
    bool _refrescando;
    DateTime _refrescado;
    static readonly TimeSpan AlDia = TimeSpan.FromSeconds(4);

    async Task RefrescarAhora()
    {
        if (_refrescando) return;
        _refrescando = true;
        Actualizar();
        try { await _catalogo.ActualizarTodos(); }
        finally { _refrescando = false; _refrescado = DateTime.Now; }
        Actualizar();
        await Task.Delay(AlDia);
        Actualizar();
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

    // ---------- proyeccion ----------

    readonly Dictionary<string, List<(DateTimeOffset t, double usado)>> _reciente = new();
    readonly Dictionary<string, DateTimeOffset> _proyeccionAvisada = new();

    void CargarReciente()
    {
        if (Captura.Activa) return;
        foreach (var p in _historial.Desde(DateTimeOffset.Now.AddMinutes(-70)).Where(p => p.Clase == "uso" && p.Proveedor is not null && p.Corta is not null))
            Anotar(p.Proveedor!, p.Cuando, p.Corta!.Value);
    }

    void Anotar(string id, DateTimeOffset t, double usado)
    {
        if (!_reciente.TryGetValue(id, out var l)) _reciente[id] = l = [];
        if (l.Count > 0 && l[^1].t >= t) return;
        l.Add((t, usado));
        var limite = DateTimeOffset.Now.AddMinutes(-70);
        l.RemoveAll(x => x.t < limite);
    }

    DateTimeOffset? Agotara(string id, Uso uso)
    {
        if (!_config.Proyeccion) return null;
        if (Captura.Activa) return id == "claude" && Captura.Forzado is null ? DateTimeOffset.Now.AddMinutes(95) : null;
        if (uso.Corta is not { } c) return null;
        Anotar(id, uso.Leido, c.Usado);
        return _reciente.TryGetValue(id, out var l) ? Proyeccion.Agotamiento(l, c.Reinicia, DateTimeOffset.Now) : null;
    }

    void AvisarProyeccion(string id, string nombre, DateTimeOffset cuando, DateTimeOffset? reinicia)
    {
        if (!_config.Avisos || Captura.Activa || _config.EnSilencio(DateTime.Now) || reinicia is not { } r) return;
        if (_proyeccionAvisada.TryGetValue(id, out var ya) && ya == r) return;
        _proyeccionAvisada[id] = r;
        _sistema.Avisar($"{nombre}: a este ritmo, sin margen a las {cuando.ToLocalTime():HH:mm}", $"Se renueva a las {r.ToLocalTime():HH:mm}. Baja el ritmo o pasa al otro servicio.");
        Asomar(activar: false);
    }

    // ---------- pantalla completa y atajo ----------

    void RevisarPantallaCompleta()
    {
        var llena = _config.OcultarPantallaCompleta && _sistema.PantallaCompleta();
        if (llena && IsVisible && !_ocultoPorPantalla) { _ocultoPorPantalla = true; Hide(); }
        else if (!llena && _ocultoPorPantalla) { _ocultoPorPantalla = false; Show(); AlFondo(); }
    }

    void IniciarAtajo()
    {
        if (Captura.Activa || !_config.Atajo) return;
        _atajoRegistrado = _sistema.RegistrarAtajo(this, MostrarUOcultar);
        if (!_atajoRegistrado) Registro.Escribir("atajo", $"Ctrl+Alt+P no disponible en {_sistema.Nombre}");
    }

    /// <summary>Ctrl+Alt+P: si esta oculto o detras, se asoma; si ya esta delante, se oculta.</summary>
    internal void MostrarUOcultar()
    {
        _ocultoPorPantalla = false;
        if (IsVisible && (IsActive || !Detras)) Hide();
        else Asomar(activar: true);
    }

    // ---------- posicion respecto a las demas ventanas (docs/diseno/posicion.md) ----------

    readonly DispatcherTimer _asomo = new() { Interval = TimeSpan.FromSeconds(10) };
    bool _asomado;
    bool Detras => _config.Posicion == "detras" && !Captura.Activa;

    void AplicarPosicion()
    {
        _asomo.Stop();
        _asomado = false;
        Volver();
        Topmost = !Detras;
        AlFondo();
    }

    void AlFondo() { if (Detras && !_asomado && !IsActive) _sistema.AlFondo(this); }

    // Solo corre mientras esta apartado: mira si el raton salio o se pulso Ctrl.
    readonly DispatcherTimer _apartado = new() { Interval = TimeSpan.FromMilliseconds(150) };
    bool _estaApartado;

    /// <summary>Delante y con el raton encima: casi transparente y los clics atraviesan (Ctrl: no).</summary>
    void Apartarse()
    {
        var delante = !Detras || _asomado || IsActive;
        if (!_config.Apartarse || !_sistema.SabeApartarse || _estaApartado || !delante || Captura.Activa) return;
        // Con Ctrl pulsado (se quiere usar) DebeVolver ya dice que no se aparte.
        if (ContextMenu?.IsOpen == true || _sistema.DebeVolver(this)) return;
        _sistema.Apartar(this, true);
        _estaApartado = true;
        _apartado.Start();
    }

    void Volver()
    {
        _apartado.Stop();
        if (!_estaApartado) return;
        _estaApartado = false;
        _sistema.Apartar(this, false);
    }

    /// <summary>Delante: con «activar» (atajo, bandeja) toma el foco; sin el (aviso), 10 s y vuelve.</summary>
    internal void Asomar(bool activar)
    {
        if (Captura.Activa) return;
        _ocultoPorPantalla = false;
        if (!IsVisible) Show();
        if (Detras)
        {
            _asomado = true;
            _sistema.Asomar(this);
            // Si no se usa (o Windows no le dio el foco), a los 10 s vuelve atras.
            _asomo.Stop(); _asomo.Start();
        }
        if (activar) Activate();
    }

    // ---------- menu ----------

    MenuItem Opcion(string titulo, Func<bool> marcada, Action elegir, bool radio = true)
    {
        var item = new MenuItem { Header = titulo, ToggleType = radio ? MenuItemToggleType.Radio : MenuItemToggleType.CheckBox };
        item.Click += (_, _) => elegir();
        item.Tag = marcada;
        return item;
    }

    void Guardar() { if (!Captura.Activa) _config.Guardar(); }

    ContextMenu CrearMenu()
    {
        var menu = new ContextMenu();
        // Arriba del todo y solo si hay version nueva (MainWindow.Actualizar.cs).
        menu.Items.Add(_actualizar);
        menu.Items.Add(_trasActualizar);
        var vista = new MenuItem { Header = "Vista" };
        foreach (var (id, t) in new[] { ("duo", "Dúo: una gota por servicio"), ("lista", "Lista: filas"), ("tira", "Tira: horizontal"), ("compacta", "Compacta: solo barras"), ("minima", "Solo el muñeco") })
            vista.Items.Add(Opcion(t, () => _config.Vista == id, () =>
            {
                if (id == "minima" && _config.Vista != "minima") _config.VistaAnterior = _config.Vista;
                _config.Vista = id;
                Guardar();
                ArmarVista();
            }));
        menu.Items.Add(vista);

        var medida = new MenuItem { Header = "Cómo medir" };
        foreach (var (id, t) in new[] { ("queda", "Lo que queda (100 → 0)"), ("usado", "Lo usado (0 → 100)"), ("servicio", "Como cada servicio (Claude usado, Codex queda)") })
            medida.Items.Add(Opcion(t, () => _config.Medida == id, () => { _config.Medida = id; Guardar(); Actualizar(); }));
        menu.Items.Add(medida);

        var personajes = new MenuItem { Header = "Personaje (de serie)" };
        string? grupo = null;
        foreach (var f in Personaje.Catalogo)
        {
            if (grupo is not null && f.Grupo != grupo) personajes.Items.Add(new Separator());
            grupo = f.Grupo;
            personajes.Items.Add(Opcion(f.Grupo == "Villar JA" ? f.Titulo : $"{f.Titulo} ({f.Grupo})", () => _config.Personaje == f.Id,
                () => { _config.Personaje = f.Id; Guardar(); Actualizar(); }));
        }
        menu.Items.Add(personajes);

        var proveedores = new MenuItem { Header = "Proveedores" };
        menu.Items.Add(proveedores);
        menu.Items.Add(Opcion($"Sonda de Claude (si lo usas, cada {_config.MinutosSonda} min)", () => _config.SondaClaude,
            () => { _config.SondaClaude = !_config.SondaClaude; Guardar(); }, radio: false));

        menu.Items.Add(new Separator());
        var ajustes = new MenuItem { Header = "Ajustes…" };
        ajustes.Click += (_, _) => AbrirAjustes();
        menu.Items.Add(ajustes);
        var verHistorial = new MenuItem { Header = "Historial de consumo…" };
        verHistorial.Click += (_, _) => AbrirHistorial();
        var acerca = new MenuItem { Header = "Acerca de Pulso…" };
        acerca.Click += (_, _) => AbrirAcerca();
        menu.Items.Add(verHistorial);
        menu.Items.Add(acerca);

        menu.Items.Add(new Separator());
        var posicion = new MenuItem { Header = "Posición" };
        posicion.Items.Add(Opcion("Detrás de las ventanas", () => _config.Posicion == "detras", () => { _config.Posicion = "detras"; Guardar(); AplicarPosicion(); }));
        posicion.Items.Add(Opcion("Encima de todo", () => _config.Posicion == "encima", () => { _config.Posicion = "encima"; Guardar(); AplicarPosicion(); }));
        if (_sistema.SabeApartarse)
        {
            posicion.Items.Add(new Separator());
            posicion.Items.Add(Opcion("Apartarse al pasar el ratón (Ctrl para usarlo)", () => _config.Apartarse,
                () => { _config.Apartarse = !_config.Apartarse; Guardar(); }, radio: false));
        }
        menu.Items.Add(posicion);
        menu.Items.Add(Opcion(_sistema.TextoInicio, () => _sistema.IniciaConSistema,
            () => { if (Captura.Activa) return; try { _sistema.IniciaConSistema = !_sistema.IniciaConSistema; } catch (Exception e) { Registro.Escribir("inicio", e); } }, radio: false));

        menu.Items.Add(new Separator());
        var leer = new MenuItem { Header = "Actualizar ahora" };
        leer.Click += async (_, _) => await RefrescarAhora();
        menu.Items.Add(leer);
        var carpeta = new MenuItem { Header = "Abrir la carpeta de datos" };
        carpeta.Click += (_, _) => _sistema.AbrirCarpeta(Rutas.Datos);
        menu.Items.Add(carpeta);

        menu.Items.Add(new Separator());
        var ocultar = new MenuItem { Header = "Ocultar (queda en la bandeja)" };
        ocultar.Click += (_, _) => Hide();
        menu.Items.Add(ocultar);
        var salir = new MenuItem { Header = "Salir" };
        salir.Click += (_, _) => Cerrar();
        menu.Items.Add(salir);

        menu.Opening += (_, _) =>
        {
            leer.IsEnabled = !_refrescando;
            leer.Header = _refrescando ? "Actualizando…" : "Actualizar ahora";
            RehacerProveedores(proveedores);
            Remarcar(menu.Items);
        };
        RehacerProveedores(proveedores);
        Remarcar(menu.Items);
        return menu;
    }

    void RehacerProveedores(MenuItem padre)
    {
        padre.Items.Clear();
        foreach (var p in _catalogo.Todos)
            padre.Items.Add(Opcion(p.Nombre, () => _config.Encendido(p.Id), () => _catalogo.Encender(p.Id, !_config.Encendido(p.Id)), radio: false));
        padre.Items.Add(new Separator());
        var carpeta = new MenuItem { Header = "Añadir por archivo… (abre la carpeta)" };
        carpeta.Click += (_, _) => _sistema.AbrirCarpeta(Rutas.ProveedoresPorArchivo);
        padre.Items.Add(carpeta);
    }

    static void Remarcar(ItemCollection items)
    {
        foreach (var o in items)
        {
            if (o is not MenuItem m) continue;
            if (m.Tag is Func<bool> marcada) m.IsChecked = marcada();
            Remarcar(m.Items);
        }
    }

    bool _cerrando;

    /// <summary>Salida de la app: guarda, suelta el atajo, la bandeja y los proveedores. Se puede
    /// llamar varias veces (menu, bandeja, Alt+F4).</summary>
    internal void Cerrar()
    {
        if (_cerrando) return;
        _cerrando = true;
        if (!Captura.Activa) { _config.X = Position.X; _config.Y = Position.Y; _config.Guardar(); }
        if (_atajoRegistrado) _sistema.QuitarAtajo(this);
        if (Bandeja is not null) Bandeja.IsVisible = false;
        _sistema.Soltar();
        _catalogo.Dispose();
        (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown(Environment.ExitCode);
    }

    internal void Detener()
    {
        foreach (var t in _tarjetas) t.Muneco?.Detener();
    }

    internal void ProbarCambio(string vista, string claude, string codex)
    {
        _config.Vista = vista;
        _config.Personajes["claude"] = claude;
        _config.Personajes["codex"] = codex;
        ArmarVista();
    }
}
