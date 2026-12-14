using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Minigrafica de lo que quedaba en las ultimas 24 h (ventana corta), una linea por proveedor:
/// el primero en claro y continuo, el segundo en gris discontinuo (nunca colores de estado). Se
/// dibuja una vez por cambio, no se anima.
/// </summary>
public sealed class Tendencia : FrameworkElement
{
    static readonly Pen[] Plumas =
    [
        Congelar(new Pen(new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xED)), 1.5) { LineJoin = PenLineJoin.Round }),
        Congelar(new Pen(new SolidColorBrush(Color.FromRgb(0xA8, 0xA8, 0xA8)), 1.2) { DashStyle = new DashStyle([3, 2], 0), LineJoin = PenLineJoin.Round }),
        Congelar(new Pen(new SolidColorBrush(Color.FromRgb(0x6F, 0x6F, 0x6F)), 1.0) { DashStyle = DashStyles.Dot }),
    ];
    static Pen Congelar(Pen p) { p.Freeze(); return p; }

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
        ToolTip = "Lo que quedaba en las últimas 24 h";
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var w = ActualWidth; var h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        var ahora = DateTimeOffset.Now;
        var desde = ahora.AddHours(-24);
        for (var i = 0; i < _series.Count; i++)
        {
            var s = _series[i];
            if (s.Count == 0) continue;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                Point P(DateTimeOffset t, double q) => new(w * (t - desde).TotalMinutes / 1440, h - 2 - (h - 4) * q / 100);
                c.BeginFigure(P(s[0].t, s[0].queda), false, false);
                foreach (var (t, q) in s.Skip(1)) c.LineTo(P(t, q), true, true);
                c.LineTo(P(ahora, s[^1].queda), true, true); // hasta ahora con el ultimo valor
            }
            g.Freeze();
            dc.DrawGeometry(null, Plumas[i], g);
        }
    }
}
