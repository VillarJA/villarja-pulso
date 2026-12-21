namespace Pulso.Nucleo;

/// <summary>Lo que hace falta del sistema para buscar programas (aparte, para poder probarlo).</summary>
/// <param name="Paquetes">Carpetas de las apps MSIX instaladas que interesan (OpenAI.Codex_…), sacadas
/// del registro: C:\Program Files\WindowsApps no se deja listar, pero sus archivos se pueden lanzar.</param>
public sealed record Entorno(string Casa, string? LocalAppData, string? AppData, string? Path, bool Windows, bool Mac,
    IReadOnlyList<string>? Paquetes = null)
{
    public static Entorno Actual => new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetEnvironmentVariable("LOCALAPPDATA"),
        Environment.GetEnvironmentVariable("APPDATA"),
        Environment.GetEnvironmentVariable("PATH"),
        OperatingSystem.IsWindows(), OperatingSystem.IsMacOS(),
        OperatingSystem.IsWindows() ? PaquetesMsix("OpenAI.Codex_") : null);

    const string Repositorio = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

    /// <summary>PackageRootFolder de los paquetes del usuario cuyo nombre empieza por el prefijo.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static List<string> PaquetesMsix(string prefijo)
    {
        List<string> raices = [];
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Repositorio);
            if (k is null) return raices;
            foreach (var nombre in k.GetSubKeyNames())
            {
                if (!nombre.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) continue;
                using var p = k.OpenSubKey(nombre);
                if (p?.GetValue("PackageRootFolder") is string r && r.Length > 0) raices.Add(r);
            }
        }
        catch (Exception e) when (e is System.Security.SecurityException or IOException or UnauthorizedAccessException) { }
        return raices;
    }
}

/// <summary>
/// Donde estan claude, codex, agy (Antigravity) y muse (Muse Code), aunque no esten en el PATH: la app de escritorio
/// de Claude trae su propio claude.exe y la de Codex su codex.exe, fuera del PATH, y en Linux y
/// macOS las apps abiertas desde el escritorio no ven el PATH de la terminal. Primero el PATH;
/// despues los sitios conocidos (los de Windows, comprobados en un equipo real el 15-dic-2026; idea
/// y rutas del PR #1 de Alex Oller). Si hay varias versiones, la mas reciente. Solo busca archivos:
/// no lee credenciales ni ejecuta nada. El resultado se guarda 10 min (los busca poco).
/// </summary>
public static class Ejecutables
{
    static readonly Lock Cerrojo = new();
    static readonly Dictionary<string, (string? Ruta, DateTime Cuando)> Cache = [];
    static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(10);

    /// <summary>La ruta completa del programa, o null si no esta en este equipo.</summary>
    public static string? Buscar(string nombre)
    {
        lock (Cerrojo)
            if (Cache.TryGetValue(nombre, out var c) && DateTime.UtcNow - c.Cuando < Vigencia && (c.Ruta is null || File.Exists(c.Ruta)))
                return c.Ruta;
        var ruta = Resolver(nombre, Entorno.Actual);
        lock (Cerrojo) Cache[nombre] = (ruta, DateTime.UtcNow);
        return ruta;
    }

    /// <summary>Olvida lo buscado (si al lanzarlo falla, se vuelve a buscar la proxima vez).</summary>
    public static void Olvidar(string nombre) { lock (Cerrojo) Cache.Remove(nombre); }

    public static string? Resolver(string nombre, Entorno e)
    {
        foreach (var dir in (e.Path ?? "").Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            foreach (var archivo in e.Windows ? new[] { nombre + ".exe", nombre + ".cmd" } : [nombre])
            {
                try
                {
                    var f = System.IO.Path.Combine(dir.Trim('"'), archivo);
                    if (File.Exists(f)) return f;
                }
                catch (ArgumentException) { }
            }
        foreach (var patron in Sitios(nombre, e))
            if (MasReciente(patron) is { } f) return f;
        return null;
    }

    /// <summary>Sitios conocidos, con comodines (*) en las carpetas que llevan version.</summary>
    static IEnumerable<string> Sitios(string nombre, Entorno e)
    {
        var casa = e.Casa;
        if (e.Windows)
        {
            var local = e.LocalAppData ?? System.IO.Path.Combine(casa, "AppData", "Local");
            var roaming = e.AppData ?? System.IO.Path.Combine(casa, "AppData", "Roaming");
            string[] editores = [".vscode", ".cursor", ".antigravity-ide", ".windsurf"];
            switch (nombre)
            {
                case "claude":
                    yield return $@"{casa}\.local\bin\claude.exe";
                    yield return $@"{roaming}\npm\claude.cmd";
                    // App de escritorio de Claude (MSIX e instalador clasico).
                    yield return $@"{local}\Claude-Data\*\claude-code\*\*\claude.exe";
                    yield return $@"{local}\Claude-Data\*\claude-code\*\claude.exe";
                    yield return $@"{local}\Packages\Claude_*\LocalCache\Roaming\Claude\claude-code\*\claude.exe";
                    yield return $@"{roaming}\Claude\claude-code\*\claude.exe";
                    foreach (var ed in editores) yield return $@"{casa}\{ed}\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe";
                    break;
                case "codex":
                    yield return $@"{roaming}\npm\codex.cmd";
                    // App de escritorio de Codex en MSIX (la de ahora): su codex.exe va dentro del paquete y
                    // no deja copia en %LOCALAPPDATA% (21-dic-2026). La version mas alta primero.
                    foreach (var r in (e.Paquetes ?? []).OrderByDescending(VersionDelPaquete))
                        yield return $@"{r}\app\resources\codex.exe";
                    // App de escritorio de Codex anterior (instalador clasico).
                    yield return $@"{local}\OpenAI\Codex\bin\codex.exe";
                    yield return $@"{local}\OpenAI\Codex\bin\*\codex.exe";
                    yield return $@"{local}\Programs\OpenAI\Codex\bin\codex.exe";
                    foreach (var ed in editores) yield return $@"{casa}\{ed}\extensions\openai.chatgpt-*\bin\windows-*\codex.exe";
                    break;
                case "agy":
                    yield return $@"{casa}\.gemini\bin\agy.exe";
                    yield return $@"{local}\agy\bin\agy.exe";
                    yield return $@"{local}\Programs\Antigravity\bin\agy.exe";
                    break;
                case "muse":
                    // Instalador de Meta (install.ps1): muse.cmd en %LOCALAPPDATA%\Programs\muse, o MUSE_INSTALL_DIR.
                    yield return $@"{local}\Programs\muse\muse.cmd";
                    yield return $@"{casa}\.local\bin\muse.exe";
                    break;
            }
            yield break;
        }
        // Linux y macOS (sin comprobar en un equipo real: rutas habituales de cada instalador).
        string[] bins = [$"{casa}/.local/bin", $"{casa}/.npm-global/bin", $"{casa}/.bun/bin", "/usr/local/bin", "/opt/homebrew/bin", "/usr/bin"];
        foreach (var b in bins) yield return $"{b}/{nombre}";
        string[] editoresUnix = [".vscode", ".cursor", ".antigravity-ide", ".windsurf", ".vscode-server"];
        switch (nombre)
        {
            case "claude":
                yield return $"{casa}/.claude/local/claude";
                foreach (var ed in editoresUnix) yield return $"{casa}/{ed}/extensions/anthropic.claude-code-*/resources/native-binary/claude";
                if (e.Mac) yield return $"{casa}/Library/Application Support/Claude/claude-code/*/claude";
                break;
            case "codex":
                foreach (var ed in editoresUnix) yield return $"{casa}/{ed}/extensions/openai.chatgpt-*/bin/*/codex";
                if (e.Mac) yield return "/Applications/Codex.app/Contents/Resources/codex";
                break;
            case "agy":
                yield return $"{casa}/.gemini/bin/agy";
                break;
        }
    }

    /// <summary>«…\OpenAI.Codex_26.1215.5372.0_x64__2p2nqsd0c76g0» → 26.1215.5372.0 (0.0 si no se entiende).</summary>
    static Version VersionDelPaquete(string raiz)
    {
        var partes = raiz.TrimEnd('\\', '/').Split('\\', '/')[^1].Split('_');
        return partes.Length > 1 && Version.TryParse(partes[1], out var v) ? v : new Version(0, 0);
    }

    /// <summary>El archivo mas reciente que casa con el patron (comodines solo en carpetas y nombres).</summary>
    static string? MasReciente(string patron)
    {
        try
        {
            if (!patron.Contains('*')) return File.Exists(patron) ? patron : null;
            var sep = patron.Contains('\\') ? '\\' : '/';
            var partes = patron.Split(sep);
            // La raiz fija (hasta la primera parte con comodin).
            var i = Array.FindIndex(partes, p => p.Contains('*'));
            IEnumerable<string> actuales = [string.Join(sep, partes[..i]) is { Length: > 0 } r ? r : sep.ToString()];
            for (; i < partes.Length; i++)
            {
                var parte = partes[i];
                var ultima = i == partes.Length - 1;
                actuales = actuales.Where(Directory.Exists).SelectMany(d =>
                    ultima ? Directory.EnumerateFiles(d, parte) :
                    parte.Contains('*') ? Directory.EnumerateDirectories(d, parte) : [System.IO.Path.Combine(d, parte)]).ToList();
            }
            return actuales.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { return null; }
    }
}
