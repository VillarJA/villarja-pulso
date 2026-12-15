namespace Pulso.Nucleo;

/// <summary>Donde vive cada cosa. Todo local; nada se sincroniza.</summary>
public static class Rutas
{
    static readonly string Casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Preferencias (%APPDATA%\VillarJA\Pulso).</summary>
    public static string Config { get; set; } = Environment.GetEnvironmentVariable("PULSO_CONFIG") ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VillarJA", "Pulso");

    /// <summary>Datos: claude.json de la linea de estado, historial, proveedores por archivo, log.</summary>
    public static string Datos { get; set; } = Environment.GetEnvironmentVariable("PULSO_DATOS") ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VillarJA", "Pulso");

    /// <summary>
    /// PULSO_DATOS y PULSO_CONFIG: instancia aislada (pruebas); no choca con la instalada. Hacen falta
    /// las dos: con una sola seguiria compartiendo datos o configuracion con la abierta (Codex, B2).
    /// </summary>
    public static bool Aislada =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PULSO_DATOS")) &&
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PULSO_CONFIG"));

    public static string Historial => Path.Combine(Datos, "historial");
    public static string ProveedoresPorArchivo => Path.Combine(Datos, "proveedores");
    public static string ClaudeLineaDeEstado => Path.Combine(Datos, "claude.json");

    /// <summary>
    /// Carpeta de trabajo de la sonda de Claude y de `codex app-server`. Dentro de los datos del
    /// usuario y no en la carpeta temporal: en Linux y macOS /tmp es compartida y otro usuario
    /// podria dejar alli un .claude/settings.json con hooks que la sonda ejecutaria (14-dic-2026).
    /// </summary>
    public static string Sonda => Path.Combine(Datos, "sonda");
    public static string CodexTrabajo => Path.Combine(Datos, "codex");
    /// <summary>Carpeta privada donde corre `agy usage` (como la sonda y Codex).</summary>
    public static string AntigravityTrabajo => Path.Combine(Datos, "antigravity");
    /// <summary>Carpeta privada donde corre `muse usage`.</summary>
    public static string MuseTrabajo => Path.Combine(Datos, "muse");

    /// <summary>Crea la carpeta solo para el usuario (0700 en Linux y macOS; en Windows hereda el perfil).</summary>
    public static string CarpetaPrivada(string ruta)
    {
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(ruta);
        else
        {
            Directory.CreateDirectory(ruta, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.SetUnixFileMode(ruta, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return ruta;
    }

    public static string ClaudeProyectos => Path.Combine(
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? Path.Combine(Casa, ".claude"), "projects");

    public static string CodexSesiones => Path.Combine(
        Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(Casa, ".codex"), "sessions");
}

/// <summary>Registro de errores minimo, para diagnosticar sin consola.</summary>
public static class Registro
{
    static readonly Lock Cerrojo = new();

    public static void Escribir(string donde, Exception e) => Escribir(donde, $"{e.GetType().Name}: {e.Message}");

    public static void Escribir(string donde, string mensaje)
    {
        try
        {
            lock (Cerrojo)
            {
                Directory.CreateDirectory(Rutas.Datos);
                var ruta = Path.Combine(Rutas.Datos, "pulso.log");
                if (File.Exists(ruta) && new FileInfo(ruta).Length > 256 * 1024) File.Delete(ruta);
                File.AppendAllText(ruta, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{donde}] {mensaje}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
