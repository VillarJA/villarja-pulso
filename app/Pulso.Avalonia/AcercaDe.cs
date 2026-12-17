using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>Lo que el «Acerca de» necesita de la ventana principal (version y actualizacion).</summary>
public interface IVersiones
{
    Version Actual { get; }
    string Compilacion { get; }
    Novedad? Pendiente { get; }
    bool Instalando { get; }
    /// <summary>False si este sistema no tiene paquete (no se busca nada).</summary>
    bool PuedeActualizar { get; }
    Task<(Novedad? Novedad, bool Ok)> Comprobar();
    Task Actualizar();
}

/// <summary>
/// «Acerca de Pulso», igual que la WPF (app/Pulso/Ventanas/AcercaDe.cs; docs/diseno/acerca-e-instalador.md).
/// </summary>
public sealed class AcercaDe : Window
{
    const string Repo = "https://github.com/" + Actualizacion.Repo;
    readonly IVersiones _v;
    readonly ISistema _sistema;
    readonly TextBlock _estado = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    readonly StackPanel _acciones = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
    string _pagina = Repo + "/releases";

    public AcercaDe(IVersiones v, ISistema sistema, string personaje)
    {
        _v = v;
        _sistema = sistema;
        Title = "Acerca de Pulso";
        Ventanas.Preparar(this, 420);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        var cuerpo = new StackPanel();
        var cabeza = new StackPanel { Orientation = Orientation.Horizontal };
        var p = Personaje.Cargar(personaje);
        var img = new Image { Source = p.Imagen(p.Clave(20, Animo.Fresco)), Width = 64, Height = 64, Margin = new Thickness(0, 0, 14, 0) };
        RenderOptions.SetBitmapInterpolationMode(img, p.Pixelado ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);
        cabeza.Children.Add(img);
        var nombre = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nombre.Children.Add(new TextBlock { Text = "PULSO", FontFamily = (FontFamily)Application.Current!.FindResource("Display")!, FontSize = 22, FontWeight = FontWeight.SemiBold });
        nombre.Children.Add(Ventanas.Texto("de Villar JA", "nota"));
        cabeza.Children.Add(nombre);
        cuerpo.Children.Add(cabeza);

        cuerpo.Children.Add(new TextBlock { Text = $"Versión {v.Actual}", FontSize = 20, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 18, 0, 0) });
        if (v.Compilacion.Length > 0) cuerpo.Children.Add(Ventanas.Texto($"compilación {v.Compilacion}", "nota"));

        var sec = Ventanas.Texto("ACTUALIZACIONES", "seccion"); sec.Margin = new Thickness(0, 18, 0, 6);
        cuerpo.Children.Add(sec);
        cuerpo.Children.Add(_estado);
        cuerpo.Children.Add(_acciones);

        var mas = Ventanas.Texto("MÁS", "seccion"); mas.Margin = new Thickness(0, 18, 0, 4);
        cuerpo.Children.Add(mas);
        var enlaces = new WrapPanel();
        enlaces.Children.Add(Enlace("Novedades", () => Web(_pagina)));
        enlaces.Children.Add(Enlace("Código y ayuda", () => Web(Repo)));
        enlaces.Children.Add(Enlace("Licencia", () => Web(Repo + "/blob/main/LICENSE")));
        enlaces.Children.Add(Enlace("Carpeta de datos", () => _sistema.AbrirCarpeta(Rutas.Datos)));
        cuerpo.Children.Add(enlaces);

        var pie = Ventanas.Texto("© 2026 Villar JA · Licencia MIT. Clawd y las mascotas de Codex son de Anthropic y OpenAI y quedan fuera de la licencia.", "nota");
        pie.TextWrapping = TextWrapping.Wrap; pie.Margin = new Thickness(0, 16, 0, 0);
        cuerpo.Children.Add(pie);

        Content = new Border { Padding = new Thickness(24, 20, 24, 20), Child = cuerpo };
        if (!v.PuedeActualizar) Pintar("Las actualizaciones automáticas no están disponibles en este sistema.", error: false, Boton("Ver versiones", () => Web(_pagina)));
        else if (v.Pendiente is { } n) Mostrar(n, ok: true, desde: null);
        else Pintar("Comprobando si hay una versión nueva…", error: false);
        Opened += async (_, _) =>
        {
            if (Captura.Activa) Mostrar(null, ok: true, desde: DateTime.Now);
            else if (v.PuedeActualizar && v.Pendiente is null) await Comprobar();
        };
    }

    async Task Comprobar()
    {
        Pintar("Comprobando si hay una versión nueva…", error: false);
        var (n, ok) = await _v.Comprobar();
        Mostrar(n, ok, DateTime.Now);
    }

    void Mostrar(Novedad? n, bool ok, DateTime? desde)
    {
        if (n is not null)
        {
            _pagina = n.Pagina;
            if (_v.Instalando) { Pintar($"Descargando la {n.Version}…", error: false); return; }
            Pintar($"Hay una versión nueva: {n.Version}", error: false,
                Boton("Actualizar ahora", async () => { Pintar($"Descargando la {n.Version}…", error: false); await _v.Actualizar(); }));
        }
        else if (ok) Pintar($"Estás al día{(desde is { } d ? $" · comprobado a las {d:HH:mm}" : "")}", error: false, Boton("Buscar de nuevo", async () => await Comprobar()));
        else Pintar("No se pudo comprobar (sin conexión con GitHub). Pulso lo volverá a intentar mañana.", error: true, Boton("Reintentar", async () => await Comprobar()));
    }

    void Pintar(string texto, bool error, params Button[] botones)
    {
        _estado.Text = texto;
        _estado.Foreground = new SolidColorBrush(error ? Color.FromRgb(0xFF, 0x8A, 0x80) : Color.FromRgb(0xED, 0xED, 0xED));
        _acciones.Children.Clear();
        foreach (var b in botones) _acciones.Children.Add(b);
        _acciones.IsVisible = botones.Length > 0;
    }

    static Button Boton(string texto, Action clic)
    {
        var b = new Button { Content = texto, Margin = new Thickness(0, 0, 8, 0) };
        b.Classes.Add("oscuro");
        b.Click += (_, _) => clic();
        return b;
    }

    static Button Enlace(string texto, Action clic)
    {
        var b = Boton(texto, clic);
        b.Margin = new Thickness(0, 4, 8, 4);
        return b;
    }

    // Solo paginas de GitHub de este repo; las abre el navegador del sistema.
    void Web(string url)
    {
        if (url.StartsWith("https://github.com/", StringComparison.Ordinal))
            _ = TopLevel.GetTopLevel(this)?.Launcher.LaunchUriAsync(new Uri(url));
    }
}
