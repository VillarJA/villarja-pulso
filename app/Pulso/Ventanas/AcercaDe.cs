using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Pulso.Nucleo;

namespace Pulso.Ventanas;

/// <summary>Lo que el «Acerca de» necesita de la ventana principal (version y actualizacion).</summary>
public interface IVersiones
{
    Version Actual { get; }
    /// <summary>Lo que va tras el «+» de la version (el commit), o "".</summary>
    string Compilacion { get; }
    Novedad? Pendiente { get; }
    bool Instalando { get; }
    Task<(Novedad? Novedad, bool Ok)> Comprobar();
    Task Actualizar();
}

/// <summary>
/// «Acerca de Pulso» (docs/diseno/acerca-e-instalador.md): version, si hay otra y los enlaces. Al
/// abrirse comprueba en GitHub (una consulta); actualizar usa el mismo camino que el menu.
/// </summary>
public sealed class AcercaDe : Window
{
    const string Repo = "https://github.com/" + Actualizacion.Repo;
    readonly IVersiones _v;
    readonly TextBlock _estado = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    readonly StackPanel _acciones = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
    string _pagina = Repo + "/releases";

    public AcercaDe(IVersiones v, string personaje)
    {
        _v = v;
        Title = "Acerca de Pulso";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)FindResource("Superficie");
        Foreground = (Brush)FindResource("TextoFuerte");
        FontFamily = (FontFamily)FindResource("Texto");
        UseLayoutRounding = true;
        SourceInitialized += (_, _) => Vidrio.TituloOscuro(this);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        var cuerpo = new StackPanel();

        // Personaje + nombre.
        var cabeza = new StackPanel { Orientation = Orientation.Horizontal };
        var p = Personaje.Cargar(personaje);
        var img = new Image { Source = p.Imagen(p.Clave(20, Animo.Fresco)), Width = 64, Height = 64, Margin = new Thickness(0, 0, 14, 0) };
        RenderOptions.SetBitmapScalingMode(img, p is PersonajeClawd ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        cabeza.Children.Add(img);
        var nombre = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nombre.Children.Add(new TextBlock { Text = "PULSO", FontFamily = (FontFamily)FindResource("Display"), FontSize = 22, FontWeight = FontWeights.SemiBold });
        nombre.Children.Add(new TextBlock { Text = "de Villar JA", Style = (Style)FindResource("Nota") });
        cabeza.Children.Add(nombre);
        cuerpo.Children.Add(cabeza);

        // Version.
        cuerpo.Children.Add(new TextBlock { Text = $"Versión {v.Actual}", FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 18, 0, 0) });
        if (v.Compilacion.Length > 0)
            cuerpo.Children.Add(new TextBlock { Text = $"compilación {v.Compilacion}", Style = (Style)FindResource("Nota") });

        // Estado de la actualizacion.
        cuerpo.Children.Add(new TextBlock { Text = "ACTUALIZACIONES", Style = (Style)FindResource("Seccion"), Margin = new Thickness(0, 18, 0, 6) });
        cuerpo.Children.Add(_estado);
        cuerpo.Children.Add(_acciones);

        // Enlaces.
        cuerpo.Children.Add(new TextBlock { Text = "MÁS", Style = (Style)FindResource("Seccion"), Margin = new Thickness(0, 18, 0, 4) });
        var enlaces = new WrapPanel();
        enlaces.Children.Add(Enlace("Novedades", () => Abrir(_pagina)));
        enlaces.Children.Add(Enlace("Código y ayuda", () => Abrir(Repo)));
        enlaces.Children.Add(Enlace("Licencia", () => Abrir(Repo + "/blob/main/LICENSE")));
        enlaces.Children.Add(Enlace("Carpeta de datos", () => Abrir(Rutas.Datos, carpeta: true)));
        cuerpo.Children.Add(enlaces);

        cuerpo.Children.Add(new TextBlock
        {
            Text = "© 2026 Villar JA · Licencia MIT. Clawd y las mascotas de Codex son de Anthropic y OpenAI y quedan fuera de la licencia.",
            Style = (Style)FindResource("Nota"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 16, 0, 0),
        });

        Content = new Border { Padding = new Thickness(24, 20, 24, 20), Child = cuerpo };
        if (v.Pendiente is { } n) Mostrar(n, ok: true, desde: null);
        else Pintar("Comprobando si hay una versión nueva…", error: false);
        Loaded += async (_, _) => { if (v.Pendiente is null && !Captura.Activa) await Comprobar(); else if (Captura.Activa) Mostrar(null, ok: true, desde: DateTime.Now); };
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
        _estado.Foreground = error ? new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)) : (Brush)FindResource("TextoFuerte");
        _acciones.Children.Clear();
        foreach (var b in botones) _acciones.Children.Add(b);
        _acciones.Visibility = botones.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    Button Boton(string texto, Action clic)
    {
        var b = new Button { Content = texto, Style = (Style)FindResource("BotonOscuro"), Margin = new Thickness(0, 0, 8, 0) };
        b.Click += (_, _) => clic();
        return b;
    }

    Button Enlace(string texto, Action clic)
    {
        var b = Boton(texto, clic);
        b.Margin = new Thickness(0, 4, 8, 4);
        return b;
    }

    static void Abrir(string destino, bool carpeta = false)
    {
        if (carpeta) { System.IO.Directory.CreateDirectory(destino); Process.Start(new ProcessStartInfo("explorer.exe", $"\"{destino}\"") { UseShellExecute = true }); }
        else if (destino.StartsWith("https://github.com/", StringComparison.Ordinal)) Process.Start(new ProcessStartInfo(destino) { UseShellExecute = true });
    }
}
