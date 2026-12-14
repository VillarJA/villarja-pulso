using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Ventanas;

/// <summary>
/// Historial de consumo: lo que quedaba de cada servicio (24 h o 7 dias), resumen por dia con
/// incidencias y coste de las sondas, y lo que gasta el propio widget. Exporta CSV.
/// Lee el historial al abrir y al cambiar de pestaña; no se actualiza solo (no gasta).
/// </summary>
public sealed class HistorialVentana : Window
{
    static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-DO");
    readonly Historial _historial;
    readonly IReadOnlyList<IProveedor> _proveedores;
    readonly Func<IReadOnlyList<Historial.Punto>>? _ejemplo;
    readonly StackPanel _cuerpo = new() { Margin = new Thickness(22, 14, 22, 22) };
    bool _semana;

    public HistorialVentana(Historial historial, IReadOnlyList<IProveedor> proveedores, Func<IReadOnlyList<Historial.Punto>>? ejemplo = null)
    {
        _historial = historial;
        _proveedores = proveedores;
        _ejemplo = ejemplo;
        Title = "Pulso · Historial de consumo";
        Width = 660;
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

    TextBlock Nota(string t) => new() { Text = t, Style = (Style)FindResource("Nota") };
    TextBlock Celda(string t, bool cabecera = false, Brush? color = null) => new()
    {
        Text = t, FontSize = 12, Margin = new Thickness(0, 6, 10, 6), TextWrapping = TextWrapping.Wrap,
        FontWeight = cabecera ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = color ?? (cabecera ? (Brush)FindResource("TextoSuave") : (Brush)FindResource("TextoFuerte")),
    };

    void Armar()
    {
        _cuerpo.Children.Clear();
        var desde = DateTimeOffset.Now.AddDays(_semana ? -7 : -1);
        var todos = _ejemplo?.Invoke() ?? _historial.Desde(DateTimeOffset.Now.AddDays(-7));
        var puntos = todos.Where(p => p.Cuando >= desde).ToList();

        // Pestañas
        var pestañas = new WrapPanel();
        foreach (var (semana, t) in new[] { (false, "24 h"), (true, "7 días") })
        {
            var r = new RadioButton { Content = t, GroupName = "rango", IsChecked = semana == _semana, Style = (Style)FindResource("Segmento") };
            r.Checked += (_, _) => { _semana = semana; Armar(); };
            pestañas.Children.Add(r);
        }
        _cuerpo.Children.Add(pestañas);

        var usos = puntos.Where(p => p.Clase == "uso").ToList();
        if (todos.Count == 0 || usos.Count == 0 && !_semana)
        {
            var vacio = new StackPanel { Margin = new Thickness(0, 30, 0, 30), HorizontalAlignment = HorizontalAlignment.Center };
            vacio.Children.Add(new TextBlock { Text = "Aún no hay historial", Style = (Style)FindResource("Titulo"), HorizontalAlignment = HorizontalAlignment.Center });
            vacio.Children.Add(Nota("Se guarda desde que Pulso está abierto: cada cambio de uso, cada sonda y lo que gasta el propio widget cada 15 min."));
            _cuerpo.Children.Add(vacio);
            Pie(todos);
            return;
        }

        // Grafica: lo que quedaba de la ventana de 5 h
        _cuerpo.Children.Add(new TextBlock { Text = "Lo que quedaba de la ventana de 5 h", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 12, 0, 6) });
        var g = new Grafica { Height = 150, Margin = new Thickness(0, 0, 0, 4) };
        g.Poner(_proveedores.Select(p => (p.Id, p.Nombre)).ToList(), usos, desde, DateTimeOffset.Now);
        _cuerpo.Children.Add(g);
        var leyenda = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        string[] trazos = ["━━", "╍╍", "┈┈"];
        for (var i = 0; i < Math.Min(3, _proveedores.Count); i++)
            leyenda.Children.Add(new TextBlock { Text = $"{trazos[i]} {_proveedores[i].Nombre}", FontSize = 12, Margin = new Thickness(0, 0, 18, 0), Foreground = Grafica.Colores[i] });
        _cuerpo.Children.Add(leyenda);
        _cuerpo.Children.Add(Nota("Una subida brusca es el reinicio de la ventana de 5 h."));

        // Tabla por dia
        _cuerpo.Children.Add(new TextBlock { Text = "Por día", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 18, 0, 4) });
        var dias = Historial.PorDia(todos.Where(p => p.Cuando >= DateTimeOffset.Now.AddDays(-7)));
        var tabla = new Grid();
        tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        foreach (var _ in _proveedores) tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
        tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
        void Poner(UIElement e, int fila, int col) { Grid.SetRow(e, fila); Grid.SetColumn(e, col); tabla.Children.Add(e); }
        tabla.RowDefinitions.Add(new RowDefinition());
        Poner(Celda("Día", true), 0, 0);
        for (var i = 0; i < _proveedores.Count; i++) Poner(Celda($"{_proveedores[i].Nombre}: mín. que quedó (5 h · sem.)", true), 0, i + 1);
        Poner(Celda("Sondas de Claude", true), 0, _proveedores.Count + 1);
        Poner(Celda("Incidencias", true), 0, _proveedores.Count + 2);
        var fila = 1;
        foreach (var d in dias)
        {
            tabla.RowDefinitions.Add(new RowDefinition());
            Poner(new Rectangle { Height = 1, Fill = (Brush)FindResource("Borde"), VerticalAlignment = VerticalAlignment.Top }, fila, 0);
            Grid.SetColumnSpan(tabla.Children[^1], _proveedores.Count + 3);
            Poner(Celda(d.Fecha.ToString("ddd d MMM", Es)), fila, 0);
            var agotados = new List<string>();
            for (var i = 0; i < _proveedores.Count; i++)
            {
                var texto = "—";
                if (d.Proveedores.TryGetValue(_proveedores[i].Id, out var v))
                {
                    var c = v.MaxCorta is { } mc ? $"{Math.Round(100 - mc)} %" : "—";
                    var l = v.MaxLarga is { } ml ? $"{Math.Round(100 - ml)} %" : "—";
                    texto = $"{c} · {l}";
                    if (v.MaxCorta >= 100) agotados.Add(_proveedores[i].Nombre);
                }
                Poner(Celda(texto), fila, i + 1);
            }
            Poner(Celda(d.Sondas == 0 ? "—" : $"{d.Sondas} ({d.UsdSondas.ToString("0.000", Es)} USD)"), fila, _proveedores.Count + 1);
            var inc = new List<string>();
            if (agotados.Count > 0) inc.Add($"agotado: {string.Join(", ", agotados)}");
            if (d.Errores > 0) inc.Add($"⚠ {d.Errores} error{(d.Errores == 1 ? "" : "es")}");
            Poner(Celda(inc.Count == 0 ? "—" : string.Join(" · ", inc), color: d.Errores > 0 ? new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)) : null), fila, _proveedores.Count + 2);
            fila++;
        }
        _cuerpo.Children.Add(tabla);

        // Errores recientes, con su texto
        var errores = todos.Where(p => p.Clase == "error").OrderByDescending(p => p.T).Take(3).ToList();
        foreach (var e in errores)
            _cuerpo.Children.Add(new TextBlock { Text = $"⚠ {e.Cuando.ToLocalTime().ToString("ddd d, HH:mm", Es)} · {e.Proveedor}: {e.Fuente}", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)), Margin = new Thickness(0, 4, 0, 0) });

        // Consumo del propio widget
        var w = todos.Where(p => p.Clase == "widget" && p.Cuando >= desde).ToList();
        _cuerpo.Children.Add(new TextBlock { Text = "El propio widget", Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 18, 0, 2) });
        _cuerpo.Children.Add(Nota(w.Count == 0
            ? "Sin medidas todavía (se mide cada 15 min)."
            : $"CPU media {w.Average(p => p.Cpu ?? 0).ToString("0.00", Es)} % de un núcleo ({(w.Average(p => p.Cpu ?? 0) / Environment.ProcessorCount).ToString("0.00", Es)} % del total) · memoria máx. {w.Max(p => p.Mb ?? 0):0} MB · {w.Count} medidas."));
        Pie(todos);
    }

    void Pie(IReadOnlyList<Historial.Punto> todos)
    {
        var pie = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        pie.ColumnDefinitions.Add(new ColumnDefinition());
        pie.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        pie.Children.Add(Nota("Se guarda solo en este equipo (90 días)."));
        var botones = new StackPanel { Orientation = Orientation.Horizontal };
        var carpeta = new Button { Content = "Abrir carpeta", Style = (Style)FindResource("BotonOscuro"), Margin = new Thickness(0, 0, 8, 0) };
        carpeta.Click += (_, _) => { Directory.CreateDirectory(Rutas.Historial); Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Rutas.Historial}\"") { UseShellExecute = true }); };
        var csv = new Button { Content = "Exportar CSV (30 días)", Style = (Style)FindResource("BotonOscuro") };
        csv.Click += (_, _) =>
        {
            var ruta = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"pulso-consumo-{DateTime.Now:yyyy-MM-dd}.csv");
            File.WriteAllText(ruta, Historial.Csv(_historial.Desde(DateTimeOffset.Now.AddDays(-30))), new System.Text.UTF8Encoding(true));
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{ruta}\"") { UseShellExecute = true });
        };
        botones.Children.Add(carpeta);
        botones.Children.Add(csv);
        Grid.SetColumn(botones, 1);
        pie.Children.Add(botones);
        _cuerpo.Children.Add(pie);
    }
}

/// <summary>Grafica de lineas de lo que quedaba, con rejilla y horas. Sin animacion.</summary>
public sealed class Grafica : FrameworkElement
{
    public static readonly Brush[] Colores =
    [
        Congelar(new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED))),
        Congelar(new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8))),
        Congelar(new SolidColorBrush(Color.FromRgb(0x8C, 0x8C, 0x8C))),
    ];
    static readonly Pen[] Plumas =
    [
        CongelarP(new Pen(Colores[0], 2) { LineJoin = PenLineJoin.Round }),
        CongelarP(new Pen(Colores[1], 1.6) { DashStyle = new DashStyle([4, 3], 0), LineJoin = PenLineJoin.Round }),
        CongelarP(new Pen(Colores[2], 1.4) { DashStyle = DashStyles.Dot }),
    ];
    static readonly Pen Rejilla = CongelarP(new Pen(new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)), 1));
    static readonly Typeface Letra = new("Segoe UI");
    static Brush Congelar(Brush b) { b.Freeze(); return b; }
    static Pen CongelarP(Pen p) { p.Freeze(); return p; }

    List<List<(DateTimeOffset t, double q)>> _series = [];
    DateTimeOffset _desde, _hasta;

    public void Poner(IReadOnlyList<(string id, string nombre)> proveedores, IReadOnlyList<Historial.Punto> usos, DateTimeOffset desde, DateTimeOffset hasta)
    {
        _desde = desde; _hasta = hasta;
        _series = proveedores.Take(Plumas.Length).Select(p => usos
            .Where(u => u.Proveedor == p.id && u.Corta is not null)
            .OrderBy(u => u.T).Select(u => (u.Cuando, 100 - u.Corta!.Value)).ToList()).ToList();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        const double izq = 34, abajo = 18;
        var w = ActualWidth - izq; var h = ActualHeight - abajo;
        if (w <= 0 || h <= 0) return;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        void Texto(string t, double x, double y, bool derecha = false)
        {
            var f = new FormattedText(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Letra, 11, Colores[1], dpi);
            dc.DrawText(f, new Point(derecha ? x - f.Width : x, y));
        }
        foreach (var y in new[] { 0, 25, 50, 75, 100 })
        {
            var py = h - h * y / 100;
            dc.DrawLine(Rejilla, new Point(izq, py), new Point(izq + w, py));
            if (y % 50 == 0) Texto($"{y} %", izq - 6, py - 8, derecha: true);
        }
        var total = (_hasta - _desde).TotalMinutes;
        var es = CultureInfo.GetCultureInfo("es-DO");
        var marcas = total > 2000 ? 7 : 6;
        for (var i = 0; i <= marcas; i++)
        {
            var t = _desde.AddMinutes(total * i / marcas).ToLocalTime();
            var x = izq + w * i / marcas;
            var etq = total > 2000 ? t.ToString("ddd d", es) : t.ToString("HH:mm", es);
            Texto(etq, Math.Min(Math.Max(x - 14, izq), izq + w - 30), h + 3);
        }
        for (var i = 0; i < _series.Count; i++)
        {
            var s = _series[i];
            if (s.Count == 0) continue;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                Point P(DateTimeOffset t, double q) => new(izq + w * Math.Clamp((t - _desde).TotalMinutes / total, 0, 1), h - h * q / 100);
                c.BeginFigure(P(s[0].t, s[0].q), false, false);
                foreach (var (t, q) in s.Skip(1)) c.LineTo(P(t, q), true, true);
                c.LineTo(P(_hasta, s[^1].q), true, true);
            }
            g.Freeze();
            dc.DrawGeometry(null, Plumas[i], g);
        }
    }
}
