using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Av;

/// <summary>
/// Ajustes: todo se aplica al momento (sin «Guardar»). Igual que la WPF (app/Pulso/Ventanas/Ajustes.cs),
/// con los controles propios del tema oscuro de App.axaml (segmentos, interruptores, botones). Lo
/// que el sistema no sabe hacer (atajo, pantalla completa, apartarse) no aparece.
/// </summary>
public sealed class Ajustes : Window
{
    readonly Config _config;
    readonly Catalogo _catalogo;
    readonly Historial _historial;
    readonly ISistema _sistema;
    readonly Action _aplicar;
    readonly StackPanel _cuerpo = new() { Margin = new Thickness(22, 6, 22, 22) };
    int _grupo;

    public Ajustes(Config config, Catalogo catalogo, Historial historial, ISistema sistema, Action aplicar)
    {
        _config = config;
        _catalogo = catalogo;
        _historial = historial;
        _sistema = sistema;
        _aplicar = aplicar;
        Title = "Pulso · Ajustes";
        Ventanas.Preparar(this, 560);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _cuerpo };
        Armar();
    }

    void Cambio() { _config.Guardar(); _aplicar(); }

    // ---------- piezas ----------

    static TextBlock Seccion(string t) => Ventanas.Texto(t.ToUpperInvariant(), "seccion");
    static TextBlock Nota(string t) { var n = Ventanas.Texto(t, "nota"); n.Margin = new Thickness(0, 2, 0, 0); return n; }
    static TextBlock Titulo(string t) => Ventanas.Texto(t, "titulo");

    WrapPanel Segmentos(IEnumerable<(string id, string titulo)> opciones, string actual, Action<string> elegir, string? nombre = null, string? grupo = null)
    {
        grupo ??= $"g{_grupo++}";
        var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        if (nombre is not null) Avalonia.Automation.AutomationProperties.SetName(w, nombre);
        foreach (var (id, titulo) in opciones)
        {
            var r = new RadioButton { Content = titulo, GroupName = grupo, IsChecked = id == actual };
            r.Classes.Add("segmento");
            r.IsCheckedChanged += (_, _) => { if (r.IsChecked == true) elegir(id); };
            w.Children.Add(r);
        }
        return w;
    }

    static Grid Fila(string titulo, string? nota, Control control)
    {
        var g = new Grid { Margin = new Thickness(0, 6, 0, 6), ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textos = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        textos.Children.Add(Titulo(titulo));
        if (nota is not null) textos.Children.Add(Nota(nota));
        g.Children.Add(textos);
        control.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(control, 1);
        g.Children.Add(control);
        return g;
    }

    static CheckBox Interruptor(bool valor, string nombre, Action<bool> cambiar)
    {
        var c = new CheckBox { IsChecked = valor };
        c.Classes.Add("interruptor");
        Avalonia.Automation.AutomationProperties.SetName(c, nombre);
        c.Click += (_, _) => cambiar(c.IsChecked == true);
        return c;
    }

    static Button Boton(string texto, Action clic)
    {
        var b = new Button { Content = texto };
        b.Classes.Add("oscuro");
        b.Click += (_, _) => clic();
        return b;
    }

    static Image Vista(string id)
    {
        var p = Personaje.Cargar(id);
        var img = new Image { Source = p.Imagen(p.Clave(20, Animo.Fresco)), Width = 44, Height = 44, Margin = new Thickness(0, 0, 10, 0) };
        RenderOptions.SetBitmapInterpolationMode(img, p.Pixelado ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);
        return img;
    }

    /// <summary>Personajes agrupados por marca. Clawd y los de Codex son de Anthropic y OpenAI (fuera de la licencia MIT).</summary>
    StackPanel Personajes(string actual, Action<string> elegir, string nombre, bool conIgual)
    {
        var pila = new StackPanel();
        var grupos = Personaje.Catalogo.GroupBy(f => f.Grupo).ToList();
        if (conIgual) grupos.Insert(0, new[] { new Personaje.Ficha("", "Igual que el de serie", "") }.GroupBy(f => f.Grupo).First());
        foreach (var g in grupos)
        {
            if (g.Key != "")
            {
                var t = Nota(g.Key == "Villar JA" ? "Villar JA" : $"{g.Key} (marca de {(g.Key == "Claude" ? "Anthropic" : "OpenAI")}, no oficial{(g.Key == "Codex" ? "; se descarga la primera vez" : "")})");
                t.Margin = new Thickness(0, 6, 0, 0);
                pila.Children.Add(t);
            }
            pila.Children.Add(Segmentos(g.Select(f => (f.Id, f.Titulo)), actual, elegir, nombre, grupo: $"p-{nombre}"));
        }
        return pila;
    }

    static StackPanel Cabecera(string personaje, string titulo, double arriba)
    {
        var cab = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, arriba, 0, 0) };
        cab.Children.Add(Vista(personaje));
        var t = Titulo(titulo);
        t.VerticalAlignment = VerticalAlignment.Center;
        cab.Children.Add(t);
        return cab;
    }

    // ---------- contenido ----------

    void Armar()
    {
        _cuerpo.Children.Clear();

        _cuerpo.Children.Add(Seccion("Vista"));
        _cuerpo.Children.Add(Segmentos([("duo", "Dúo"), ("lista", "Lista"), ("tira", "Tira"), ("compacta", "Compacta"), ("minima", "Solo el muñeco")],
            _config.Vista, v => { if (v == "minima" && _config.Vista != "minima") _config.VistaAnterior = _config.Vista; _config.Vista = v; Cambio(); }, "Vista"));
        _cuerpo.Children.Add(Nota("Doble clic en el widget alterna con «Solo el muñeco»."));

        _cuerpo.Children.Add(Seccion("Cómo medir"));
        _cuerpo.Children.Add(Segmentos([("queda", "Lo que queda"), ("usado", "Lo usado"), ("servicio", "Como cada servicio")],
            _config.Medida, v => { _config.Medida = v; Cambio(); }, "Cómo medir"));
        _cuerpo.Children.Add(Nota("«Como cada servicio»: Claude cuenta lo usado (como su /usage) y Codex lo que queda. El líquido de la Gota siempre es lo que queda."));

        _cuerpo.Children.Add(Seccion("Personajes"));
        _cuerpo.Children.Add(Cabecera(_config.Personaje, "De serie", 0));
        _cuerpo.Children.Add(Nota("El de todos los servicios que no tengan uno propio."));
        _cuerpo.Children.Add(Personajes(_config.Personaje, v => { _config.Personaje = v; Cambio(); Armar(); }, "Personaje de serie", conIgual: false));
        foreach (var p in _catalogo.Todos)
        {
            var propio = _config.Personajes.GetValueOrDefault(p.Id, "");
            _cuerpo.Children.Add(Cabecera(_config.PersonajeDe(p.Id), p.Nombre, 16));
            var id = p.Id;
            _cuerpo.Children.Add(Personajes(propio, v =>
            {
                if (v == "") _config.Personajes.Remove(id); else _config.Personajes[id] = v;
                Cambio();
                Armar();
            }, $"Personaje de {p.Nombre}", conIgual: true));
        }

        _cuerpo.Children.Add(Seccion("Proveedores"));
        var todos = _catalogo.Todos.ToList();
        for (var i = 0; i < todos.Count; i++)
        {
            var p = todos[i];
            var acciones = new StackPanel { Orientation = Orientation.Horizontal };
            var subir = Boton("↑", () => Mover(p.Id, -1));
            var bajar = Boton("↓", () => Mover(p.Id, +1));
            subir.IsEnabled = i > 0; bajar.IsEnabled = i < todos.Count - 1;
            subir.Margin = bajar.Margin = new Thickness(0, 0, 6, 0);
            Avalonia.Automation.AutomationProperties.SetName(subir, $"Subir {p.Nombre}");
            Avalonia.Automation.AutomationProperties.SetName(bajar, $"Bajar {p.Nombre}");
            acciones.Children.Add(subir);
            acciones.Children.Add(bajar);
            acciones.Children.Add(Interruptor(_config.Encendido(p.Id), p.Nombre, si => { _catalogo.Encender(p.Id, si); _aplicar(); }));
            _cuerpo.Children.Add(Fila(p.Nombre, Fuente(p), acciones));
        }
        var archivo = Boton("Añadir por archivo… (abre la carpeta)", () => _sistema.AbrirCarpeta(Rutas.ProveedoresPorArchivo));
        archivo.HorizontalAlignment = HorizontalAlignment.Left;
        archivo.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(archivo);
        _cuerpo.Children.Add(Nota("Cualquier servicio (Gemini u otro) aparece solo si un script deja su JSON en esa carpeta. Formato en docs/proveedores.md."));

        _cuerpo.Children.Add(Seccion("Avisos"));
        _cuerpo.Children.Add(Fila($"Notificaciones de {_sistema.Nombre}", "Al bajar del umbral, al agotarse y al volver. Una vez por cruce, nunca repetidas.",
            Interruptor(_config.Avisos, "Notificaciones", v => { _config.Avisos = v; Cambio(); })));
        var umbral = Titulo("Avisar cuando quede menos de");
        umbral.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(umbral);
        _cuerpo.Children.Add(Segmentos([("20", "20 %"), ("30", "30 %"), ("40", "40 %")], _config.Umbral.ToString(),
            v => { _config.Umbral = int.Parse(v); Cambio(); }, "Umbral de aviso"));
        _cuerpo.Children.Add(Nota("También es donde la barra pasa a rojo."));
        _cuerpo.Children.Add(Fila("Horario sin avisos", "Opcional: en esas horas no salen notificaciones ni se asoma. Apagado, avisa siempre.",
            Interruptor(_config.HorarioSinAvisos, "Horario sin avisos", v => { _config.HorarioSinAvisos = v; Cambio(); })));
        var desde = Titulo("Sin avisos desde");
        desde.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(desde);
        _cuerpo.Children.Add(Segmentos([("20", "20:00"), ("21", "21:00"), ("22", "22:00"), ("23", "23:00"), ("0", "00:00")], _config.SinAvisosDesde.ToString(),
            v => { _config.SinAvisosDesde = int.Parse(v); Cambio(); }, "Sin avisos desde"));
        var hasta = Titulo("Hasta");
        hasta.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(hasta);
        _cuerpo.Children.Add(Segmentos([("6", "6:00"), ("7", "7:00"), ("8", "8:00"), ("9", "9:00")], _config.SinAvisosHasta.ToString(),
            v => { _config.SinAvisosHasta = int.Parse(v); Cambio(); }, "Sin avisos hasta"));
        _cuerpo.Children.Add(Fila("Proyección de agotamiento", "Con el ritmo de la última hora: «a este ritmo, sin margen a las 15:40» si se agotaría antes de renovarse. Un aviso por ventana.",
            Interruptor(_config.Proyeccion, "Proyección de agotamiento", v => { _config.Proyeccion = v; Cambio(); })));

        _cuerpo.Children.Add(Seccion("Sonda de Claude"));
        _cuerpo.Children.Add(Fila("Leer Claude cuando uso la app", "Solo si estás usando Claude y el dato tiene más de N minutos. ~0,001 USD equivalentes por sonda; se apunta en el historial.",
            Interruptor(_config.SondaClaude, "Sonda de Claude", v => { _config.SondaClaude = v; Cambio(); })));
        var cada = Titulo("Como mucho una cada");
        cada.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(cada);
        _cuerpo.Children.Add(Segmentos([("5", "5 min"), ("10", "10 min"), ("15", "15 min"), ("30", "30 min")], _config.MinutosSonda.ToString(),
            v => { _config.MinutosSonda = int.Parse(v); Cambio(); }, "Frecuencia de la sonda"));

        _cuerpo.Children.Add(Seccion("Comodidad"));
        _cuerpo.Children.Add(Titulo("Tamaño"));
        _cuerpo.Children.Add(Segmentos([("80", "80 %"), ("100", "100 %"), ("125", "125 %"), ("150", "150 %")], _config.Tamano.ToString(),
            v => { _config.Tamano = int.Parse(v); Cambio(); }, "Tamaño"));
        if (_sistema.SabePantallaCompleta)
            _cuerpo.Children.Add(Fila("Ocultar en pantalla completa", "Mientras un vídeo, un juego o una presentación ocupan la pantalla; vuelve solo al salir.",
                Interruptor(_config.OcultarPantallaCompleta, "Ocultar en pantalla completa", v => { _config.OcultarPantallaCompleta = v; Cambio(); })));
        if (_sistema.SabeAtajo)
            _cuerpo.Children.Add(Fila("Atajo Ctrl+Alt+P", "Muestra u oculta el widget desde cualquier app. Si otra app ya lo usa, no se activa (queda en el registro).",
                Interruptor(_config.Atajo, "Atajo Ctrl+Alt+P", v => { _config.Atajo = v; Cambio(); })));

        if (Paquete.Avalonia is not null)
            _cuerpo.Children.Add(Fila("Buscar actualizaciones", "Una vez al día mira en GitHub si hay una versión nueva y te avisa; se instala solo si aceptas (clic derecho → Actualizar).",
                Interruptor(_config.BuscarActualizaciones, "Buscar actualizaciones", v => { _config.BuscarActualizaciones = v; Cambio(); })));

        _cuerpo.Children.Add(Seccion("Panel"));
        _cuerpo.Children.Add(Titulo("Transparencia"));
        _cuerpo.Children.Add(Segmentos([("opaco", "Opaco"), ("medio", "Medio"), ("vidrio", "Vidrio")], _config.Opacidad,
            v => { _config.Opacidad = v; Cambio(); }, "Transparencia"));
        _cuerpo.Children.Add(Titulo("Posición"));
        _cuerpo.Children.Add(Segmentos([("detras", "Detrás de las ventanas"), ("encima", "Encima de todo")], _config.Posicion,
            v => { _config.Posicion = v; Cambio(); }, "Posición"));
        var nota = Nota("Detrás no tapa nada: se asoma con Ctrl+Alt+P, el icono de la bandeja o un aviso, y vuelve atrás al usar otra ventana.");
        nota.Margin = new Thickness(0, 4, 0, 8);
        _cuerpo.Children.Add(nota);
        _cuerpo.Children.Add(Titulo("Lugar"));
        _cuerpo.Children.Add(Segmentos([("", "Donde lo deje"), ("abajo-derecha", "Abajo a la derecha"), ("abajo-izquierda", "Abajo a la izquierda"), ("arriba-derecha", "Arriba a la derecha"), ("arriba-izquierda", "Arriba a la izquierda")],
            _config.Esquina, v => { _config.Esquina = v; Cambio(); }, "Lugar"));
        var lugar = Nota("Anclado, vuelve a su esquina al cambiar de monitor, de resolución o de vista; si lo arrastras, se ancla a la esquina más cercana.");
        lugar.Margin = new Thickness(0, 4, 0, 8);
        _cuerpo.Children.Add(lugar);
        if (_sistema.SabeApartarse)
            _cuerpo.Children.Add(Fila("Apartarse al pasar el ratón", "Cuando está delante: casi transparente y los clics pasan a la ventana de abajo. Mantén Ctrl para usarlo.",
                Interruptor(_config.Apartarse, "Apartarse al pasar el ratón", v => { _config.Apartarse = v; Cambio(); })));
        _cuerpo.Children.Add(Fila(_sistema.TextoInicio, null,
            Interruptor(_sistema.IniciaConSistema, _sistema.TextoInicio, v =>
            {
                if (Captura.Activa) return;
                try { _sistema.IniciaConSistema = v; } catch (Exception e) { Registro.Escribir("inicio", e); }
            })));

        _cuerpo.Children.Add(Seccion("Historial"));
        var borrar = Boton("Borrar historial…", () => { });
        borrar.Click += (_, _) =>
        {
            // Dos pasos, sin dialogo del sistema: el boton pide confirmacion.
            if (borrar.Tag is not "confirmar") { borrar.Tag = "confirmar"; borrar.Content = "¿Seguro? Se borra todo · Borrar"; return; }
            _historial.BorrarTodo();
            borrar.Tag = null;
            borrar.Content = "Historial borrado";
            borrar.IsEnabled = false;
        };
        _cuerpo.Children.Add(Fila($"{_config.DiasHistorial} días en este equipo", "Uso por servicio, cada sonda con su coste y lo que gasta el propio widget.", borrar));
    }

    static string Fuente(IProveedor p) => p switch
    {
        Claude => "Línea de estado (terminal) y sonda (app de escritorio).",
        Codex => "codex app-server, en vivo.",
        PorComando c => c.Fuente,
        _ => "Por archivo.",
    };

    void Mover(string id, int paso)
    {
        var orden = _catalogo.Todos.Select(p => p.Id).ToList();
        var i = orden.IndexOf(id);
        var j = i + paso;
        if (i < 0 || j < 0 || j >= orden.Count) return;
        (orden[i], orden[j]) = (orden[j], orden[i]);
        _config.Orden = orden;
        Cambio();
        Armar();
    }
}

/// <summary>Lo comun de las ventanas de Ajustes e Historial.</summary>
static class Ventanas
{
    public static void Preparar(Window w, double ancho)
    {
        w.Width = ancho;
        w.SizeToContent = SizeToContent.Height;
        w.CanResize = false;
        w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        w.Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1C));
        w.Foreground = new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED));
        w.FontFamily = (FontFamily)Application.Current!.FindResource("Texto")!;
        w.UseLayoutRounding = true;
        w.Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Pulso.Avalonia/Assets/pulso.ico")));
        // Como mucho la altura util de la pantalla menos 60 (como la WPF); el resto, con desplazamiento.
        w.Opened += (_, _) =>
        {
            if (w.Screens.ScreenFromWindow(w) is { } s) w.MaxHeight = s.WorkingArea.Height / s.Scaling - 60;
        };
    }

    public static TextBlock Texto(string t, string clase)
    {
        var b = new TextBlock { Text = t };
        b.Classes.Add(clase);
        return b;
    }
}
