using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Pulso.Nucleo;

namespace Pulso.Av;

public enum Disposicion { Fila, Columna, Chip, Compacta }

/// <summary>Colores de la marca, tema oscuro (los mismos que App.xaml de la WPF).</summary>
static class Tinta
{
    public static readonly IBrush Fuerte = new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED));
    public static readonly IBrush Suave = new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8));
    public static readonly IBrush Pista = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A));
    public static readonly IBrush Quieto = new SolidColorBrush(Color.FromRgb(0x6F, 0x6F, 0x6F));
    public static readonly IBrush Error = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80));
    public static readonly IBrush Claro = Degradado(Color.FromRgb(0xCF, 0xCF, 0xCF), Color.FromRgb(0xF5, 0xF5, 0xF5));
    public static readonly IBrush Rojo = Degradado(Color.FromRgb(0xC4, 0x12, 0x30), Color.FromRgb(0xD8, 0x20, 0x3C));
    public static readonly IBrush RojoPunto = new SolidColorBrush(Color.FromRgb(0xD8, 0x20, 0x3C));

    static IBrush Degradado(Color a, Color b) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new GradientStop(a, 0), new GradientStop(b, 1) },
    };
}

/// <summary>
/// Una barra (pista, relleno y marca de ritmo) dibujada de una vez: no depende del ancho medido de
/// otros elementos, se repinta solo cuando cambia el dato.
/// </summary>
sealed class Barra : Control
{
    double _valor;
    double? _ritmo;
    IBrush _relleno = Tinta.Claro;
    static readonly IPen BordeRitmo = new Pen(Tinta.Fuerte, 1);
    static readonly IBrush FondoRitmo = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x12));

    public void Poner(double valor, IBrush relleno, double? ritmo = null)
    {
        if (valor == _valor && ReferenceEquals(relleno, _relleno) && ritmo == _ritmo) return;
        _valor = valor; _relleno = relleno; _ritmo = ritmo;
        InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        var w = Bounds.Width; var h = Bounds.Height;
        if (w <= 0) return;
        var r = h / 2;
        dc.DrawRectangle(Tinta.Pista, null, new Rect(0, 0, w, h), r, r);
        var lleno = w * Math.Clamp(_valor, 0, 100) / 100;
        if (lleno > 0) dc.DrawRectangle(_relleno, null, new Rect(0, 0, lleno, h), r, r);
        if (_ritmo is { } p)
        {
            var x = Math.Max(0, w * p / 100 - 1.5);
            dc.DrawRectangle(FondoRitmo, BordeRitmo, new Rect(x, -1, 3, h + 2), 1.5, 1.5);
        }
    }
}

/// <summary>
/// Los numeros de un proveedor: cifra con su etiqueta, barra de la ventana corta con la marca de
/// ritmo, barra fina de la semana, cuenta atras y avisos. Rojo solo por debajo del umbral.
/// </summary>
public sealed class Medidor : StackPanel
{
    readonly Grid _cabFila = new();
    readonly StackPanel _cabColumna = new() { HorizontalAlignment = HorizontalAlignment.Center, IsVisible = false };
    readonly Ellipse _punto = Punto(new Thickness(0, 0, 7, 5), VerticalAlignment.Bottom), _puntoC = Punto(new Thickness(0, 0, 7, 0), VerticalAlignment.Center);
    readonly TextBlock _nombre = Texto(13, true), _nombreC = Texto(13, true);
    readonly TextBlock _etiqueta = Texto(12, false), _etiquetaC = Texto(12, false);
    readonly TextBlock _porcentaje = Texto(20, true), _porcentajeC = Texto(26, true);
    readonly Barra _barra = new() { Height = 5, Margin = new Thickness(0, 7, 0, 0) };
    readonly Barra _barraSem = new() { Height = 2, Margin = new Thickness(0, 5, 0, 0) };
    readonly TextBlock _detalle = Texto(12, false), _aviso = Texto(12, false);

    Lectura? _lectura;
    TimeSpan _ventana = TimeSpan.FromHours(5);
    Medida _medida = Medida.Queda;
    Disposicion _disp = Disposicion.Fila;
    int _umbral = 30;
    DateTimeOffset? _agotara;

    static Ellipse Punto(Thickness m, VerticalAlignment v) => new() { Width = 7, Height = 7, Margin = m, Fill = Tinta.Quieto, VerticalAlignment = v };
    static TextBlock Texto(double tam, bool fuerte) => new()
    {
        FontSize = tam,
        FontWeight = fuerte ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = fuerte ? Tinta.Fuerte : Tinta.Suave,
    };

    public Medidor()
    {
        _nombre.VerticalAlignment = VerticalAlignment.Bottom;
        _nombre.TextTrimming = TextTrimming.CharacterEllipsis;
        var izq = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Children = { _punto, _nombre } };
        _etiqueta.Text = _etiquetaC.Text = "queda";
        _etiqueta.VerticalAlignment = VerticalAlignment.Bottom;
        _etiqueta.Margin = new Thickness(8, 0, 4, 4);
        _porcentaje.Text = _porcentajeC.Text = "–";
        var der = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Children = { _etiqueta, _porcentaje } };
        _cabFila.Children.Add(izq);
        _cabFila.Children.Add(der);

        _etiquetaC.VerticalAlignment = VerticalAlignment.Bottom;
        _etiquetaC.Margin = new Thickness(0, 0, 4, 5);
        _cabColumna.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { _puntoC, _nombreC } });
        _cabColumna.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0), Children = { _etiquetaC, _porcentajeC } });

        _detalle.Margin = new Thickness(0, 6, 0, 0);
        _detalle.TextTrimming = TextTrimming.CharacterEllipsis;
        _aviso.Margin = new Thickness(0, 2, 0, 0);
        _aviso.TextWrapping = TextWrapping.Wrap;
        _aviso.IsVisible = false;

        Children.Add(_cabFila);
        Children.Add(_cabColumna);
        Children.Add(_barra);
        Children.Add(_barraSem);
        Children.Add(_detalle);
        Children.Add(_aviso);
    }

    public Disposicion Disposicion
    {
        get => _disp;
        set
        {
            _disp = value;
            var columna = value == Disposicion.Columna;
            _cabFila.IsVisible = !columna;
            _cabColumna.IsVisible = columna;
            var compacta = value == Disposicion.Compacta;
            _barraSem.IsVisible = !compacta;
            _detalle.IsVisible = !compacta;
            _porcentaje.FontSize = value switch { Disposicion.Chip => 18, Disposicion.Compacta => 15, _ => 20 };
            _nombre.FontSize = compacta ? 12 : 13;
            _detalle.TextAlignment = _aviso.TextAlignment = columna ? TextAlignment.Center : TextAlignment.Left;
            _detalle.TextWrapping = columna ? TextWrapping.Wrap : TextWrapping.NoWrap;
        }
    }

    public void Mostrar(Lectura lectura, TimeSpan ventanaCorta, Medida medida, string? nombreCorto = null, int umbral = 30, DateTimeOffset? agotara = null)
    {
        _umbral = umbral;
        _agotara = agotara;
        _lectura = lectura;
        _ventana = ventanaCorta;
        _medida = medida;
        _nombre.Text = _nombreC.Text = nombreCorto ?? lectura.Nombre;
        _etiqueta.Text = _etiquetaC.Text = medida == Medida.Queda ? "queda" : "usado";
        Refrescar();
    }

    void PonerPunto(IBrush b) => _punto.Fill = _puntoC.Fill = b;

    public void Refrescar()
    {
        if (_lectura is null) return;
        var ahora = DateTimeOffset.Now;
        var uso = _lectura.Uso;
        if (uso is null)
        {
            _porcentaje.Text = _porcentajeC.Text = "–";
            _barra.Poner(0, Tinta.Claro);
            _barraSem.Poner(0, Tinta.Suave);
            _detalle.Text = _lectura.Mensaje ?? "Sin datos todavía";
            _detalle.IsVisible = true;
            _detalle.TextWrapping = TextWrapping.Wrap;
            _aviso.IsVisible = false;
            PonerPunto(_lectura.Estado == EstadoLectura.Error ? Tinta.Error : Tinta.Quieto);
            return;
        }
        var compacta = _disp == Disposicion.Compacta;
        if (compacta) _detalle.IsVisible = false;
        var q = Queda.De(uso, ahora);
        double? valor = q.Corta is { } qc ? Medidas.Valor(_medida, qc) : null;
        double? valorSem = q.Larga is { } ql ? Medidas.Valor(_medida, ql) : null;
        _porcentaje.Text = _porcentajeC.Text = valor is null ? "–" : $"{Math.Round(valor.Value)}%";
        double? ritmo = Animos.Ritmo(uso.Corta, _ventana, ahora) is { } r ? (_medida == Medida.Queda ? 100 - r : r) : null;
        _barra.Poner(valor ?? 0, q.Corta <= _umbral ? Tinta.Rojo : Tinta.Claro, ritmo);
        _barraSem.Poner(valorSem ?? 0, q.Larga <= _umbral ? Tinta.Rojo : Tinta.Suave);

        var partes = new List<string>();
        if (q.Vuelve is { } rr && rr > ahora) partes.Add($"{(q.Corta is <= 0 ? "vuelve" : "renueva")} en {Textos.Falta(rr - ahora)}");
        if (valorSem is not null) partes.Add($"sem. {Math.Round(valorSem.Value)}%");
        _detalle.Text = string.Join(_disp == Disposicion.Columna ? "\n" : "  ·  ", partes);

        if (_lectura.Estado == EstadoLectura.Error)
        {
            _aviso.Text = $"⚠ {_lectura.Mensaje}";
            _aviso.Foreground = Tinta.Error;
            _aviso.IsVisible = !compacta;
            PonerPunto(Tinta.Error);
        }
        else if (ahora - uso.Leido > TimeSpan.FromMinutes(10))
        {
            _aviso.Text = $"dato de hace {Textos.Falta(ahora - uso.Leido)} ({uso.Fuente})";
            _aviso.Foreground = Tinta.Suave;
            _aviso.IsVisible = !compacta;
            PonerPunto(Tinta.Quieto);
        }
        else if (_agotara is { } ag && !compacta)
        {
            _aviso.Text = $"a este ritmo, sin margen a las {ag.ToLocalTime():HH:mm}";
            _aviso.Foreground = Tinta.Error;
            _aviso.IsVisible = true;
            PonerPunto(Tinta.Fuerte);
        }
        else
        {
            _aviso.IsVisible = false;
            PonerPunto(Tinta.Fuerte);
        }
        ToolTip.SetTip(this, $"{_lectura.Nombre}: leído {uso.Leido.ToLocalTime():HH:mm} ({uso.Fuente})"
                  + (uso.Plan is { } p ? $" · plan {p}" : "")
                  + (q.Corta is { } c1 ? $"\nQueda {Math.Round(c1)} % · usado {Math.Round(100 - c1)} % (5 h)" : "")
                  + (uso.Larga?.Reinicia is { } rs ? $"\nSemana: se renueva {rs.ToLocalTime():ddd d MMM, HH:mm}" : ""));
    }
}

/// <summary>Minigrafica de lo que quedaba en las ultimas 24 h, una linea por proveedor. No se anima.</summary>
public sealed class Tendencia : Control
{
    static readonly IPen[] Plumas =
    [
        new Pen(Tinta.Fuerte, 1.5) { LineJoin = PenLineJoin.Round },
        new Pen(Tinta.Suave, 1.2) { DashStyle = new DashStyle([3, 2], 0), LineJoin = PenLineJoin.Round },
        new Pen(Tinta.Quieto, 1.0) { DashStyle = DashStyle.Dot },
    ];

    List<List<(DateTimeOffset t, double queda)>> _series = [];

    public void Poner(IEnumerable<string> proveedores, IReadOnlyList<Historial.Punto> puntos)
    {
        var desde = DateTimeOffset.Now.AddHours(-24);
        _series = proveedores.Take(Plumas.Length).Select(id => puntos
                .Where(p => p.Clase == "uso" && p.Proveedor == id && p.Corta is not null && p.Cuando >= desde)
                .OrderBy(p => p.T)
                .Select(p => (p.Cuando, 100 - p.Corta!.Value))
                .ToList())
            .ToList();
        ToolTip.SetTip(this, "Lo que quedaba en las últimas 24 h");
        InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        var w = Bounds.Width; var h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        var ahora = DateTimeOffset.Now;
        var desde = ahora.AddHours(-24);
        Point P(DateTimeOffset t, double q) => new(w * (t - desde).TotalMinutes / 1440, h - 2 - (h - 4) * q / 100);
        for (var i = 0; i < _series.Count; i++)
        {
            var s = _series[i];
            if (s.Count == 0) continue;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(P(s[0].t, s[0].queda), false);
                foreach (var (t, q) in s.Skip(1)) c.LineTo(P(t, q));
                c.LineTo(P(ahora, s[^1].queda));
                c.EndFigure(false);
            }
            dc.DrawGeometry(null, Plumas[i], g);
        }
    }
}
