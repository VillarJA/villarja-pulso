using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Un personaje: sus sprites (PNG sin ojos, renderizados en Blender por arte/blender/sprites.py) y
/// donde van los ojos en cada uno. Los ojos los dibuja el widget.
/// </summary>
public sealed class Personaje
{
    public static readonly string[] Todos = ["gota", "pulso", "bit"];

    public static string Titulo(string id) => id switch
    {
        "gota" => "Gota",
        "pulso" => "Pulso",
        "bit" => "Bit",
        _ => id,
    };

    public sealed record Ojos(double X1, double Y1, double X2, double Y2, double Alto);

    readonly Dictionary<string, Ojos> _ojos = new();
    readonly Dictionary<string, BitmapImage> _cache = new();
    public string Id { get; }

    Personaje(string id) => Id = id;

    static readonly Dictionary<string, Personaje> Cargados = new();

    /// <summary>Un personaje se carga una vez y se comparte (dos servicios con la Gota usan las mismas imagenes).</summary>
    public static Personaje Cargar(string id)
    {
        if (Array.IndexOf(Todos, id) < 0) id = "gota";
        if (Cargados.TryGetValue(id, out var ya)) return ya;
        return Cargados[id] = Leer(id);
    }

    static Personaje Leer(string id)
    {
        var p = new Personaje(id);
        using var s = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"Pulso.Assets.personajes.{id}.personaje.json")
            ?? throw new FileNotFoundException($"personaje.json de {id}");
        using var doc = JsonDocument.Parse(s);
        foreach (var sp in doc.RootElement.GetProperty("sprites").EnumerateObject())
        {
            var o = sp.Value.GetProperty("ojos");
            p._ojos[sp.Name] = new Ojos(
                o[0].GetProperty("x").GetDouble(), o[0].GetProperty("y").GetDouble(),
                o[1].GetProperty("x").GetDouble(), o[1].GetProperty("y").GetDouble(),
                sp.Value.GetProperty("alto").GetDouble());
        }
        return p;
    }

    /// <summary>Que sprite toca para un uso (0-100) y un animo.</summary>
    public string Clave(double usado, Animo animo)
    {
        if (Id == "gota")
        {
            var queda = (int)Math.Round((100 - Math.Clamp(usado, 0, 100)) / 10.0) * 10;
            // Mientras quede algo, que se vea algo de energia.
            if (queda == 0 && usado < 100) queda = 10;
            return $"nivel-{queda:000}";
        }
        return Animos.Clave(animo);
    }

    public Ojos OjosDe(string clave) => _ojos[clave];

    public BitmapImage Imagen(string clave)
    {
        if (_cache.TryGetValue(clave, out var b)) return b;
        b = new BitmapImage();
        b.BeginInit();
        b.UriSource = new Uri($"pack://application:,,,/Assets/personajes/{Id}/{clave}.png");
        b.CacheOption = BitmapCacheOption.OnLoad;
        // Se ven a 72-124 px (hasta ~190 px reales con escalado al 150 %): decodificar a 256 en vez de
        // 384 reduce a menos de la mitad la memoria de cada sprite (21 sprites en total).
        b.DecodePixelWidth = 256;
        b.EndInit();
        b.Freeze();
        _cache[clave] = b;
        return b;
    }
}
