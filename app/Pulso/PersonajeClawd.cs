using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Clawd, la mascota de Claude Code (de Anthropic), en pixeles: la forma y los colores salen del
/// dibujo de Clawd que trae Claude Code (cuerpo 13x8, ojos 1x2, bracitos, cuatro patas, #D77757).
/// Marca de Anthropic, fuera de la licencia MIT (NOTICE.md). Para «estar vivo»: el cuerpo se vacia de arriba abajo con lo que queda, los ojos
/// cambian con el animo, se agacha cuando se cansa y levanta los brazos mientras trabaja.
/// </summary>
public sealed class PersonajeClawd : Personaje
{
    static readonly Brush Cuerpo = Congelar(new SolidColorBrush(Color.FromRgb(0xD7, 0x77, 0x57)));
    static readonly Brush Vacio = Congelar(new SolidColorBrush(Color.FromRgb(0x6B, 0x3F, 0x33)));
    static readonly Brush Ojo = Congelar(new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x14)));
    static Brush Congelar(Brush b) { b.Freeze(); return b; }

    readonly Dictionary<string, ImageSource> _cache = new();

    public PersonajeClawd() : base("clawd") { }

    public override bool OjosPropios => true;

    /// <summary>Filas de cuerpo llenas (0-8) y animo.</summary>
    public override string Clave(double usado, Animo animo)
    {
        var queda = 100 - Math.Clamp(usado, 0, 100);
        var filas = queda <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(queda / 100 * 8));
        return $"{filas}-{Animos.Clave(animo)}";
    }

    public override ImageSource Imagen(string clave) => Dibujo(clave, ojos: true, brazosArriba: false);
    public override ImageSource? Parpadeo(string clave) => Dibujo(clave, ojos: false, brazosArriba: false);

    /// <summary>Mientras gasta, alterna brazos abajo y arriba (como en Claude Code).</summary>
    public override IReadOnlyList<ImageSource>? Gesto(string gesto, string clave) => gesto == "trabajando"
        ? [Dibujo(clave, ojos: true, brazosArriba: false), Dibujo(clave, ojos: true, brazosArriba: true)]
        : null;

    ImageSource Dibujo(string clave, bool ojos, bool brazosArriba)
    {
        var k = $"{clave}|{ojos}|{brazosArriba}";
        if (_cache.TryGetValue(k, out var hecho)) return hecho;
        var partes = clave.Split('-');
        var filas = int.Parse(partes[0]);
        var animo = Enum.Parse<Animo>(partes[1], ignoreCase: true);

        // Lienzo cuadrado de 21x21 pixeles; Clawd mide 17 de ancho y se apoya en la fila 19.
        var patas = animo switch { Animo.Cansado => 1, Animo.Agotado or Animo.Dormido => 0, _ => 2 };
        const int ox = 2;
        var oy = 20 - 8 - patas;
        var g = new DrawingGroup();
        using (var dc = g.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 21, 21));
            Brush Fila(int y) => y >= oy + 8 - filas ? Cuerpo : Vacio;
            void P(int x, int y, int w, int h, Brush b) => dc.DrawRectangle(b, null, new Rect(x, y, w, h));
            for (var y = oy; y < oy + 8; y++) P(ox + 2, y, 13, 1, Fila(y));
            // Bracitos: a los lados (filas 4-5) o arriba, en diagonal, mientras trabaja.
            if (brazosArriba)
            {
                P(ox, oy + 2, 2, 2, Fila(oy + 2)); P(ox + 15, oy + 2, 2, 2, Fila(oy + 2));
                P(ox - 1, oy + 1, 1, 1, Fila(oy + 1)); P(ox + 17, oy + 1, 1, 1, Fila(oy + 1));
            }
            else { P(ox, oy + 4, 2, 2, Fila(oy + 4)); P(ox + 15, oy + 4, 2, 2, Fila(oy + 4)); }
            foreach (var x in new[] { ox + 2, ox + 4, ox + 12, ox + 14 }) if (patas > 0) P(x, oy + 8, 1, patas, Cuerpo);
            if (ojos)
            {
                switch (animo)
                {
                    case Animo.Fresco:
                        P(ox + 5, oy + 2, 1, 2, Ojo); P(ox + 11, oy + 2, 1, 2, Ojo); break;
                    case Animo.Concentrado:
                        P(ox + 5, oy + 3, 1, 1, Ojo); P(ox + 11, oy + 3, 1, 1, Ojo); break;
                    case Animo.Cansado:
                        P(ox + 5, oy + 3, 2, 1, Ojo); P(ox + 10, oy + 3, 2, 1, Ojo); break;
                    default: // agotado y dormido: ojos cerrados, rayitas bajas
                        P(ox + 4, oy + 4, 2, 1, Ojo); P(ox + 11, oy + 4, 2, 1, Ojo); break;
                }
            }
        }
        g.Freeze();
        var img = new DrawingImage(g);
        img.Freeze();
        // En pixeles nitidos: el Image que lo muestra usa NearestNeighbor (Muneco).
        return _cache[k] = img;
    }
}
