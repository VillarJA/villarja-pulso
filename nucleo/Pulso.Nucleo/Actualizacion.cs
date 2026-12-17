using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Pulso.Nucleo;

/// <summary>Una version publicada mas nueva que la instalada, con su paquete y su SHA-256.</summary>
public sealed record Novedad(Version Version, string Pagina, string Zip, string Sha, Paquete? Paquete = null)
{
    /// <summary>El instalador de Windows (Setup.exe) en vez del zip.</summary>
    public bool EsSetup => Paquete?.EsSetup == true;
}

/// <summary>
/// El paquete de la Release para un sistema: como se llama (Pulso-vX.Y.Z-«Sufijo»), su instalador y
/// el ensamblado del que se lee la version, rutas dentro del paquete descomprimido.
/// </summary>
public sealed record Paquete(string Sufijo, string Instalador, string Ensamblado)
{
    public static readonly Paquete Windows = new("win-x64.zip", "scripts/instalar.ps1", "Pulso.exe");
    /// <summary>El instalador de Windows (Inno Setup, con .NET dentro), desde la 0.14.0.</summary>
    public static readonly Paquete WindowsSetup = new("win-x64-setup.exe", "", "");
    public static readonly Paquete Linux = new("linux-x64.tar.gz", "Pulso/scripts/instalar.sh", "Pulso/Pulso.Avalonia.dll");
    public static Paquete Mac(Architecture arq) => new(
        $"osx-{(arq == Architecture.Arm64 ? "arm64" : "x64")}.tar.gz", "Pulso/scripts/instalar-mac.sh",
        "Pulso/Villar JA Pulso.app/Contents/MacOS/Pulso.Avalonia.dll");

    /// <summary>El de este equipo para la interfaz Avalonia (Linux x64 o macOS); null si no hay paquete.</summary>
    public static Paquete? Avalonia =>
        OperatingSystem.IsLinux() && RuntimeInformation.OSArchitecture == Architecture.X64 ? Linux :
        OperatingSystem.IsMacOS() ? Mac(RuntimeInformation.OSArchitecture) : null;

    public bool EsTar => Sufijo.EndsWith(".tar.gz", StringComparison.Ordinal);
    public bool EsSetup => Sufijo.EndsWith(".exe", StringComparison.Ordinal);
}

/// <summary>
/// Actualizaciones desde las Releases de GitHub (docs/diseno/actualizar.md). Solo pregunta a
/// api.github.com por la ultima Release de este repo, sin cuenta ni datos del usuario. Descarga el
/// zip solo de las direcciones de descarga de este repo, con tope de tamaño, y no lo da por bueno si
/// su SHA-256 no coincide con el publicado junto a el.
/// </summary>
public static partial class Actualizacion
{
    public const string Repo = "VillarJA/villarja-pulso";
    const string Api = $"https://api.github.com/repos/{Repo}/releases/latest";
    const string Descargas = $"https://github.com/{Repo}/releases/download/";
    const long TopeZip = 64L * 1024 * 1024, TopeSetup = 160L * 1024 * 1024, TopeSha = 1024;

    /// <summary>«v0.9.1» o «0.9.1» → 0.9.1; null si no es una version.</summary>
    public static Version? Leer(string? etiqueta)
    {
        if (string.IsNullOrWhiteSpace(etiqueta)) return null;
        // Inno Setup rellena la version del .exe con espacios y nulos al final (visto en la CI, 0.14.0).
        var t = etiqueta.Trim().Trim('\0').Trim().TrimStart('v', 'V');
        var mas = t.IndexOfAny(['+', '-']);
        if (mas >= 0) t = t[..mas];
        return Version.TryParse(t, out var v) && v.Major >= 0 ? Normal(v) : null;
    }

    // 0.9 y 0.9.0 son la misma version.
    static Version Normal(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    /// <summary>
    /// La novedad que describe el JSON de la ultima Release, si es mas nueva que la actual y trae el
    /// paquete de este sistema con su .sha256 en las direcciones de este repo. Si no, null. De serie
    /// (Windows) prefiere el instalador Setup.exe y, si la Release no lo trae, el zip.
    /// </summary>
    public static Novedad? Interpretar(string json, Version actual, Paquete? paquete = null)
    {
        if (paquete is null)
            return Interpretar(json, actual, Paquete.WindowsSetup) ?? Interpretar(json, actual, Paquete.Windows);
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (r.TryGetProperty("draft", out var d) && d.GetBoolean()) return null;
        if (r.TryGetProperty("prerelease", out var p) && p.GetBoolean()) return null;
        var v = Leer(r.TryGetProperty("tag_name", out var tag) ? tag.GetString() : null);
        if (v is null || v <= Normal(actual)) return null;
        string? zip = null, sha = null;
        if (r.TryGetProperty("assets", out var assets))
            foreach (var a in assets.EnumerateArray())
            {
                var nombre = a.GetProperty("name").GetString();
                var url = a.GetProperty("browser_download_url").GetString();
                if (url is null || !url.StartsWith(Descargas, StringComparison.Ordinal)) continue;
                if (nombre == $"Pulso-v{v}-{paquete.Sufijo}") zip = url;
                else if (nombre == $"Pulso-v{v}-{paquete.Sufijo}.sha256") sha = url;
            }
        var pagina = r.TryGetProperty("html_url", out var h) ? h.GetString() ?? "" : "";
        if (!pagina.StartsWith($"https://github.com/{Repo}/releases/", StringComparison.Ordinal)) pagina = $"https://github.com/{Repo}/releases";
        return zip is null || sha is null ? null : new Novedad(v, pagina, zip, sha, paquete);
    }

    /// <summary>El hash de un archivo .sha256 («hash  nombre» o solo el hash); null si no lo es.</summary>
    public static string? HashDe(string texto)
    {
        var m = Hash().Match(texto);
        return m.Success ? m.Value.ToLowerInvariant() : null;
    }

    [GeneratedRegex(@"\b[0-9a-fA-F]{64}\b")]
    private static partial Regex Hash();

    static HttpClient Cliente()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("villarja-pulso");
        return http;
    }

    /// <summary>Pregunta a GitHub por la ultima Release. null si no hay nada nuevo o no se pudo saber.</summary>
    public static async Task<Novedad?> Buscar(Version actual, Paquete? paquete = null, CancellationToken ct = default) =>
        (await Comprobar(actual, paquete, ct)).Novedad;

    /// <summary>
    /// Como Buscar, pero distingue «al dia» (Ok y sin novedad) de «no se pudo saber» (no Ok), para el
    /// «Acerca de».
    /// </summary>
    public static async Task<(Novedad? Novedad, bool Ok)> Comprobar(Version actual, Paquete? paquete = null, CancellationToken ct = default)
    {
        try
        {
            using var http = Cliente();
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            var json = await http.GetStringAsync(Api, ct);
            return (Interpretar(json, actual, paquete), true);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            Registro.Escribir("actualizar", $"No se pudo consultar GitHub: {e.Message}");
            return (null, false);
        }
    }

    /// <summary>
    /// Descarga el paquete y su .sha256, comprueba el hash y lo descomprime en una carpeta privada.
    /// Devuelve la ruta del instalador (de serie scripts/instalar.ps1) o lanza con el motivo.
    /// </summary>
    public static async Task<string> Preparar(Novedad n, Paquete? paquete = null, CancellationToken ct = default)
    {
        if (!n.Zip.StartsWith(Descargas, StringComparison.Ordinal) || !n.Sha.StartsWith(Descargas, StringComparison.Ordinal))
            throw new InvalidDataException("La descarga no viene de las Releases de Pulso");
        using var plazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        plazo.CancelAfter(TimeSpan.FromMinutes(5));
        using var http = Cliente();
        http.Timeout = TimeSpan.FromMinutes(5);
        var esperado = HashDe(System.Text.Encoding.ASCII.GetString(await Bajar(http, n.Sha, TopeSha, plazo.Token)))
            ?? throw new InvalidDataException("El archivo .sha256 no trae un hash");
        paquete ??= n.Paquete;
        var bytes = await Bajar(http, n.Zip, paquete?.EsSetup == true ? TopeSetup : TopeZip, plazo.Token);
        return paquete?.EsSetup == true ? Guardar(bytes, esperado, n.Version) : Descomprimir(bytes, esperado, n.Version, paquete);
    }

    /// <summary>
    /// Comprueba el hash del Setup.exe y lo deja en la carpeta privada de la actualizacion. La version
    /// que trae dentro la comprueba quien lo lanza (FileVersionInfo solo lee PE en Windows).
    /// </summary>
    public static string Guardar(byte[] setup, string esperado, Version version)
    {
        var real = Convert.ToHexStringLower(SHA256.HashData(setup));
        if (real != esperado.ToLowerInvariant()) throw new InvalidDataException("El SHA-256 del instalador no coincide con el publicado");
        var destino = Path.Combine(Rutas.CarpetaPrivada(Path.Combine(Rutas.Datos, "actualizacion")), version.ToString());
        if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
        Directory.CreateDirectory(destino);
        var ruta = Path.Combine(destino, $"Pulso-v{version}-setup.exe");
        File.WriteAllBytes(ruta, setup);
        return ruta;
    }

    /// <summary>
    /// Argumentos del Setup.exe para actualizar sin preguntar: sin ventanas, sin reiniciar, cerrando el
    /// Pulso abierto, y sin tareas (ni arranque con Windows ni linea de estado: se quedan como estaban).
    /// Al terminar, el propio instalador vuelve a abrir Pulso.
    /// </summary>
    public static readonly string[] ArgumentosSetup = ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/SP-", "/CLOSEAPPLICATIONS", "/TASKS="];

    /// <summary>Comprueba el hash y descomprime (separado de la descarga para poder probarlo).</summary>
    public static string Descomprimir(byte[] zip, string esperado, Version version, Paquete? paquete = null)
    {
        paquete ??= Paquete.Windows;
        var real = Convert.ToHexStringLower(SHA256.HashData(zip));
        if (real != esperado.ToLowerInvariant()) throw new InvalidDataException("El SHA-256 del zip no coincide con el publicado");
        var destino = Path.Combine(Rutas.CarpetaPrivada(Path.Combine(Rutas.Datos, "actualizacion")), version.ToString());
        if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
        Directory.CreateDirectory(destino);
        using (var ms = new MemoryStream(zip))
        {
            // Los dos rechazan entradas que salgan de la carpeta (zip slip).
            if (paquete.EsTar)
            {
                using var gz = new GZipStream(ms, CompressionMode.Decompress);
                TarFile.ExtractToDirectory(gz, destino, overwriteFiles: false);
            }
            else ZipFile.ExtractToDirectory(ms, destino);
        }
        var instalador = Path.Combine(destino, Local(paquete.Instalador));
        if (!File.Exists(instalador) || !File.Exists(Path.Combine(destino, Local(paquete.Ensamblado))))
            throw new InvalidDataException($"El paquete no trae {paquete.Ensamblado} y {paquete.Instalador}");
        return instalador;
    }

    /// <summary>Una ruta del paquete (con «/») con el separador de este sistema.</summary>
    public static string Local(string rutaDelPaquete) => rutaDelPaquete.Replace('/', Path.DirectorySeparatorChar);

    /// <summary>La carpeta descomprimida de un instalador que devolvio Preparar/Descomprimir.</summary>
    public static string Raiz(string instalador, Paquete paquete)
    {
        var r = instalador;
        foreach (var _ in paquete.Instalador.Split('/')) r = Path.GetDirectoryName(r)!;
        return r;
    }

    /// <summary>HTTPS y un servidor de GitHub (github.com o *.githubusercontent.com).</summary>
    public static bool DestinoValido(Uri u) =>
        u.Scheme == Uri.UriSchemeHttps && (u.Host == "github.com" || u.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    static async Task<byte[]> Bajar(HttpClient http, string url, long tope, CancellationToken ct)
    {
        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        // GitHub redirige las descargas a su almacenamiento: solo se acepta si acaba en HTTPS de GitHub.
        if (resp.RequestMessage?.RequestUri is not { } final || !DestinoValido(final))
            throw new InvalidDataException($"La descarga acabo fuera de GitHub ({resp.RequestMessage?.RequestUri?.Host})");
        if (resp.Content.Headers.ContentLength > tope) throw new InvalidDataException("Descarga demasiado grande");
        await using var flujo = await resp.Content.ReadAsStreamAsync(ct);
        using var memoria = new MemoryStream();
        var bufer = new byte[81920];
        int leidos;
        while ((leidos = await flujo.ReadAsync(bufer, ct)) > 0)
        {
            memoria.Write(bufer, 0, leidos);
            if (memoria.Length > tope) throw new InvalidDataException("Descarga demasiado grande");
        }
        return memoria.ToArray();
    }
}
