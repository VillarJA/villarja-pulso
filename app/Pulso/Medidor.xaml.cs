using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Una fila del panel: proveedor, lo que QUEDA de la ventana corta (cifra y barra gruesa, que se
/// vacia como la Gota) y de la semana (barra fina). Rojo solo cuando queda 30 % o menos.
/// La marca oscura es el ritmo uniforme: si la barra queda por debajo, se gasta mas rapido de lo
/// que dura la ventana.
/// </summary>
public partial class Medidor : UserControl
{
    static readonly Brush Claro = Congelar(new LinearGradientBrush(Color.FromRgb(0xCF, 0xCF, 0xCF), Color.FromRgb(0xF5, 0xF5, 0xF5), 0));
    static readonly Brush Rojo = Congelar(new LinearGradientBrush(Color.FromRgb(0xC4, 0x12, 0x30), Color.FromRgb(0xD8, 0x20, 0x3C), 0));
    static readonly Brush Gris = Congelar(new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8)));
    static readonly Brush PuntoVivo = Congelar(new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED)));
    static readonly Brush PuntoQuieto = Congelar(new SolidColorBrush(Color.FromRgb(0x6F, 0x6F, 0x6F)));
    static readonly Brush PuntoAviso = Congelar(new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)));
    static Brush Congelar(Brush b) { b.Freeze(); return b; }

    Lectura? _lectura;
    TimeSpan _ventana = TimeSpan.FromHours(5);

    public Medidor() => InitializeComponent();

    /// <summary>Vista compacta: solo nombre, cifra y barra (sin semana ni textos).</summary>
    public bool Compacto
    {
        set
        {
            var v = value ? Visibility.Collapsed : Visibility.Visible;
            FilaSemana.Visibility = Detalle.Visibility = v;
            if (value) Aviso.Visibility = Visibility.Collapsed;
            _compacto = value;
        }
    }
    bool _compacto;

    public void Mostrar(Lectura lectura, TimeSpan ventanaCorta)
    {
        _lectura = lectura;
        _ventana = ventanaCorta;
        Nombre.Text = lectura.Nombre;
        Refrescar();
    }

    /// <summary>Recalcula textos y barras (las cuentas atras cambian con el reloj).</summary>
    public void Refrescar()
    {
        if (_lectura is null) return;
        var ancho = Math.Max(0, ActualWidth);
        var ahora = DateTimeOffset.Now;
        var uso = _lectura.Uso;
        if (uso is null)
        {
            Porcentaje.Text = "–";
            Barra.Width = BarraSem.Width = 0;
            Ritmo.Visibility = Visibility.Collapsed;
            Detalle.Text = _lectura.Mensaje ?? "Sin datos todavía";
            Aviso.Visibility = Visibility.Collapsed;
            Punto.Fill = PuntoQuieto;
            return;
        }
        var q = Queda.De(uso, ahora);
        Porcentaje.Text = q.Corta is null ? "–" : $"{Math.Round(q.Corta.Value)}%";
        Barra.Width = ancho * (q.Corta ?? 0) / 100;
        Barra.Background = q.Corta is <= 30 ? Rojo : Claro;
        BarraSem.Width = ancho * (q.Larga ?? 0) / 100;
        BarraSem.Background = q.Larga is <= 30 ? Rojo : Gris;

        if (Animos.Ritmo(uso.Corta, _ventana, ahora) is { } r)
        {
            // La marca en lo que deberia quedar con un gasto uniforme.
            Ritmo.Visibility = Visibility.Visible;
            Ritmo.Margin = new Thickness(Math.Max(0, ancho * (100 - r) / 100 - 1), 0, 0, 0);
        }
        else Ritmo.Visibility = Visibility.Collapsed;

        var partes = new System.Collections.Generic.List<string>();
        if (q.Vuelve is { } rr && rr > ahora) partes.Add($"{(q.Corta is <= 0 ? "vuelve" : "renueva")} en {Falta(rr - ahora)}");
        if (q.Larga is not null) partes.Add($"sem. {Math.Round(q.Larga.Value)}%");
        Detalle.Text = string.Join("  ·  ", partes);

        if (_compacto) Aviso.Visibility = Visibility.Collapsed;
        else if (_lectura.Estado == EstadoLectura.Error)
        {
            Aviso.Text = $"⚠ {_lectura.Mensaje}";
            Aviso.Visibility = Visibility.Visible;
            Punto.Fill = PuntoAviso;
        }
        else if (ahora - uso.Leido > TimeSpan.FromMinutes(10))
        {
            Aviso.Text = $"dato de hace {Falta(ahora - uso.Leido)} ({uso.Fuente})";
            Aviso.Visibility = Visibility.Visible;
            Punto.Fill = PuntoQuieto;
        }
        else
        {
            Aviso.Visibility = Visibility.Collapsed;
            Punto.Fill = PuntoVivo;
        }
        ToolTip = $"{_lectura.Nombre}: leído {uso.Leido.ToLocalTime():HH:mm} ({uso.Fuente})"
                  + (uso.Plan is { } p ? $" · plan {p}" : "")
                  + (uso.Larga?.Reinicia is { } rs ? $"\nSemana: se renueva {rs.ToLocalTime():ddd d MMM, HH:mm}" : "");
    }

    public static string Falta(TimeSpan d)
    {
        if (d.TotalMinutes < 1) return "<1 min";
        if (d.TotalHours < 1) return $"{(int)d.TotalMinutes} min";
        if (d.TotalDays < 1) return $"{(int)d.TotalHours} h {d.Minutes:00} min";
        return $"{(int)d.TotalDays} d {d.Hours} h";
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (info.WidthChanged) Refrescar();
    }
}
