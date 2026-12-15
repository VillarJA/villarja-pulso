using System.Reflection;
using System.Text.Json;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>
/// Un personaje del widget (igual que en la WPF, app/Pulso/Personaje.cs):
/// - <see cref="PersonajeSprite"/>: PNG de Blender sin ojos + ojos en vector (Gota, Vela, Reloj, Pulso, Bit).
/// - <see cref="PersonajeClawd"/>: Clawd en pixeles, pintado en un mapa de bits de 21x21.
/// - <see cref="PersonajeCodex"/>: las mascotas de Codex, recortadas de su hoja de sprites.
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

    public string Id { get; }
    protected Personaje(string id) => Id = id;

    public virtual bool OjosPropios => false;
    /// <summary>Pixeles nitidos al escalar (Clawd).</summary>
    public virtual bool Pixelado => false;
    public abstract string Clave(double usado, Animo animo);
    public abstract IImage Imagen(string clave);
    public virtual Ojos? OjosDe(string clave) => null;
    public virtual IImage? Parpadeo(string clave) => null;
    public virtual IReadOnlyList<IImage>? Gesto(string gesto, string clave) => null;

    static readonly Dictionary<string, Personaje> Cargados = new();

    /// <summary>Se carga una vez y se comparte; una mascota de Codex que falta se descarga y mientras tanto, la Gota.</summary>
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
        if (p is null) return Cargar("gota");
        return Cargados[id] = p;
    }

    public static event Action? Listo;
    internal static void AvisarListo(string id) { Cargados.Remove(id); Listo?.Invoke(); }

    /// <summary>De lo que queda (0-100) a un nivel de 10 en 10; mientras quede algo, al menos 10.</summary>
    protected static int Nivel(double usado)
    {
        var queda = (int)Math.Round((100 - Math.Clamp(usado, 0, 100)) / 10.0) * 10;
        return queda == 0 && usado < 100 ? 10 : queda;
    }
}

public sealed class PersonajeSprite : Personaje
{
    readonly Dictionary<string, Ojos> _ojos = new();
    readonly Dictionary<string, Bitmap> _cache = new();
    readonly bool _porNivel;

    PersonajeSprite(string id) : base(id) => _porNivel = id is "gota" or "vela" or "reloj" or "luciernaga";

    internal static PersonajeSprite Leer(string id)
    {
        var p = new PersonajeSprite(id);
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Pulso.Assets.personajes.{id}.personaje.json")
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

    public override string Clave(double usado, Animo animo) => _porNivel ? $"nivel-{Nivel(usado):000}" : Animos.Clave(animo);
    public override Ojos? OjosDe(string clave) => _ojos[clave];

    public override IImage Imagen(string clave)
    {
        if (_cache.TryGetValue(clave, out var b)) return b;
        using var s = AssetLoader.Open(new Uri($"avares://Pulso.Avalonia/Assets/personajes/{Id}/{clave}.png"));
        // Se ven a 72-124 px (hasta ~190 px reales al 150 %): decodificar a 256 y no a 384.
        return _cache[clave] = Bitmap.DecodeToWidth(s, 256, BitmapInterpolationMode.HighQuality);
    }
}

/// <summary>Clawd en pixeles (forma y colores del dibujo de Claude Code), en un mapa de bits de 21x21.</summary>
public sealed class PersonajeClawd : Personaje
{
    const uint Cuerpo = 0xFFD77757, Vacio = 0xFF6B3F33, OjoC = 0xFF141414;
    readonly Dictionary<string, IImage> _cache = new();

    public PersonajeClawd() : base("clawd") { }
    public override bool OjosPropios => true;
    public override bool Pixelado => true;

    public override string Clave(double usado, Animo animo)
    {
        var queda = 100 - Math.Clamp(usado, 0, 100);
        var filas = queda <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(queda / 100 * 8));
        return $"{filas}-{Animos.Clave(animo)}";
    }

    public override IImage Imagen(string clave) => Dibujo(clave, ojos: true, brazosArriba: false);
    public override IImage? Parpadeo(string clave) => Dibujo(clave, ojos: false, brazosArriba: false);
    public override IReadOnlyList<IImage>? Gesto(string gesto, string clave) => gesto == "trabajando"
        ? [Dibujo(clave, ojos: true, brazosArriba: false), Dibujo(clave, ojos: true, brazosArriba: true)]
        : null;

    IImage Dibujo(string clave, bool ojos, bool brazosArriba)
    {
        var k = $"{clave}|{ojos}|{brazosArriba}";
        if (_cache.TryGetValue(k, out var hecho)) return hecho;
        var partes = clave.Split('-');
        var filas = int.Parse(partes[0]);
        var animo = Enum.Parse<Animo>(partes[1], ignoreCase: true);
        var patas = animo switch { Animo.Cansado => 1, Animo.Agotado or Animo.Dormido => 0, _ => 2 };
        const int ox = 2, lado = 21;
        var oy = 20 - 8 - patas;
        var px = new uint[lado * lado];
        uint Fila(int y) => y >= oy + 8 - filas ? Cuerpo : Vacio;
        void P(int x, int y, int w, int h, uint c)
        {
            for (var j = y; j < y + h; j++)
                for (var i = x; i < x + w; i++)
                    if (i is >= 0 and < lado && j is >= 0 and < lado) px[j * lado + i] = c;
        }
        for (var y = oy; y < oy + 8; y++) P(ox + 2, y, 13, 1, Fila(y));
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
                case Animo.Fresco: P(ox + 5, oy + 2, 1, 2, OjoC); P(ox + 11, oy + 2, 1, 2, OjoC); break;
                case Animo.Concentrado: P(ox + 5, oy + 3, 1, 1, OjoC); P(ox + 11, oy + 3, 1, 1, OjoC); break;
                case Animo.Cansado: P(ox + 5, oy + 3, 2, 1, OjoC); P(ox + 10, oy + 3, 2, 1, OjoC); break;
                default: P(ox + 4, oy + 4, 2, 1, OjoC); P(ox + 11, oy + 4, 2, 1, OjoC); break;
            }
        }
        var bmp = new WriteableBitmap(new PixelSize(lado, lado), new Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var l = bmp.Lock())
        {
            var fila = System.Runtime.InteropServices.MemoryMarshal.Cast<uint, int>(px).ToArray();
            for (var j = 0; j < lado; j++)
                System.Runtime.InteropServices.Marshal.Copy(fila, j * lado, l.Address + j * l.RowBytes, lado);
        }
        return _cache[k] = bmp;
    }
}

/// <summary>
/// Mascotas de Codex: hoja v1 de 1536x1872 (celdas de 192x208, 8 columnas) descargada la primera
/// vez del mismo sitio que Codex; decodificada al 75 % (celdas de 144x156).
/// </summary>
public sealed class PersonajeCodex : Personaje
{
    public sealed record Mascota(string Id, string Titulo);

    public static readonly Mascota[] Mascotas =
    [
        new("codex", "Codex"), new("dewey", "Dewey"), new("fireball", "Fireball"), new("rocky", "Rocky"),
        new("seedy", "Seedy"), new("stacky", "Stacky"), new("bsod", "BSOD"), new("null-signal", "Null Signal"),
    ];

    const string Origen = "https://persistent.oaistatic.com/codex/pets/v1";
    const long TopeBytes = 8 * 1024 * 1024;
    static readonly int[] FotogramasPorFila = [6, 8, 8, 4, 5, 8, 6, 6, 6];
    const int Ancho = 1152, Celda = 144, AltoCelda = 156;
    static readonly HashSet<string> Bajando = [];
    // Hojas que salieron dañadas en esta sesion: se borran y se bajan una vez mas, no en bucle.
    static readonly HashSet<string> Rebajadas = [];

    readonly Bitmap _hoja;
    readonly Dictionary<(int, int), IImage> _cache = new();

    PersonajeCodex(string id, Bitmap hoja) : base(id) => _hoja = hoja;

    public static string Carpeta => Path.Combine(Rutas.Datos, "mascotas");
    static string Archivo(string nombre) => Path.Combine(Carpeta, $"{nombre}-spritesheet-v4.webp");

    internal static PersonajeCodex? Abrir(string id)
    {
        var nombre = id.Replace("codex-", "");
        if (Mascotas.All(m => m.Id != nombre)) return null;
        var ruta = Archivo(nombre);
        if (!File.Exists(ruta)) { lock (Bajando) if (Rebajadas.Contains(nombre) && !Bajando.Contains(nombre)) return null; _ = Descargar(nombre, id); return null; }
        try
        {
            using var s = File.OpenRead(ruta);
            return new PersonajeCodex(id, Bitmap.DecodeToWidth(s, Ancho, BitmapInterpolationMode.HighQuality));
        }
        catch (Exception e)
        {
            // Hoja dañada: se borra y se baja otra vez (una sola vez por sesion; revision de Codex, B5).
            Registro.Escribir("mascota", $"{nombre}: {e.Message}");
            lock (Bajando) if (!Rebajadas.Add(nombre)) return null;
            try { File.Delete(ruta); }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { Registro.Escribir("mascota", $"{nombre}: {x.Message}"); return null; }
            _ = Descargar(nombre, id);
            return null;
        }
    }

    static async Task Descargar(string nombre, string id)
    {
        lock (Bajando) if (!Bajando.Add(nombre)) return;
        try
        {
            Directory.CreateDirectory(Carpeta);
            // Plazo para toda la descarga, cuerpo incluido: el Timeout de HttpClient acaba con las
            // cabeceras (ResponseHeadersRead). Revision de Codex, A3.
            using var plazo = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("villarja-pulso");
            // Tope de tamaño y firma RIFF/WEBP antes de guardar (docs/seguridad/auditoria.md, hallazgo 4).
            using var resp = await http.GetAsync($"{Origen}/{nombre}-spritesheet-v4.webp", HttpCompletionOption.ResponseHeadersRead, plazo.Token);
            resp.EnsureSuccessStatusCode();
            if (resp.Content.Headers.ContentLength > TopeBytes) throw new InvalidDataException("hoja demasiado grande");
            await using var flujo = await resp.Content.ReadAsStreamAsync(plazo.Token);
            using var memoria = new MemoryStream();
            var bufer = new byte[81920];
            int leidos;
            while ((leidos = await flujo.ReadAsync(bufer, plazo.Token)) > 0)
            {
                memoria.Write(bufer, 0, leidos);
                if (memoria.Length > TopeBytes) throw new InvalidDataException("hoja demasiado grande");
            }
            var bytes = memoria.ToArray();
            if (!EsWebp(bytes)) throw new InvalidDataException("no es una imagen WebP");
            var tmp = Archivo(nombre) + ".tmp";
            await File.WriteAllBytesAsync(tmp, bytes);
            File.Move(tmp, Archivo(nombre), overwrite: true);
            Dispatcher.UIThread.Post(() => AvisarListo(id));
        }
        catch (Exception e) { Registro.Escribir("mascota", $"No se pudo descargar {nombre}: {e.Message}"); }
        finally { lock (Bajando) Bajando.Remove(nombre); }
    }

    static bool EsWebp(byte[] b) =>
        b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';

    public override bool OjosPropios => true;

    static (int fila, int foto) Pose(Animo a) => a switch
    {
        Animo.Concentrado => (8, 0),
        Animo.Cansado => (6, 0),
        Animo.Agotado => (5, 3),
        Animo.Dormido => (0, 1),
        _ => (0, 0),
    };

    public override string Clave(double usado, Animo animo) => Animos.Clave(animo);

    public override IImage Imagen(string clave)
    {
        var (f, c) = Pose(Enum.Parse<Animo>(clave, ignoreCase: true));
        return CeldaDe(f, c);
    }

    IImage CeldaDe(int fila, int col)
    {
        if (_cache.TryGetValue((fila, col), out var i)) return i;
        return _cache[(fila, col)] = new CroppedBitmap(_hoja, new PixelRect(col * Celda, fila * AltoCelda, Celda, AltoCelda));
    }

    IReadOnlyList<IImage> Fila(int fila) => Enumerable.Range(0, FotogramasPorFila[fila]).Select(c => CeldaDe(fila, c)).ToList();

    public override IReadOnlyList<IImage>? Gesto(string gesto, string clave)
    {
        var animo = Enum.Parse<Animo>(clave, ignoreCase: true);
        return gesto switch
        {
            "trabajando" when animo != Animo.Dormido => Fila(7),
            "reposo" when animo == Animo.Dormido => null,
            "reposo" => Fila(Pose(animo).fila),
            "salto" => Fila(4),
            _ => null,
        };
    }
}
