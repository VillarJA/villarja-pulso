using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Ventanas;

/// <summary>
/// Ajustes: todo se aplica al momento (sin «Guardar»). Controles propios del tema oscuro
/// (segmentos e interruptores de Estilos.xaml) en vez de los desplegables de Windows.
/// </summary>
public sealed class Ajustes : Window
{
    readonly Config _config;
    readonly Catalogo _catalogo;
    readonly Historial _historial;
    readonly Action _aplicar;
    readonly StackPanel _cuerpo = new() { Margin = new Thickness(22, 6, 22, 22) };
    int _grupo;

    public Ajustes(Config config, Catalogo catalogo, Historial historial, Action aplicar)
    {
        _config = config;
        _catalogo = catalogo;
        _historial = historial;
        _aplicar = aplicar;
        Title = "Pulso · Ajustes";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height - 60;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)FindResource("Superficie");
        Foreground = (Brush)FindResource("TextoFuerte");
        FontFamily = (FontFamily)FindResource("Texto");
        UseLayoutRounding = true;
        SourceInitialized += (_, _) => Vidrio.TituloOscuro(this);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _cuerpo };
        scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = FindResource("BarraDesplazamiento");
        Content = scroll;
        Armar();
    }

    void Cambio() { _config.Guardar(); _aplicar(); }

    // ---------- piezas ----------

    static TextBlock Seccion(string t) => new() { Text = t.ToUpperInvariant(), Style = (Style)Application.Current.FindResource("Seccion") };
    static TextBlock Nota(string t) => new() { Text = t, Style = (Style)Application.Current.FindResource("Nota"), Margin = new Thickness(0, 2, 0, 0) };

    WrapPanel Segmentos(IEnumerable<(string id, string titulo)> opciones, string actual, Action<string> elegir, string? nombre = null, string? grupo = null)
    {
        grupo ??= $"g{_grupo++}";
        var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        if (nombre is not null) System.Windows.Automation.AutomationProperties.SetName(w, nombre);
        foreach (var (id, titulo) in opciones)
        {
            var r = new RadioButton { Content = titulo, GroupName = grupo, IsChecked = id == actual, Style = (Style)FindResource("Segmento") };
            r.Checked += (_, _) => elegir(id);
            w.Children.Add(r);
        }
        return w;
    }

    Grid Fila(string titulo, string? nota, UIElement control)
    {
        var g = new Grid { Margin = new Thickness(0, 6, 0, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var textos = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        textos.Children.Add(new TextBlock { Text = titulo, Style = (Style)FindResource("Titulo") });
        if (nota is not null) textos.Children.Add(Nota(nota));
        g.Children.Add(textos);
        if (control is FrameworkElement fe) fe.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(control, 1);
        g.Children.Add(control);
        return g;
    }

    CheckBox Interruptor(bool valor, string nombre, Action<bool> cambiar)
    {
        var c = new CheckBox { IsChecked = valor, Style = (Style)FindResource("Interruptor") };
        System.Windows.Automation.AutomationProperties.SetName(c, nombre);
        c.Click += (_, _) => cambiar(c.IsChecked == true);
        return c;
    }

    Button Boton(string texto, Action clic)
    {
        var b = new Button { Content = texto, Style = (Style)FindResource("BotonOscuro") };
        b.Click += (_, _) => clic();
        return b;
    }

    static Image Vista(string id)
    {
        var p = Personaje.Cargar(id);
        var img = new Image { Source = p.Imagen(p.Clave(20, Animo.Fresco)), Width = 44, Height = 44, Margin = new Thickness(0, 0, 10, 0) };
        RenderOptions.SetBitmapScalingMode(img, p is PersonajeClawd ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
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
                pila.Children.Add(new TextBlock
                {
                    Text = g.Key == "Villar JA" ? "Villar JA" : $"{g.Key} (marca de {(g.Key == "Claude" ? "Anthropic" : "OpenAI")}, no oficial{(g.Key == "Codex" ? "; se descarga la primera vez" : "")})",
                    Style = (Style)FindResource("Nota"), Margin = new Thickness(0, 6, 0, 0),
                });
            pila.Children.Add(Segmentos(g.Select(f => (f.Id, f.Titulo)), actual, elegir, nombre, grupo: $"p-{nombre}"));
        }
        return pila;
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
        var serie = new StackPanel { Orientation = Orientation.Horizontal };
        serie.Children.Add(Vista(_config.Personaje));
        serie.Children.Add(new TextBlock { Text = "De serie", Style = (Style)FindResource("Titulo"), VerticalAlignment = VerticalAlignment.Center });
        _cuerpo.Children.Add(serie);
        _cuerpo.Children.Add(Nota("El de todos los servicios que no tengan uno propio."));
        _cuerpo.Children.Add(Personajes(_config.Personaje, v => { _config.Personaje = v; Cambio(); Armar(); }, "Personaje de serie", conIgual: false));
        foreach (var p in _catalogo.Todos)
        {
            var propio = _config.Personajes.GetValueOrDefault(p.Id, "");
            var cab = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
            cab.Children.Add(Vista(_config.PersonajeDe(p.Id)));
            cab.Children.Add(new TextBlock { Text = p.Nombre, Style = (Style)FindResource("Titulo"), VerticalAlignment = VerticalAlignment.Center });
            _cuerpo.Children.Add(cab);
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
            System.Windows.Automation.AutomationProperties.SetName(subir, $"Subir {p.Nombre}");
            System.Windows.Automation.AutomationProperties.SetName(bajar, $"Bajar {p.Nombre}");
            acciones.Children.Add(subir);
            acciones.Children.Add(bajar);
            acciones.Children.Add(Interruptor(_config.Encendido(p.Id), p.Nombre, si => { _catalogo.Encender(p.Id, si); _aplicar(); }));
            _cuerpo.Children.Add(Fila(p.Nombre, Fuente(p), acciones));
        }
        var archivo = Boton("Añadir por archivo… (abre la carpeta)", () => Abrir(Rutas.ProveedoresPorArchivo));
        archivo.HorizontalAlignment = HorizontalAlignment.Left;
        archivo.Margin = new Thickness(0, 6, 0, 0);
        _cuerpo.Children.Add(archivo);
        _cuerpo.Children.Add(Nota("Cualquier servicio (Gemini u otro) aparece solo si un script deja su JSON en esa carpeta. Formato en docs/proveedores.md."));

        _cuerpo.Children.Add(Seccion("Avisos"));
        _cuerpo.Children.Add(Fila("Notificaciones de Windows", "Al bajar del umbral, al agotarse y al volver. Una vez por cruce, nunca repetidas.",
            Interruptor(_config.Avisos, "Notificaciones", v => { _config.Avisos = v; Cambio(); })));
        _cuerpo.Children.Add(new TextBlock { Text = "Avisar cuando quede menos de", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 6, 0, 0) });
        _cuerpo.Children.Add(Segmentos([("20", "20 %"), ("30", "30 %"), ("40", "40 %")], _config.Umbral.ToString(),
            v => { _config.Umbral = int.Parse(v); Cambio(); }, "Umbral de aviso"));
        _cuerpo.Children.Add(Nota("También es donde la barra pasa a rojo."));
        _cuerpo.Children.Add(Fila("Horario sin avisos", "Opcional: en esas horas no salen notificaciones ni se asoma. Apagado, avisa siempre.",
            Interruptor(_config.HorarioSinAvisos, "Horario sin avisos", v => { _config.HorarioSinAvisos = v; Cambio(); })));
        _cuerpo.Children.Add(new TextBlock { Text = "Sin avisos desde", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 6, 0, 0) });
        _cuerpo.Children.Add(Segmentos([("20", "20:00"), ("21", "21:00"), ("22", "22:00"), ("23", "23:00"), ("0", "00:00")], _config.SinAvisosDesde.ToString(),
            v => { _config.SinAvisosDesde = int.Parse(v); Cambio(); }, "Sin avisos desde"));
        _cuerpo.Children.Add(new TextBlock { Text = "Hasta", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 6, 0, 0) });
        _cuerpo.Children.Add(Segmentos([("6", "6:00"), ("7", "7:00"), ("8", "8:00"), ("9", "9:00")], _config.SinAvisosHasta.ToString(),
            v => { _config.SinAvisosHasta = int.Parse(v); Cambio(); }, "Sin avisos hasta"));
        _cuerpo.Children.Add(Fila("Proyección de agotamiento", "Con el ritmo de la última hora: «a este ritmo, sin margen a las 15:40» si se agotaría antes de renovarse. Un aviso por ventana.",
            Interruptor(_config.Proyeccion, "Proyección de agotamiento", v => { _config.Proyeccion = v; Cambio(); })));

        _cuerpo.Children.Add(Seccion("Sonda de Claude"));
        _cuerpo.Children.Add(Fila("Leer Claude cuando uso la app", "Solo si estás usando Claude y el dato tiene más de N minutos. ~0,001 USD equivalentes por sonda; se apunta en el historial.",
            Interruptor(_config.SondaClaude, "Sonda de Claude", v => { _config.SondaClaude = v; Cambio(); })));
        _cuerpo.Children.Add(new TextBlock { Text = "Como mucho una cada", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 6, 0, 0) });
        _cuerpo.Children.Add(Segmentos([("5", "5 min"), ("10", "10 min"), ("15", "15 min"), ("30", "30 min")], _config.MinutosSonda.ToString(),
            v => { _config.MinutosSonda = int.Parse(v); Cambio(); }, "Frecuencia de la sonda"));

        _cuerpo.Children.Add(Seccion("Comodidad"));
        _cuerpo.Children.Add(new TextBlock { Text = "Tamaño", Style = (Style)FindResource("Titulo") });
        _cuerpo.Children.Add(Segmentos([("80", "80 %"), ("100", "100 %"), ("125", "125 %"), ("150", "150 %")], _config.Tamano.ToString(),
            v => { _config.Tamano = int.Parse(v); Cambio(); }, "Tamaño"));
        _cuerpo.Children.Add(Fila("Ocultar en pantalla completa", "Mientras un vídeo, un juego o una presentación ocupan la pantalla; vuelve solo al salir.",
            Interruptor(_config.OcultarPantallaCompleta, "Ocultar en pantalla completa", v => { _config.OcultarPantallaCompleta = v; Cambio(); })));
        _cuerpo.Children.Add(Fila("Atajo Ctrl+Alt+P", "Muestra u oculta el widget desde cualquier app. Si otra app ya lo usa, no se activa (queda en el registro).",
            Interruptor(_config.Atajo, "Atajo Ctrl+Alt+P", v => { _config.Atajo = v; Cambio(); })));
        _cuerpo.Children.Add(Fila("Buscar actualizaciones", "Una vez al día mira en GitHub si hay una versión nueva y te avisa; se instala solo si aceptas.",
            Interruptor(_config.BuscarActualizaciones, "Buscar actualizaciones", v => { _config.BuscarActualizaciones = v; Cambio(); })));

        _cuerpo.Children.Add(Seccion("Panel"));
        _cuerpo.Children.Add(new TextBlock { Text = "Transparencia", Style = (Style)FindResource("Titulo") });
        _cuerpo.Children.Add(Segmentos([("opaco", "Opaco"), ("medio", "Medio"), ("vidrio", "Vidrio")], _config.Opacidad,
            v => { _config.Opacidad = v; Cambio(); }, "Transparencia"));
        _cuerpo.Children.Add(new TextBlock { Text = "Posición", Style = (Style)FindResource("Titulo") });
        _cuerpo.Children.Add(Segmentos([("detras", "Detrás de las ventanas"), ("encima", "Encima de todo"), ("abajo", "Acoplado abajo"), ("arriba", "Acoplado arriba")],
            _config.PosicionVisible(), v => { _config.ElegirPosicion(v); Cambio(); }, "Posición"));
        _cuerpo.Children.Add(new TextBlock
        {
            Text = "Detrás no tapa nada: se asoma con Ctrl+Alt+P, el icono de la bandeja o un aviso, y vuelve atrás al usar otra ventana. Acoplado: una franja de lado a lado que Windows reserva, como la barra de tareas (la vista elegida vuelve al desacoplar).",
            Style = (Style)FindResource("Nota"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8),
        });
        _cuerpo.Children.Add(new TextBlock { Text = "Lugar", Style = (Style)FindResource("Titulo") });
        _cuerpo.Children.Add(Segmentos([("", "Donde lo deje"), ("abajo-derecha", "Abajo a la derecha"), ("abajo-izquierda", "Abajo a la izquierda"), ("arriba-derecha", "Arriba a la derecha"), ("arriba-izquierda", "Arriba a la izquierda")],
            _config.Esquina, v => { _config.Esquina = v; Cambio(); }, "Lugar"));
        _cuerpo.Children.Add(new TextBlock
        {
            Text = "Anclado, vuelve a su esquina al cambiar de monitor, de resolución o de vista; si lo arrastras, se ancla a la esquina más cercana.",
            Style = (Style)FindResource("Nota"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8),
        });
        _cuerpo.Children.Add(Fila("Apartarse al pasar el ratón", "Cuando está delante: casi transparente y los clics pasan a la ventana de abajo. Mantén Ctrl para usarlo.",
            Interruptor(_config.Apartarse, "Apartarse al pasar el ratón", v => { _config.Apartarse = v; Cambio(); })));
        _cuerpo.Children.Add(Fila("Iniciar con Windows", null,
            Interruptor(Inicio.ConWindows, "Iniciar con Windows", v => Inicio.ConWindows = v)));

        _cuerpo.Children.Add(Seccion("Historial"));
        var borrar = Boton("Borrar historial…", () => { });
        borrar.Click += (_, _) =>
        {
            // Dos pasos, sin dialogo de Windows: el boton pide confirmacion.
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

    static void Abrir(string ruta)
    {
        Directory.CreateDirectory(ruta);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{ruta}\"") { UseShellExecute = true });
    }
}
