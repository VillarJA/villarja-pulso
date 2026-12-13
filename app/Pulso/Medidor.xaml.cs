using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pulso;

/// <summary>Una fila del panel: servicio, % de las 5 h (barra gruesa) y de la semana (fina).</summary>
public partial class Medidor : UserControl
{
    static readonly Brush Claro = Congelar(new LinearGradientBrush(
        Color.FromRgb(0xCF, 0xCF, 0xCF), Color.FromRgb(0xF5, 0xF5, 0xF5), 0));
    static readonly Brush Rojo = Congelar(new LinearGradientBrush(
        Color.FromRgb(0x8B, 0x0A, 0x20), Color.FromRgb(0xD8, 0x20, 0x3C), 0));
    static readonly Brush PuntoVivo = Congelar(new SolidColorBrush(Color.FromRgb(0xD8, 0x20, 0x3C)));
    static readonly Brush Gris = Congelar(new SolidColorBrush(Color.FromRgb(0x7A, 0x7A, 0x7C)));
    static readonly Brush PuntoQuieto = Congelar(new SolidColorBrush(Color.FromRgb(0x5A, 0x5A, 0x5C)));

    static Brush Congelar(Brush b) { b.Freeze(); return b; }

    Uso? _uso;
    string _sinDatos = "Sin datos todavía";

    public Medidor() => InitializeComponent();

    public string Titulo { set => Nombre.Text = value; }
    public string SinDatos { set => _sinDatos = value; }

    public void Mostrar(Uso? uso)
    {
        _uso = uso;
        Refrescar();
    }

    /// <summary>Recalcula textos y barras (las cuentas atras cambian con el reloj).</summary>
    public void Refrescar()
    {
        var ancho = Math.Max(0, ActualWidth);
        if (_uso is null)
        {
            Porcentaje.Text = "–";
            Barra5.Width = BarraSem.Width = 0;
            Detalle.Text = _sinDatos;
            Punto.Fill = PuntoQuieto;
            return;
        }
        var c5 = _uso.CincoHoras?.UsadoAhora;
        var sem = _uso.Semanal?.UsadoAhora;
        Porcentaje.Text = c5 is null ? "–" : $"{Math.Round(c5.Value)}%";
        Barra5.Width = ancho * (c5 ?? 0) / 100;
        Barra5.Background = (c5 ?? 0) >= 70 ? Rojo : Claro;
        BarraSem.Width = ancho * (sem ?? 0) / 100;
        BarraSem.Background = (sem ?? 0) >= 70 ? Rojo : Gris;

        var partes = new System.Collections.Generic.List<string>();
        if (_uso.CincoHoras?.Reinicia is { } r && r > DateTimeOffset.Now) partes.Add($"renueva en {Falta(r)}");
        if (sem is not null) partes.Add($"sem. {Math.Round(sem.Value)}%");
        Detalle.Text = string.Join("  ·  ", partes);

        // Punto rojo: dato fresco (menos de 10 min). Gris: dato viejo.
        Punto.Fill = DateTimeOffset.Now - _uso.Leido < TimeSpan.FromMinutes(10) ? PuntoVivo : PuntoQuieto;
        ToolTip = $"Leído {_uso.Leido:HH:mm}" + (_uso.Plan is { } p ? $" · plan {p}" : "")
                  + (_uso.Semanal?.Reinicia is { } rs ? $"\nSemana: se reinicia {rs:ddd d MMM, HH:mm}" : "");
    }

    public static string Falta(DateTimeOffset cuando)
    {
        var d = cuando - DateTimeOffset.Now;
        if (d.TotalMinutes < 1) return "<1 min";
        if (d.TotalHours < 1) return $"{(int)d.TotalMinutes} min";
        if (d.TotalDays < 1) return $"{(int)d.TotalHours}h {d.Minutes:00}m";
        return $"{(int)d.TotalDays}d {d.Hours}h";
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (info.WidthChanged) Refrescar();
    }
}
