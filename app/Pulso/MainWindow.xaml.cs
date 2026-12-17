using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;
using Pulso.Ventanas;
using Forms = System.Windows.Forms;

namespace Pulso;

public partial class MainWindow : Window
{
    readonly Config _config = Config.Cargar();
    readonly Historial _historial = new();
    readonly Catalogo _catalogo;
    readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    readonly DispatcherTimer _guardarPosicion = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DispatcherTimer _medirme = new() { Interval = TimeSpan.FromMinutes(15) };
    readonly Forms.NotifyIcon _bandeja;
    Ajustes? _ajustes;
    HistorialVentana? _ventanaHistorial;
    // Lo que quedaba en la lectura anterior, por proveedor (para avisar solo en los cruces).
    readonly Dictionary<string, double> _quedaAntes = new();

    // Lo que esta pintado ahora: una tarjeta por proveedor (muñeco opcional + medidor).
    sealed record Tarjeta(IProveedor Proveedor, Muneco? Muneco, Medidor Medidor);
    readonly List<Tarjeta> _tarjetas = [];
    // Solo el muñeco: el punto de estado debajo de cada personaje.
    readonly List<Ellipse> _puntosMinimo = [];
    Tendencia? _tendencia;
    DateTime _tendenciaLeida = DateTime.MinValue;
    readonly TextBlock _estado = new() { FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8)), HorizontalAlignment = HorizontalAlignment.Right };

    // Actividad por proveedor: el uso subio hace poco. Solo entonces respira su muñeco.
    readonly Dictionary<string, (double Valor, string Fuente)> _anterior = new();
    readonly Dictionary<string, DateTime> _subida = new();
    static readonly TimeSpan Actividad = TimeSpan.FromMinutes(2);
    TimeSpan _cpuAntes;
    DateTime _cuandoAntes = DateTime.UtcNow;

    static bool Arg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;

    public MainWindow()
    {
        InitializeComponent();
        if (Captura.Vista is { } v) _config.Vista = v;
        if (Captura.Medida is { } m) _config.Medida = m;
        if (Captura.Tamano is { } tam) _config.Tamano = tam;
        _catalogo = new Catalogo(_config, _historial);

        Topmost = _config.Posicion == "encima" || Captura.Activa;
        AplicarOpacidad();
        AplicarTamano();
        Loaded += (_, _) => { IniciarAnclaje(); Colocar(); };
        // Despues de Colocar: al fondo (modo «detras») o encima.
        Loaded += (_, _) => IniciarPosicion();
        SourceInitialized += (_, _) => IniciarAtajo();
        IniciarPantallaCompleta();
        LocationChanged += (_, _) => { if (!Captura.Activa && !_esBarra) { _guardarPosicion.Stop(); _guardarPosicion.Start(); } };
        _guardarPosicion.Tick += (_, _) => { _guardarPosicion.Stop(); _config.X = Left; _config.Y = Top; _config.Guardar(); };
        if (!Arg("--capas")) SourceInitialized += (_, _) => Vidrio.Aplicar(this);

        _catalogo.Cambio += _ => Dispatcher.BeginInvoke(Actualizar);
        // Una mascota de Codex termino de descargarse: volver a pintar con ella.
        Personaje.Listo += ArmarVista;
        _catalogo.Lista += () => Dispatcher.BeginInvoke(ArmarVista);

        _reloj.Tick += (_, _) => Actualizar();
        _reloj.Start();
        _cpuAntes = Process.GetCurrentProcess().TotalProcessorTime;
        _medirme.Tick += (_, _) => Medirme();
        _medirme.Start();

        // Alt+F4 o el sistema cierran la ventana: con ShutdownMode=OnExplicitShutdown la app seguiria
        // viva sin ventana (solo el icono de la bandeja). Se sale por Cerrar (como Avalonia, Codex B4).
        Closing += (_, e) => { if (_cerrando || Captura.Activa) return; e.Cancel = true; Dispatcher.BeginInvoke(Cerrar); };
        // Arrastrar mueve; doble clic alterna entre «solo el muñeco» y la vista de antes.
        MouseLeftButtonDown += (_, e) =>
        {
            if (Acoplado) return; // la franja no se arrastra ni cambia de vista
            if (e.ClickCount == 2) { AlternarMinima(); e.Handled = true; return; }
            try { DragMove(); } catch (InvalidOperationException) { }
            // Anclado: al soltarlo se queda en la esquina mas cercana.
            if (_config.Esquina != "") { _config.Esquina = EsquinaMasCercana(); _config.Guardar(); Anclar(); }
        };
        ContextMenu = CrearMenu();

        _bandeja = new Forms.NotifyIcon { Icon = CargarIcono(), Text = "Villar JA Pulso", Visible = true };
        _bandeja.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) Asomar(activar: true);
            else if (e.Button == Forms.MouseButtons.Right) { Activate(); ContextMenu!.IsOpen = true; }
        };
        IniciarActualizaciones();
        // «Pulso.exe --cerrar» desde esta misma carpeta (desinstalador e instalador): se cierra solo.
        if (!Captura.Activa) _oyenteCierre = Cierre.Escuchar(() => Dispatcher.BeginInvoke(Cerrar));
        // --probar-aviso: un aviso de muestra a los 3 s (para ver como sale, sin esperar un umbral).
        if (Arg("--probar-aviso"))
        {
            var prueba = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            prueba.Tick += (_, _) =>
            {
                prueba.Stop();
                _bandeja.ShowBalloonTip(6000, "Claude: queda 28 %", "Va por debajo del 30 %. Aviso de prueba.", Forms.ToolTipIcon.None);
                Asomar(activar: false);
            };
            prueba.Start();
        }
        // --activo: simula uso subiendo (para medir el consumo mientras respiran).
        if (Arg("--activo")) foreach (var id in new[] { "claude", "codex" }) _subida[id] = DateTime.Now.AddYears(1);

        if (!Captura.Activa) _historial.Podar(_config.DiasHistorial);
        CargarReciente();
        _catalogo.Iniciar(arrancar: !Captura.Activa);
        ArmarVista();
        Captura.SiSePide(this);
    }

    static System.Drawing.Icon CargarIcono()
    {
        var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/pulso.ico"))?.Stream;
        return s is null ? System.Drawing.SystemIcons.Application : new System.Drawing.Icon(s);
    }

    void Colocar()
    {
        if (_config.Esquina != "" && !Acoplado) { Anclar(); return; }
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

    void AlternarMinima()
    {
        if (_config.Vista == "minima") _config.Vista = _config.VistaAnterior;
        else { _config.VistaAnterior = _config.Vista; _config.Vista = "minima"; }
        _config.Guardar();
        ArmarVista();
    }

    // ---------- vistas ----------

    static string Corto(IProveedor p) => p.Id == "claude" ? "Claude" : p.Nombre;
    Personaje PersonajeDe(string proveedor) => Personaje.Cargar(Captura.Personaje ?? _config.PersonajeDe(proveedor));

    /// <summary>Aplica un cambio de Ajustes: vista, transparencia, siempre visible, personajes…</summary>
    internal void AplicarConfig()
    {
        AplicarPosicion();
        AplicarOpacidad();
        AplicarTamano();
        AplicarAtajo();
        ArmarVista();
        Dispatcher.BeginInvoke(Colocar); // por si cambio la esquina
    }

    void AplicarOpacidad()
    {
        // Opaco 95 %, medio 85 %, vidrio 72 %: el texto mantiene el contraste sobre el carbon.
        byte a = _config.Opacidad switch { "medio" => 0xD9, "vidrio" => 0xB8, _ => 0xF2 };
        Panel.Background = new LinearGradientBrush(Color.FromArgb(a, 0x1C, 0x1C, 0x1C), Color.FromArgb(a, 0x12, 0x12, 0x12), 90);
    }

    internal void AbrirAjustes()
    {
        if (_ajustes is { IsLoaded: true }) { _ajustes.Activate(); return; }
        _ajustes = new Ajustes(_config, _catalogo, _historial, () => Dispatcher.BeginInvoke(AplicarConfig));
        _ajustes.Show();
    }

    internal void AbrirHistorial()
    {
        if (_ventanaHistorial is { IsLoaded: true }) { _ventanaHistorial.Activate(); return; }
        _ventanaHistorial = new HistorialVentana(_historial, _catalogo.Encendidos, Captura.Activa ? Captura.HistorialEjemplo : null);
        _ventanaHistorial.Show();
    }
    static Muneco NuevoMuneco(double lado) => new() { Width = lado, Height = lado, HorizontalAlignment = HorizontalAlignment.Center };

    FrameworkElement Cabecera(Thickness margen)
    {
        var g = new Grid { Margin = margen };
        g.Children.Add(new TextBlock { Text = "PULSO", FontFamily = (FontFamily)FindResource("Display"), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextoFuerte") });
        if (_estado.Parent is Panel viejo) viejo.Children.Remove(_estado);
        g.Children.Add(_estado);
        return g;
    }

    void ArmarVista()
    {
        foreach (var t in _tarjetas) t.Muneco?.Detener();
        _tarjetas.Clear();
        _puntosMinimo.Clear();
        _tendencia = null;
        _avisoFranja = null;
        var provs = _catalogo.Encendidos;
        var vista = _config.Vista;
        Panel.Visibility = vista == "minima" ? Visibility.Collapsed : Visibility.Visible;
        Panel.CornerRadius = new CornerRadius(EsFranja ? 0 : vista == "tira" ? 14 : 22);

        if (provs.Count == 0 && vista != "minima")
        {
            var vacio = new StackPanel { Width = 280 };
            vacio.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
            vacio.Children.Add(new TextBlock { Text = "Ningún proveedor encendido.", Margin = new Thickness(18, 12, 18, 8), FontSize = 12, Foreground = (Brush)FindResource("TextoSuave") });
            var boton = new Button { Content = "Elegir proveedores", Margin = new Thickness(18, 0, 18, 16), HorizontalAlignment = HorizontalAlignment.Left, Style = (Style)FindResource("BotonOscuro") };
            boton.Click += (_, _) => { ContextMenu!.PlacementTarget = boton; ContextMenu.IsOpen = true; };
            vacio.Children.Add(boton);
            Vista.Content = vacio;
            Actualizar();
            return;
        }

        Vista.Content = EsFranja ? VistaFranja(provs) : vista switch
        {
            "lista" => VistaLista(provs),
            "tira" => VistaTira(provs),
            "compacta" => VistaCompacta(provs),
            "minima" => VistaMinima(provs),
            _ => VistaDuo(provs),
        };
        Actualizar();
    }

    // A · Duo: una gota grande por servicio, en columnas.
    FrameworkElement VistaDuo(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel();
        raiz.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
        var cols = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 4, 10, 16) };
        foreach (var p in provs)
        {
            var col = new StackPanel { Width = 156 };
            var mu = NuevoMuneco(96);
            var me = new Medidor { Disposicion = Disposicion.Columna, Width = 128, Margin = new Thickness(0, 2, 0, 0) };
            col.Children.Add(mu);
            col.Children.Add(me);
            cols.Children.Add(col);
            _tarjetas.Add(new Tarjeta(p, mu, me));
        }
        raiz.Children.Add(cols);
        return raiz;
    }

    // B · Lista: una fila por servicio, gota a la izquierda.
    FrameworkElement VistaLista(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Width = 360 };
        raiz.Children.Add(Cabecera(new Thickness(18, 14, 18, 0)));
        var filas = new StackPanel { Margin = new Thickness(14, 6, 18, 16) };
        foreach (var p in provs)
        {
            var g = new Grid { Margin = new Thickness(0, filas.Children.Count == 0 ? 0 : 10, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var mu = NuevoMuneco(72);
            mu.VerticalAlignment = VerticalAlignment.Center;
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

    // C · Tira: horizontal y baja, con la grafica de 24 h.
    FrameworkElement VistaTira(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 6, 12, 6) };
        raiz.Children.Add(new TextBlock
        {
            Text = "PULSO", FontFamily = (FontFamily)FindResource("Display"), FontSize = 12, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("TextoFuerte"), VerticalAlignment = VerticalAlignment.Center,
            LayoutTransform = new RotateTransform(-90), Margin = new Thickness(0, 0, 8, 0),
        });
        foreach (var p in provs)
        {
            raiz.Children.Add(Divisor());
            var mu = NuevoMuneco(72);
            mu.VerticalAlignment = VerticalAlignment.Center;
            mu.Margin = new Thickness(6, 0, 4, 0);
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

    // Compacta: una linea por servicio, sin muñeco.
    FrameworkElement VistaCompacta(IReadOnlyList<IProveedor> provs)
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

    // Minima: solo los muñecos, uno por servicio (una gota por servicio, nunca se reparte), cada uno
    // con su punto de estado debajo. Antes salia solo el mas apretado y los puntos parecian ojos.
    FrameworkElement VistaMinima(IReadOnlyList<IProveedor> provs)
    {
        var raiz = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var p in provs)
        {
            var col = new StackPanel { Width = 112 };
            var mu = NuevoMuneco(104);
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
        string? avisoFranja = null;
        Lectura? peor = null;
        double quedaPeor = 101;
        foreach (var t in _tarjetas)
        {
            var p = t.Proveedor;
            var l = Lecturas.Para(p, Captura.Activa);
            var medida = Medidas.Elegir(_config.Medida, p.MedidaNativa);
            var agotara = l.Uso is { } ua ? Agotara(p.Id, ua) : null;
            t.Medidor.Mostrar(l, p.VentanaCorta, medida, EsFranja || _config.Vista is "duo" or "tira" or "compacta" ? Corto(p) : null, _config.Umbral, agotara);
            if (agotara is { } ag)
            {
                AvisarProyeccion(p.Id, p.Nombre, ag, l.Uso?.Corta?.Reinicia);
                avisoFranja ??= $"{Corto(p)}: a este ritmo, sin margen a las {ag.ToLocalTime():HH:mm}";
            }
            var queda = l.Uso is { } u ? Queda.De(u, ahora).Minimo : 100;
            if (l.Uso is not null) Avisar(p, queda, l);
            if (l.Uso is { } uu)
            {
                // Solo es actividad si sube dentro de la misma fuente: al arrancar, pasar del dato viejo
                // de la terminal a la sonda no es «estar gastando» (lo ponia a respirar 2 min en falso).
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
        if (_avisoFranja is not null) _avisoFranja.Text = avisoFranja ?? "";

        // Solo el muñeco: el punto de cada servicio (gris sin datos, rojo bajo el umbral).
        for (var i = 0; i < _puntosMinimo.Count && i < _tarjetas.Count; i++)
        {
            var t = _tarjetas[i];
            var l = Lecturas.Para(t.Proveedor, Captura.Activa);
            var q = l.Uso is { } u ? Queda.De(u, ahora).Minimo : (double?)null;
            _puntosMinimo[i].Fill = new SolidColorBrush(q is null ? Color.FromRgb(0x6F, 0x6F, 0x6F) : q <= _config.Umbral ? Color.FromRgb(0xD8, 0x20, 0x3C) : Color.FromRgb(0xED, 0xED, 0xED));
            _puntosMinimo[i].ToolTip = $"{t.Proveedor.Nombre}: {(q is null ? "sin datos" : $"queda {Math.Round(q.Value)} %")}";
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
            _tendencia.Poner(_tarjetas.Select(t => t.Proveedor.Id), Captura.Activa ? Captura.HistorialEjemplo() : _historial.Desde(DateTimeOffset.Now.AddHours(-24)));
        }

        var textos = _tarjetas.Select(t => Lecturas.Para(t.Proveedor, Captura.Activa)).Select(l => l.Uso is { } u ? $"{l.Nombre}: queda {Math.Round(Queda.De(u, ahora).Corta ?? 0)}%" : $"{l.Nombre}: –");
        var texto = string.Join(" · ", textos);
        _bandeja.Text = texto.Length > 120 ? texto[..120] : texto;
        ToolTip = $"{texto}\nDoble clic: {(_config.Vista == "minima" ? "volver al panel" : "solo el muñeco")} · Clic derecho: ajustes";
    }

    /// <summary>Notificacion de Windows en los cruces (umbral, agotado, volvio). Nunca repetida.</summary>
    void Avisar(IProveedor p, double queda, Lectura l)
    {
        var antes = _quedaAntes.TryGetValue(p.Id, out var a) ? a : (double?)null;
        _quedaAntes[p.Id] = queda;
        // Horario sin avisos (opcional): el cruce queda anotado y no se repite despues.
        if (!_config.Avisos || Captura.Activa || _config.EnSilencio(DateTime.Now)) return;
        var vuelve = l.Uso is { } u && Queda.De(u, DateTimeOffset.Now).Vuelve is { } v && v > DateTimeOffset.Now ? $" Vuelve en {Medidor.Falta(v - DateTimeOffset.Now)}." : "";
        var (titulo, texto) = Avisos.Que(antes, queda, _config.Umbral) switch
        {
            Aviso.BajoUmbral => ($"{p.Nombre}: queda {Math.Round(queda)} %", $"Va por debajo del {_config.Umbral} %.{vuelve}"),
            Aviso.Agotado => ($"{p.Nombre} se agotó", $"Sin margen hasta que se renueve.{vuelve}"),
            Aviso.Volvio => ($"{p.Nombre} ya volvió", $"Queda {Math.Round(queda)} %."),
            _ => (null, null),
        };
        if (titulo is not null && texto is not null)
        {
            _bandeja.ShowBalloonTip(6000, titulo, texto, Forms.ToolTipIcon.None);
            Asomar(activar: false); // si esta detras, se asoma para que se vea (sin robar el foco)
        }
        // Al volver, el muñeco de ese servicio salta (si su personaje sabe).
        if (Avisos.Que(antes, queda, _config.Umbral) == Aviso.Volvio)
            foreach (var t in _tarjetas) if (t.Proveedor.Id == p.Id) t.Muneco?.Celebrar();
    }

    bool Activo(string id) => _refrescando || _subida.TryGetValue(id, out var t) && DateTime.Now - t < Actividad;

    // «Actualizar ahora»: mientras los proveedores leen, los muñecos respiran (la misma animación por
    // pasos de cuando un servicio gasta, nada nuevo en reposo) y el estado dice «actualizando…»; al
    // terminar, «al día» unos segundos. Dos clics seguidos no lanzan dos lecturas.
    bool _refrescando;
    DateTime _refrescado;
    static readonly TimeSpan AlDia = TimeSpan.FromSeconds(4);

    async System.Threading.Tasks.Task RefrescarAhora()
    {
        if (_refrescando) return;
        _refrescando = true;
        Actualizar();
        try { await _catalogo.ActualizarTodos(); }
        finally { _refrescando = false; _refrescado = DateTime.Now; }
        Actualizar();
        await System.Threading.Tasks.Task.Delay(AlDia);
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

    // ---------- menu ----------

    // Opciones excluyentes (vista, medida, personaje): la marca se recalcula al abrir el menu.
    MenuItem Opcion(string titulo, string grupo, string id, Action<string> elegir)
    {
        var item = new MenuItem { Header = titulo, IsCheckable = true, Tag = $"{grupo}:{id}" };
        item.Click += (_, _) => elegir(id);
        return item;
    }

    string Actual(string grupo) => grupo switch
    {
        "vista" => _config.Vista,
        "medida" => _config.Medida,
        "personaje" => _config.Personaje,
        "posicion" => _config.PosicionVisible(),
        _ => "",
    };

    ContextMenu CrearMenu()
    {
        var menu = new ContextMenu();
        // Arriba del todo y solo si hay version nueva (MainWindow.Actualizar.cs).
        menu.Items.Add(_actualizar);
        menu.Items.Add(_trasActualizar);

        var vista = new MenuItem { Header = "Vista" };
        foreach (var (id, t) in new[] { ("duo", "Dúo: una gota por servicio"), ("lista", "Lista: filas"), ("tira", "Tira: horizontal"), ("compacta", "Compacta: solo barras"), ("minima", "Solo el muñeco") })
            vista.Items.Add(Opcion(t, "vista", id, v =>
            {
                if (v == "minima" && _config.Vista != "minima") _config.VistaAnterior = _config.Vista;
                _config.Vista = v;
                _config.Guardar();
                ArmarVista();
            }));
        menu.Items.Add(vista);

        var medida = new MenuItem { Header = "Cómo medir" };
        foreach (var (id, t) in new[] { ("queda", "Lo que queda (100 → 0)"), ("usado", "Lo usado (0 → 100)"), ("servicio", "Como cada servicio (Claude usado, Codex queda)") })
            medida.Items.Add(Opcion(t, "medida", id, v => { _config.Medida = v; _config.Guardar(); Actualizar(); }));
        menu.Items.Add(medida);

        var personajes = new MenuItem { Header = "Personaje (de serie)" };
        string? grupo = null;
        foreach (var f in Personaje.Catalogo)
        {
            if (grupo is not null && f.Grupo != grupo) personajes.Items.Add(new Separator());
            grupo = f.Grupo;
            personajes.Items.Add(Opcion(f.Grupo == "Villar JA" ? f.Titulo : $"{f.Titulo} ({f.Grupo})", "personaje", f.Id, CambiarPersonaje));
        }
        menu.Items.Add(personajes);

        var proveedores = new MenuItem { Header = "Proveedores" };
        menu.Items.Add(proveedores);

        var sonda = new MenuItem { Header = $"Sonda de Claude (si lo usas, cada {_config.MinutosSonda} min)", IsCheckable = true, Tag = "si:sonda" };
        sonda.Click += (_, _) => { _config.SondaClaude = sonda.IsChecked; _config.Guardar(); };
        menu.Items.Add(sonda);

        menu.Items.Add(new Separator());
        var ajustes = new MenuItem { Header = "Ajustes…" };
        ajustes.Click += (_, _) => AbrirAjustes();
        menu.Items.Add(ajustes);
        var verHistorial = new MenuItem { Header = "Historial de consumo…" };
        verHistorial.Click += (_, _) => AbrirHistorial();
        menu.Items.Add(verHistorial);
        var acerca = new MenuItem { Header = "Acerca de Pulso…" };
        acerca.Click += (_, _) => AbrirAcerca();
        menu.Items.Add(acerca);

        menu.Items.Add(new Separator());
        var posicion = new MenuItem { Header = "Posición" };
        foreach (var (id, texto) in new[] { ("detras", "Detrás de las ventanas"), ("encima", "Encima de todo"), ("abajo", "Acoplado abajo (franja)"), ("arriba", "Acoplado arriba (franja)") })
        {
            var item = new MenuItem { Header = texto, IsCheckable = true, Tag = "posicion:" + id };
            item.Click += (_, _) => { _config.ElegirPosicion(id); _config.Guardar(); AplicarConfig(); };
            posicion.Items.Add(item);
        }
        posicion.Items.Add(new Separator());
        var apartarse = new MenuItem { Header = "Apartarse al pasar el ratón (Ctrl para usarlo)", IsCheckable = true, Tag = "si:apartarse" };
        apartarse.Click += (_, _) => { _config.Apartarse = apartarse.IsChecked; _config.Guardar(); };
        posicion.Items.Add(apartarse);
        menu.Items.Add(posicion);
        var inicio = new MenuItem { Header = "Iniciar con Windows", IsCheckable = true, Tag = "si:inicio" };
        // En una captura no se toca el arranque de Windows (revision de Codex, A2).
        inicio.Click += (_, _) => { if (!Captura.Activa) Inicio.ConWindows = inicio.IsChecked; };
        menu.Items.Add(inicio);

        menu.Items.Add(new Separator());
        var leer = new MenuItem { Header = "Actualizar ahora" };
        leer.Click += async (_, _) => await RefrescarAhora();
        menu.Items.Add(leer);

        menu.Items.Add(new Separator());
        var ocultar = new MenuItem { Header = "Ocultar (queda en la bandeja)" };
        ocultar.Click += (_, _) => Hide();
        menu.Items.Add(ocultar);
        var salir = new MenuItem { Header = "Salir" };
        salir.Click += (_, _) => Cerrar();
        menu.Items.Add(salir);

        menu.Opened += (_, _) =>
        {
            leer.IsEnabled = !_refrescando;
            leer.Header = _refrescando ? "Actualizando…" : "Actualizar ahora";
            RehacerProveedores(proveedores);
            Remarcar(menu);
        };
        RehacerProveedores(proveedores);
        return menu;
    }

    void RehacerProveedores(MenuItem padre)
    {
        padre.Items.Clear();
        foreach (var p in _catalogo.Todos)
        {
            var item = new MenuItem { Header = p.Nombre, IsCheckable = true, IsChecked = _config.Encendido(p.Id), StaysOpenOnClick = true };
            item.Click += (_, _) => _catalogo.Encender(p.Id, item.IsChecked);
            padre.Items.Add(item);
        }
        padre.Items.Add(new Separator());
        var carpeta = new MenuItem { Header = "Añadir por archivo… (abre la carpeta)" };
        carpeta.Click += (_, _) => AbrirCarpeta(Rutas.ProveedoresPorArchivo);
        padre.Items.Add(carpeta);
    }

    void Remarcar(ItemsControl padre)
    {
        foreach (var o in padre.Items)
        {
            if (o is not MenuItem m) continue;
            if (m.Tag is string tag)
            {
                var (grupo, id) = (tag[..tag.IndexOf(':')], tag[(tag.IndexOf(':') + 1)..]);
                m.IsChecked = grupo switch
                {
                    "si" => id switch { "sonda" => _config.SondaClaude, "apartarse" => _config.Apartarse, "inicio" => Inicio.ConWindows, _ => false },
                    _ => Actual(grupo) == id,
                };
            }
            Remarcar(m);
        }
    }

    static void AbrirCarpeta(string ruta)
    {
        Directory.CreateDirectory(ruta);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{ruta}\"") { UseShellExecute = true });
    }

    void CambiarPersonaje(string id)
    {
        _config.Personaje = id;
        _config.Guardar();
        Actualizar();
    }

    bool _cerrando;

    /// <summary>Salida de la app (menu, bandeja o Alt+F4). Se puede llamar varias veces.</summary>
    IDisposable? _oyenteCierre;

    internal void Cerrar()
    {
        if (_cerrando) return;
        _cerrando = true;
        if (!_esBarra) { _config.X = Left; _config.Y = Top; }
        _config.Guardar();
        Soltar(); // devuelve a Windows la franja reservada
        _bandeja.Visible = false;
        _bandeja.Dispose();
        _ajustes?.Close();
        _ventanaHistorial?.Close();
        _catalogo.Dispose();
        Application.Current.Shutdown();
    }

    internal FrameworkElement RaizVisual => Raiz;
    internal void QuitarBandeja() => _bandeja.Visible = false;
    internal void Detener()
    {
        foreach (var t in _tarjetas) t.Muneco?.Detener();
    }
    internal ContextMenu Menu => ContextMenu!;

    /// <summary>Prueba de estres (solo en modo captura): cambia vista y personajes sin guardar.</summary>
    internal void ProbarCambio(string vista, string claude, string codex)
    {
        _config.Vista = vista;
        _config.Personajes["claude"] = claude;
        _config.Personajes["codex"] = codex;
        ArmarVista();
    }
}
