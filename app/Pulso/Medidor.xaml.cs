using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>Franja: como Compacta (nombre, cifra y barra en poco alto), para la franja acoplada.</summary>
public enum Disposicion { Fila, Columna, Chip, Compacta, Franja }

/// <summary>
/// Los numeros de un proveedor: cifra con su etiqueta («queda» o «usado»), barra de la ventana
/// corta con la marca de ritmo, barra fina de la semana, cuenta atras y avisos.
/// Rojo solo cuando queda 30 % o menos, sea cual sea la medida elegida.
/// </summary>
public partial class Medidor : UserControl
{
    static readonly Brush Claro = Congelar(new LinearGradientBrush(Color.FromRgb(0xCF, 0xCF, 0xCF), Color.FromRgb(0xF5, 0xF5, 0xF5), 0));
    static readonly Brush Rojo = Congelar(new LinearGradientBrush(Color.FromRgb(0xC4, 0x12, 0x30), Color.FromRgb(0xD8, 0x20, 0x3C), 0));
    static readonly Brush Gris = Congelar(new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8)));
    static readonly Brush PuntoVivo = Congelar(new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED)));
    static readonly Brush PuntoQuieto = Congelar(new SolidColorBrush(Color.FromRgb(0x6F, 0x6F, 0x6F)));
    static readonly Brush ColorError = Congelar(new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)));
    static Brush Congelar(Brush b) { b.Freeze(); return b; }

    Lectura? _lectura;
    TimeSpan _ventana = TimeSpan.FromHours(5);
    Medida _medida = Medida.Queda;
    Disposicion _disp = Disposicion.Fila;

    public Medidor() => InitializeComponent();

    public Disposicion Disposicion
    {
        get => _disp;
        set
        {
            _disp = value;
            var columna = value == Disposicion.Columna;
            CabFila.Visibility = columna ? Visibility.Collapsed : Visibility.Visible;
            CabColumna.Visibility = columna ? Visibility.Visible : Visibility.Collapsed;
            var compacta = value is Disposicion.Compacta or Disposicion.Franja;
            FilaSemana.Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
            Detalle.Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
            Porcentaje.FontSize = value switch { Disposicion.Chip => 18, Disposicion.Compacta or Disposicion.Franja => 15, _ => 20 };
            Nombre.FontSize = compacta ? 12 : 13;
            Detalle.TextAlignment = Aviso.TextAlignment = columna ? TextAlignment.Center : TextAlignment.Left;
            Detalle.TextWrapping = columna ? TextWrapping.Wrap : TextWrapping.NoWrap;
        }
    }

    int _umbral = 30;

    DateTimeOffset? _agotara;

    public void Mostrar(Lectura lectura, TimeSpan ventanaCorta, Medida medida, string? nombreCorto = null, int umbral = 30, DateTimeOffset? agotara = null)
    {
        _umbral = umbral;
        _agotara = agotara;
        _lectura = lectura;
        _ventana = ventanaCorta;
        _medida = medida;
        Nombre.Text = NombreC.Text = nombreCorto ?? lectura.Nombre;
        Etiqueta.Text = EtiquetaC.Text = medida == Medida.Queda ? "queda" : "usado";
        Refrescar();
    }

    /// <summary>Recalcula textos y barras (las cuentas atras cambian con el reloj).</summary>
    public void Refrescar()
    {
        if (_lectura is null) return;
        var ancho = Math.Max(0, Barra.Parent is FrameworkElement f ? f.ActualWidth : ActualWidth);
        var ahora = DateTimeOffset.Now;
        var uso = _lectura.Uso;
        if (uso is null)
        {
            Porcentaje.Text = PorcentajeC.Text = "–";
            Barra.Width = BarraSem.Width = 0;
            Ritmo.Visibility = Visibility.Collapsed;
            Detalle.Text = _lectura.Mensaje ?? "Sin datos todavía";
            // En la franja no cabe una linea mas: el motivo va en el globo de ayuda.
            Detalle.Visibility = _disp == Disposicion.Franja ? Visibility.Collapsed : Visibility.Visible;
            Detalle.TextWrapping = TextWrapping.Wrap;
            ToolTip = $"{_lectura.Nombre}: {Detalle.Text}";
            Aviso.Visibility = Visibility.Collapsed;
            Punto.Fill = PuntoC.Fill = _lectura.Estado == EstadoLectura.Error ? ColorError : PuntoQuieto;
            return;
        }
        if (_disp is Disposicion.Compacta or Disposicion.Franja) Detalle.Visibility = Visibility.Collapsed;
        var q = Queda.De(uso, ahora);
        double? valor = q.Corta is { } qc ? Medidas.Valor(_medida, qc) : null;
        double? valorSem = q.Larga is { } ql ? Medidas.Valor(_medida, ql) : null;
        Porcentaje.Text = PorcentajeC.Text = valor is null ? "–" : $"{Math.Round(valor.Value)}%";
        Barra.Width = ancho * (valor ?? 0) / 100;
        Barra.Background = q.Corta <= _umbral ? Rojo : Claro;
        BarraSem.Width = ancho * (valorSem ?? 0) / 100;
        BarraSem.Background = q.Larga <= _umbral ? Rojo : Gris;

        if (Animos.Ritmo(uso.Corta, _ventana, ahora) is { } r)
        {
            // Donde estaria la barra con un gasto uniforme.
            var donde = _medida == Medida.Queda ? 100 - r : r;
            Ritmo.Visibility = Visibility.Visible;
            Ritmo.Margin = new Thickness(Math.Max(0, ancho * donde / 100 - 1.5), -1, 0, -1);
        }
        else Ritmo.Visibility = Visibility.Collapsed;

        var partes = new System.Collections.Generic.List<string>();
        if (q.Vuelve is { } rr && rr > ahora) partes.Add($"{(q.Corta is <= 0 ? "vuelve" : "renueva")} en {Falta(rr - ahora)}");
        if (valorSem is not null) partes.Add($"sem. {Math.Round(valorSem.Value)}%");
        Detalle.Text = string.Join(_disp == Disposicion.Columna ? "\n" : "  ·  ", partes);

        var compacta = _disp is Disposicion.Compacta or Disposicion.Franja;
        if (_lectura.Estado == EstadoLectura.Error)
        {
            Aviso.Text = $"⚠ {_lectura.Mensaje}";
            Aviso.Foreground = ColorError;
            Aviso.Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
            Punto.Fill = PuntoC.Fill = ColorError;
        }
        else if (ahora - uso.Leido > TimeSpan.FromMinutes(10))
        {
            // Dato viejo: no es un error, va en gris.
            Aviso.Text = $"dato de hace {Falta(ahora - uso.Leido)} ({uso.Fuente})";
            Aviso.Foreground = Gris;
            Aviso.Visibility = compacta ? Visibility.Collapsed : Visibility.Visible;
            Punto.Fill = PuntoC.Fill = PuntoQuieto;
        }
        else if (_agotara is { } ag && !compacta)
        {
            // Proyeccion: a este ritmo se agota antes de renovarse.
            Aviso.Text = $"a este ritmo, sin margen a las {ag.ToLocalTime():HH:mm}";
            Aviso.Foreground = ColorError;
            Aviso.Visibility = Visibility.Visible;
            Punto.Fill = PuntoC.Fill = PuntoVivo;
        }
        else
        {
            Aviso.Visibility = Visibility.Collapsed;
            Punto.Fill = PuntoC.Fill = PuntoVivo;
        }
        ToolTip = $"{_lectura.Nombre}: leído {uso.Leido.ToLocalTime():HH:mm} ({uso.Fuente})"
                  + (uso.Plan is { } p ? $" · plan {p}" : "")
                  + (q.Corta is { } c1 ? $"\nQueda {Math.Round(c1)} % · usado {Math.Round(100 - c1)} % (5 h)" : "")
                  + (uso.Larga?.Reinicia is { } rs ? $"\nSemana: se renueva {rs.ToLocalTime():ddd d MMM, HH:mm}" : "");
    }

    public static string Falta(TimeSpan d) => Textos.Falta(d);

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (info.WidthChanged) Refrescar();
    }
}
