using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Las mascotas oficiales de Codex (de OpenAI). No se copian al repo: Pulso descarga la hoja de
/// sprites del mismo sitio que Codex (persistent.oaistatic.com/codex/pets/v1) la primera vez que se
/// elige, a la carpeta de datos de Pulso (mascotas). Marca de OpenAI, fuera de la licencia MIT (NOTICE.md).
/// Hoja v1: 1536x1872, celdas de 192x208, 8 columnas; filas: 0 reposo (6), 3 saludo (4), 4 salto (5),
/// 5 fallo (8), 6 esperando (6), 7 trabajando (6), 8 revisando (6).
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
    static readonly int[] FotogramasPorFila = [6, 8, 8, 4, 5, 8, 6, 6, 6];
    // Decodificada al 75 %: celdas de 144x156 (6,5 MB en memoria en vez de 11,5).
    const int Ancho = 1152, Celda = 144, AltoCelda = 156;
    static readonly HashSet<string> Bajando = [];
    // Hojas que salieron dañadas en esta sesion: se borran y se bajan una vez mas, no en bucle.
    static readonly HashSet<string> Rebajadas = [];

    readonly BitmapSource _hoja;
    readonly Dictionary<(int, int), ImageSource> _cache = new();

    PersonajeCodex(string id, BitmapSource hoja) : base(id) => _hoja = hoja;

    public static string Carpeta => Path.Combine(Rutas.Datos, "mascotas");
    static string Archivo(string nombre) => Path.Combine(Carpeta, $"{nombre}-spritesheet-v4.webp");
    public static bool Disponible(string id) => File.Exists(Archivo(id.Replace("codex-", "")));

    /// <summary>La mascota si ya esta en el equipo; si no, empieza a descargarla y devuelve null.</summary>
    internal static PersonajeCodex? Abrir(string id)
    {
        var nombre = id.Replace("codex-", "");
        if (Mascotas.All(m => m.Id != nombre)) return null;
        var ruta = Archivo(nombre);
        if (!File.Exists(ruta)) { lock (Bajando) if (Rebajadas.Contains(nombre) && !Bajando.Contains(nombre)) return null; _ = Descargar(nombre, id); return null; }
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.UriSource = new Uri(ruta);
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.DecodePixelWidth = Ancho;
            b.EndInit();
            b.Freeze();
            return new PersonajeCodex(id, b);
        }
        catch (Exception e) when (e is IOException or NotSupportedException or FileFormatException)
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
            using var plazo = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(60));
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("villarja-pulso");
            // Tope de tamano y firma RIFF/WEBP antes de guardar: el decodificador de imagenes no
            // recibe nada que no parezca una hoja (las reales pesan 0,5-1 MB).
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
            Application.Current?.Dispatcher.BeginInvoke(() => AvisarListo(id));
        }
        catch (Exception e) { Registro.Escribir("mascota", $"No se pudo descargar {nombre}: {e.Message}"); }
        finally { lock (Bajando) Bajando.Remove(nombre); }
    }

    const long TopeBytes = 8 * 1024 * 1024;

    static bool EsWebp(byte[] b) =>
        b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';

    public override bool OjosPropios => true;

    // fresco → reposo, concentrado → revisando, cansado → esperando, agotado → fallo, dormido → reposo con ojos cerrados.
    static (int fila, int foto) Pose(Animo a) => a switch
    {
        Animo.Concentrado => (8, 0),
        Animo.Cansado => (6, 0),
        Animo.Agotado => (5, 3),
        Animo.Dormido => (0, 1),
        _ => (0, 0),
    };

    public override string Clave(double usado, Animo animo) => Animos.Clave(animo);

    public override ImageSource Imagen(string clave)
    {
        var (f, c) = Pose(Enum.Parse<Animo>(clave, ignoreCase: true));
        return Celda_(f, c);
    }

    ImageSource Celda_(int fila, int col)
    {
        if (_cache.TryGetValue((fila, col), out var i)) return i;
        var recorte = new CroppedBitmap(_hoja, new Int32Rect(col * Celda, fila * AltoCelda, Celda, AltoCelda));
        recorte.Freeze();
        return _cache[(fila, col)] = recorte;
    }

    IReadOnlyList<ImageSource> Fila(int fila) => Enumerable.Range(0, FotogramasPorFila[fila]).Select(c => Celda_(fila, c)).ToList();

    /// <summary>«trabajando» (fila 7, en bucle mientras gasta), «reposo» (la fila de su animo, una vez) o «salto» (fila 4).</summary>
    public override IReadOnlyList<ImageSource>? Gesto(string gesto, string clave)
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
