using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia.Controls;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>
/// Lo que depende del sistema (docs/multiplataforma.md): iniciar con el sistema, pantalla completa,
/// atajo global, avisos y abrir carpetas. Una clase por sistema, elegida al arrancar; nada de esto
/// se compila solo para Windows, asi que el proyecto compila igual en Linux y macOS.
/// </summary>
public interface ISistema
{
    string Nombre { get; }
    /// <summary>Texto del menu: «Iniciar con Windows», «Abrir al iniciar sesión»…</summary>
    string TextoInicio { get; }
    bool IniciaConSistema { get; set; }
    /// <summary>Hay una app a pantalla completa (si el sistema sabe decirlo).</summary>
    bool PantallaCompleta();
    bool SabePantallaCompleta { get; }
    /// <summary>Registra Ctrl+Alt+P; false si no se puede (otra app lo usa, o no hay atajos globales).</summary>
    bool RegistrarAtajo(Window w, Action alPulsar);
    void QuitarAtajo(Window w);
    void Avisar(string titulo, string texto);
    void AbrirCarpeta(string ruta);
    /// <summary>Al fondo de las demas ventanas (Posicion «detras»). Donde no se sabe, nada: queda como ventana normal.</summary>
    void AlFondo(Window w) { }
    /// <summary>Delante de las ventanas normales sin quedarse fijo encima (y sin robar el foco).</summary>
    void Asomar(Window w) { }

    public static ISistema Actual { get; } =
        OperatingSystem.IsWindows() ? new SistemaWindows() :
        OperatingSystem.IsMacOS() ? new SistemaMac() :
        new SistemaLinux();

    /// <summary>Lanza un programa con argumentos sueltos (sin interprete de ordenes: nada se interpreta).</summary>
    internal static void Lanzar(string exe, params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
            foreach (var a in args) psi.ArgumentList.Add(a);
            Process.Start(psi)?.Dispose();
        }
        catch (Exception e) { Registro.Escribir("sistema", $"{exe}: {e.Message}"); }
    }

    internal static string RutaExe => Environment.ProcessPath ?? "Pulso.Avalonia";
}

[SupportedOSPlatform("windows")]
sealed class SistemaWindows : ISistema
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Otro nombre que la WPF: las dos pueden convivir durante la fase 1.
    const string Valor = "VillarJA Pulso (Avalonia)";

    public string Nombre => "Windows";
    public string TextoInicio => "Iniciar con Windows";

    public bool IniciaConSistema
    {
        get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Run); return k?.GetValue(Valor) is string; }
        set
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Run);
            if (value) k.SetValue(Valor, $"\"{ISistema.RutaExe}\"");
            else k.DeleteValue(Valor, throwOnMissingValue: false);
        }
    }

    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int estado);
    public bool SabePantallaCompleta => true;
    // 2: ocupado a pantalla completa, 3: Direct3D, 4: presentacion.
    public bool PantallaCompleta() => SHQueryUserNotificationState(out var e) == 0 && e is 2 or 3 or 4;

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr despues, int x, int y, int cx, int cy, uint flags);
    const uint Quieto = 0x1 | 0x2 | 0x10 | 0x200; // NOSIZE | NOMOVE | NOACTIVATE | NOOWNERZORDER
    static IntPtr Hwnd(Window w) => w.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
    public void AlFondo(Window w) { var h = Hwnd(w); if (h != IntPtr.Zero) SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, Quieto); }
    public void Asomar(Window w)
    {
        var h = Hwnd(w);
        if (h == IntPtr.Zero) return;
        SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, Quieto); // topmost y en seguida no
        SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, Quieto);
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    const int IdAtajo = 0x5055;
    const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000, VK_P = 0x50;
    bool _gancho;
    Action? _alPulsar;

    public bool RegistrarAtajo(Window w, Action alPulsar)
    {
        if (w.TryGetPlatformHandle()?.Handle is not { } h || h == IntPtr.Zero) return false;
        _alPulsar = alPulsar;
        if (!_gancho)
        {
            Win32Properties.AddWndProcHookCallback(w, (IntPtr _, uint msg, IntPtr wp, IntPtr _, ref bool manejado) =>
            {
                if (msg == 0x0312 && wp.ToInt32() == IdAtajo) { _alPulsar?.Invoke(); manejado = true; }
                return IntPtr.Zero;
            });
            _gancho = true;
        }
        return RegisterHotKey(h, IdAtajo, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_P);
    }

    public void QuitarAtajo(Window w)
    {
        if (w.TryGetPlatformHandle()?.Handle is { } h) UnregisterHotKey(h, IdAtajo);
    }

    // Fase 1: en Windows avisa la WPF (globo de la bandeja). Aqui solo se anota.
    public void Avisar(string titulo, string texto) => Registro.Escribir("aviso", $"{titulo} - {texto}");

    public void AbrirCarpeta(string ruta) { Directory.CreateDirectory(ruta); ISistema.Lanzar("explorer.exe", ruta); }
}

sealed class SistemaLinux : ISistema
{
    public string Nombre => "Linux";
    public string TextoInicio => "Abrir al iniciar sesión";

    static string Autostart => Path.Combine(
        Escritorio.CarpetaConfig(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
        "autostart", "villarja-pulso.desktop");

    public bool IniciaConSistema
    {
        get => File.Exists(Autostart);
        set
        {
            if (!value) { File.Delete(Autostart); return; }
            // Exec con los escapes de la especificacion de Desktop Entry (Escritorio.ArgumentoExec).
            var exec = Escritorio.ArgumentoExec(ISistema.RutaExe) ?? throw new InvalidOperationException("La ruta del programa no se puede poner en un .desktop");
            Directory.CreateDirectory(Path.GetDirectoryName(Autostart)!);
            File.WriteAllText(Autostart, $"""
                [Desktop Entry]
                Type=Application
                Name=Villar JA Pulso
                Exec={exec}
                X-GNOME-Autostart-enabled=true
                NoDisplay=true

                """);
        }
    }

    // X11 lo podria decir (_NET_WM_STATE_FULLSCREEN); Wayland no. Fase 2.
    public bool SabePantallaCompleta => false;
    public bool PantallaCompleta() => false;

    // Sin atajos globales en Wayland; en X11, XGrabKey (fase 2). Se usa el atajo del escritorio.
    public bool RegistrarAtajo(Window w, Action alPulsar) => false;
    public void QuitarAtajo(Window w) { }

    public void Avisar(string titulo, string texto) => ISistema.Lanzar("notify-send", "--app-name=Villar JA Pulso", titulo, texto);
    public void AbrirCarpeta(string ruta) { Directory.CreateDirectory(ruta); ISistema.Lanzar("xdg-open", ruta); }
}

sealed class SistemaMac : ISistema
{
    public string Nombre => "macOS";
    public string TextoInicio => "Abrir al iniciar sesión";

    static string Agente => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", "com.villarja.pulso.plist");

    public bool IniciaConSistema
    {
        get => File.Exists(Agente);
        set
        {
            if (!value) { File.Delete(Agente); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(Agente)!);
            var exe = System.Security.SecurityElement.Escape(ISistema.RutaExe);
            File.WriteAllText(Agente, $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0"><dict>
                  <key>Label</key><string>com.villarja.pulso</string>
                  <key>ProgramArguments</key><array><string>{exe}</string></array>
                  <key>RunAtLoad</key><true/>
                </dict></plist>

                """);
        }
    }

    public bool SabePantallaCompleta => false;
    public bool PantallaCompleta() => false;
    public bool RegistrarAtajo(Window w, Action alPulsar) => false;
    public void QuitarAtajo(Window w) { }

    // Titulo y texto como argumentos de AppleScript (argv), nunca dentro del codigo del script.
    public void Avisar(string titulo, string texto) => ISistema.Lanzar("osascript",
        "-e", "on run argv", "-e", "display notification (item 2 of argv) with title (item 1 of argv)", "-e", "end run", titulo, texto);

    public void AbrirCarpeta(string ruta) { Directory.CreateDirectory(ruta); ISistema.Lanzar("open", ruta); }
}
