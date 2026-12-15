using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Un personaje del widget. Tres clases:
/// - <see cref="PersonajeSprite"/>: PNG sin ojos renderizados en Blender (arte/blender/sprites.py) y
///   ojos en vector encima (Gota, Pulso, Bit, Vela, Reloj de arena).
/// - <see cref="PersonajeClawd"/>: Clawd, la mascota de Claude Code, dibujado en pixeles en codigo.
/// - <see cref="PersonajeCodex"/>: las mascotas oficiales de Codex, leidas de su hoja de sprites.
/// Clawd y las de Codex son marcas de Anthropic y OpenAI, fuera de la licencia MIT (NOTICE.md).
/// </summary>
public abstract class Personaje
{
    public sealed record Ficha(string Id, string Titulo, string Grupo);
    public sealed record Ojos(double X1, double Y1, double X2, double Y2, double Alto);

    public static readonly Ficha[] Catalogo =
    [
        new("gota", "Gota", "Villar JA"),
        new("vela", "Vela", "Villar JA"),
        new("reloj", "Reloj de arena", "Villar JA"),
        new("luciernaga", "Luciérnaga", "Villar JA"),
        new("pulso", "Pulso", "Villar JA"),
        new("bit", "Bit", "Villar JA"),
        new("clawd", "Clawd", "Claude"),
        .. PersonajeCodex.Mascotas.Select(m => new Ficha($"codex-{m.Id}", m.Titulo, "Codex")),
    ];

    public static string[] Todos => Catalogo.Select(f => f.Id).ToArray();
    public static string Titulo(string id) => Catalogo.FirstOrDefault(f => f.Id == id)?.Titulo ?? id;

    public string Id { get; }
    protected Personaje(string id) => Id = id;

    /// <summary>Los ojos van en la imagen (Clawd, Codex): el widget no dibuja los suyos.</summary>
    public virtual bool OjosPropios => false;
    public abstract string Clave(double usado, Animo animo);
    public abstract ImageSource Imagen(string clave);
    public virtual Ojos? OjosDe(string clave) => null;
    /// <summary>Imagen con los ojos cerrados, para parpadear (personajes con ojos propios).</summary>
    public virtual ImageSource? Parpadeo(string clave) => null;
    /// <summary>Fotogramas de un gesto: «trabajando» (en bucle mientras gasta), «reposo» (una vez, en vez de parpadear) o «salto» (al volver).</summary>
    public virtual IReadOnlyList<ImageSource>? Gesto(string gesto, string clave) => null;

    static readonly Dictionary<string, Personaje> Cargados = new();

    /// <summary>
    /// Un personaje se carga una vez y se comparte. Si es una mascota de Codex que aun no esta en
    /// este equipo, se descarga en segundo plano y mientras tanto se usa la Gota.
    /// </summary>
    public static Personaje Cargar(string id)
    {
        if (Cargados.TryGetValue(id, out var ya)) return ya;
        Personaje? p = id switch
        {
            "gota" or "vela" or "reloj" or "luciernaga" or "pulso" or "bit" => PersonajeSprite.Leer(id),
            "clawd" => new PersonajeClawd(),
            _ when id.StartsWith("codex-") => PersonajeCodex.Abrir(id),
            _ => null,
        };
        // Mascota de Codex aun descargandose (o id desconocido): la Gota, sin guardarla con ese id.
        if (p is null) return Cargar("gota");
        return Cargados[id] = p;
    }

    /// <summary>Se avisa cuando termina de descargarse una mascota (para volver a pintar).</summary>
    public static event Action? Listo;
    internal static void AvisarListo(string id) { Cargados.Remove(id); Listo?.Invoke(); }

    /// <summary>De lo que queda (0-100) a un nivel de 10 en 10; mientras quede algo, al menos 10.</summary>
    protected static int Nivel(double usado)
    {
        var queda = (int)Math.Round((100 - Math.Clamp(usado, 0, 100)) / 10.0) * 10;
        return queda == 0 && usado < 100 ? 10 : queda;
    }
}

/// <summary>PNG de Blender sin ojos + donde van los ojos (personaje.json).</summary>
public sealed class PersonajeSprite : Personaje
{
    readonly Dictionary<string, Ojos> _ojos = new();
    readonly Dictionary<string, BitmapImage> _cache = new();
    readonly bool _porNivel;

    PersonajeSprite(string id) : base(id) => _porNivel = id is "gota" or "vela" or "reloj" or "luciernaga";

    internal static PersonajeSprite Leer(string id)
    {
        var p = new PersonajeSprite(id);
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

    /// <summary>Gota, Vela y Reloj: un sprite por nivel (lo que queda). Pulso y Bit: uno por animo.</summary>
    public override string Clave(double usado, Animo animo) => _porNivel ? $"nivel-{Nivel(usado):000}" : Animos.Clave(animo);

    public override Ojos? OjosDe(string clave) => _ojos[clave];

    public override ImageSource Imagen(string clave)
    {
        if (_cache.TryGetValue(clave, out var b)) return b;
        b = new BitmapImage();
        b.BeginInit();
        b.UriSource = new Uri($"pack://application:,,,/Assets/personajes/{Id}/{clave}.png");
        b.CacheOption = BitmapCacheOption.OnLoad;
        // Se ven a 72-124 px (hasta ~190 px reales al 150 %): decodificar a 256 y no a 384.
        b.DecodePixelWidth = 256;
        b.EndInit();
        b.Freeze();
        _cache[clave] = b;
        return b;
    }
}
