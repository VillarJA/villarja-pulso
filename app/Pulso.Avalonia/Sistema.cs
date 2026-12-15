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
    /// <summary>Tiene atajo global (Ctrl+Alt+P); en Linux y macOS no, por ahora.</summary>
    bool SabeAtajo => false;
    /// <summary>Sabe volverse casi transparente y dejar pasar los clics (solo Windows).</summary>
    bool SabeApartarse => false;
    /// <summary>Apartado: ~15 % visible y los clics atraviesan. false lo devuelve a la normalidad.</summary>
    void Apartar(Window w, bool si) { }
    /// <summary>Mientras esta apartado: el raton salio de la ventana o se pulsa Ctrl.</summary>
    bool DebeVolver(Window w) => true;
    /// <summary>La ventana con la que avisar (en Windows, el globo sale de su icono).</summary>
    void Preparar(Window w) { }
    /// <summary>Al salir: quita lo que haya dejado puesto (el icono de un aviso en curso).</summary>
    void Soltar() { }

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

    // ---------- avisos: un globo de la bandeja, como la WPF ----------
    // El icono de bandeja de Avalonia no tiene globos: se pone un icono propio solo mientras dura el
    // aviso (10 s) y se quita. Windows lo muestra como notificacion.

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool Shell_NotifyIcon(uint mensaje, ref DatosIcono datos);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string archivo, int indice, IntPtr[]? grandes, IntPtr[] pequenos, uint n);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DatosIcono
    {
        public int cbSize; public IntPtr hWnd; public uint uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }
    const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIF_ICON = 0x2, NIF_TIP = 0x4, NIF_INFO = 0x10, NIIF_NOSOUND = 0x10;
    const uint IdIconoAviso = 0x5056;
    IntPtr _ventana, _icono;
    bool _iconoPuesto;
    Timer? _quitar;

    public void Preparar(Window w) => _ventana = Hwnd(w);

    public void Avisar(string titulo, string texto)
    {
        Registro.Escribir("aviso", $"{titulo} - {texto}");
        if (_ventana == IntPtr.Zero) return;
        if (_icono == IntPtr.Zero && Environment.ProcessPath is { } exe)
        {
            var pequenos = new IntPtr[1];
            if (ExtractIconEx(exe, 0, null, pequenos, 1) > 0) _icono = pequenos[0];
        }
        var d = new DatosIcono
        {
            cbSize = Marshal.SizeOf<DatosIcono>(), hWnd = _ventana, uID = IdIconoAviso,
            uFlags = NIF_ICON | NIF_TIP | NIF_INFO, hIcon = _icono, szTip = "Villar JA Pulso",
            szInfoTitle = Recortar(titulo, 63), szInfo = Recortar(texto, 255), dwInfoFlags = NIIF_NOSOUND,
        };
        lock (this)
        {
            var ok = Shell_NotifyIcon(_iconoPuesto ? NIM_MODIFY : NIM_ADD, ref d);
            if (!ok) Registro.Escribir("aviso", $"Windows no acepto el globo (error {Marshal.GetLastPInvokeError()})");
            _iconoPuesto = ok || _iconoPuesto;
            _quitar?.Dispose();
            _quitar = new Timer(_ => QuitarIconoAviso(), null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);
        }
    }

    public void Soltar() => QuitarIconoAviso();

    void QuitarIconoAviso()
    {
        lock (this)
        {
            if (!_iconoPuesto) return;
            var d = new DatosIcono { cbSize = Marshal.SizeOf<DatosIcono>(), hWnd = _ventana, uID = IdIconoAviso, szTip = "", szInfo = "", szInfoTitle = "" };
            Shell_NotifyIcon(NIM_DELETE, ref d);
            _iconoPuesto = false;
        }
    }

    static string Recortar(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

    // ---------- apartarse al pasar el raton ----------

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int indice);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int indice, int valor);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint color, byte alfa, uint flags);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Punto p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect32 r);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [StructLayout(LayoutKind.Sequential)] struct Punto { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect32 { public int L, T, R, B; }
    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000;

    public bool SabeApartarse => true;
    public bool SabeAtajo => true;

    public void Apartar(Window w, bool si)
    {
        var h = Hwnd(w);
        if (h == IntPtr.Zero) return;
        var estilo = GetWindowLong(h, GWL_EXSTYLE);
        if (si)
        {
            SetWindowLong(h, GWL_EXSTYLE, estilo | WS_EX_LAYERED | WS_EX_TRANSPARENT);
            SetLayeredWindowAttributes(h, 0, 38, 0x2); // ~15 %
        }
        else
        {
            // Se queda «layered» a opacidad total: quitarlo dejaba la ventana con la imagen
            // atenuada hasta el siguiente dibujo (probado el 14-dic-2026).
            SetLayeredWindowAttributes(h, 0, 255, 0x2);
            SetWindowLong(h, GWL_EXSTYLE, estilo & ~WS_EX_TRANSPARENT);
        }
    }

    public bool DebeVolver(Window w)
    {
        var h = Hwnd(w);
        return (GetAsyncKeyState(0x11) & 0x8000) != 0 || h == IntPtr.Zero || !GetCursorPos(out var p) || !GetWindowRect(h, out var r)
            || p.X < r.L || p.X >= r.R || p.Y < r.T || p.Y >= r.B;
    }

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
