namespace Pulso.Nucleo;

/// <summary>
/// Arranque al iniciar sesion en Linux (freedesktop): donde va el archivo .desktop y como se escribe
/// la ruta del programa en su linea Exec. Aqui (y no en la interfaz) para poder probarlo.
/// </summary>
public static class Escritorio
{
    /// <summary>
    /// Carpeta de configuracion del usuario: XDG_CONFIG_HOME solo si es una ruta absoluta (la
    /// especificacion manda ignorar las vacias y relativas); si no, ~/.config. Con una relativa el
    /// archivo acabaria en la carpeta de trabajo, que puede ser de otro (revision de Codex, A1).
    /// </summary>
    public static string CarpetaConfig(string? xdgConfigHome, string perfil) =>
        !string.IsNullOrWhiteSpace(xdgConfigHome) && Path.IsPathFullyQualified(xdgConfigHome)
            ? xdgConfigHome
            : Path.Combine(perfil, ".config");

    /// <summary>
    /// La ruta como argumento de Exec, entre comillas y con los escapes de la especificacion de
    /// Desktop Entry: dentro de las comillas, \ " ` $ llevan barra; % se dobla; y despues la regla de
    /// las cadenas dobla cada barra. null si la ruta tiene caracteres de control (no cabe en una
    /// linea) o un «=» (la especificacion no lo admite en el programa de Exec).
    /// </summary>
    public static string? ArgumentoExec(string ruta)
    {
        if (string.IsNullOrEmpty(ruta) || ruta.Contains('=') || ruta.Any(char.IsControl)) return null;
        var b = new System.Text.StringBuilder("\"");
        foreach (var c in ruta)
        {
            if (c is '"' or '`' or '$' or '\\') b.Append('\\');
            b.Append(c == '%' ? "%%" : c.ToString());
        }
        b.Append('"');
        return b.ToString().Replace("\\", "\\\\");
    }
}
