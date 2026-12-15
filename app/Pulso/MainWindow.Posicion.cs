using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// Donde vive el widget respecto a las demas ventanas (docs/diseno/posicion.md).
/// «detras» (de serie): al fondo, nunca tapa una ventana; se asoma con Ctrl+Alt+P, la bandeja o un
/// aviso, y vuelve atras al usar otra ventana. «encima»: por encima de todo. Y, si se pide,
/// «apartarse»: cuando esta delante y el raton pasa por encima, se vuelve casi transparente y los
/// clics atraviesan; con Ctrl se puede usar.
/// </summary>
public partial class MainWindow
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr despues, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int indice);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int indice, int valor);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint color, byte alfa, uint flags);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Punto p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect32 r);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    // WPF puede dar IsActive = true sin que Windows le haya dado el foco (al arrancar desde otra
    // app): se pregunta a Windows cual esta de verdad en primer plano.
    bool EnPrimerPlano => Hwnd != IntPtr.Zero && GetForegroundWindow() == Hwnd;
    // El estado del teclado de WPF no se actualiza sin foco: se pregunta a Windows.
    static bool CtrlPulsado => (GetAsyncKeyState(0x11) & 0x8000) != 0;
    [StructLayout(LayoutKind.Sequential)] struct Punto { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect32 { public int L, T, R, B; }

    static readonly IntPtr HWND_TOPMOST = new(-1), HWND_NOTOPMOST = new(-2), HWND_BOTTOM = new(1);
    const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_NOOWNERZORDER = 0x200;
    const uint QUIETO = SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_NOOWNERZORDER;
    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000;
    const uint LWA_ALPHA = 0x2;

    // Asomado y sin usarse (no es la ventana en primer plano): a los 10 s vuelve atras.
    readonly DispatcherTimer _asomo = new() { Interval = TimeSpan.FromSeconds(10) };
    // Solo corre mientras esta apartado: mira si el raton salio o se pulso Ctrl.
    readonly DispatcherTimer _apartado = new() { Interval = TimeSpan.FromMilliseconds(150) };
    bool _asomado, _estaApartado, _posicionLista;

    IntPtr Hwnd => new WindowInteropHelper(this).Handle;
    bool Detras => _config.Posicion == "detras" && !Captura.Activa;

    void IniciarPosicion()
    {
        if (_posicionLista) return;
        _posicionLista = true;
        _asomo.Tick += (_, _) => { _asomo.Stop(); if (!EnPrimerPlano) { _asomado = false; AlFondo(); } };
        _apartado.Tick += (_, _) => RevisarApartado();
        // Al usar otra ventana, vuelve atras.
        Deactivated += (_, _) => { _asomado = false; AlFondo(); };
        MouseEnter += (_, _) => Apartarse();
        AplicarPosicion();
    }

    void AplicarPosicion()
    {
        _asomo.Stop();
        _asomado = false;
        Volver();
        Topmost = !Detras;
        AlFondo();
        AplicarAcoplado();
    }


    /// <summary>Al fondo de todas las ventanas (en modo «detras»), sin tocar el foco.</summary>
    void AlFondo()
    {
        if (!Detras || _asomado || EnPrimerPlano || Hwnd == IntPtr.Zero) return;
        SetWindowPos(Hwnd, HWND_BOTTOM, 0, 0, 0, 0, QUIETO);
    }

    /// <summary>
    /// Delante de las demas ventanas. Con «activar» (atajo, bandeja) toma el foco y vuelve atras al
    /// usar otra ventana; sin el (un aviso) no interrumpe lo que se esta escribiendo. Si no se usa,
    /// a los 10 s vuelve atras. Al abrirse no roba el foco (ShowActivated=False en el XAML).
    /// </summary>
    internal void Asomar(bool activar)
    {
        if (Captura.Activa) return;
        _ocultoPorPantalla = false;
        if (!IsVisible) Show();
        if (Detras && Hwnd != IntPtr.Zero)
        {
            _asomado = true;
            // Topmost y en seguida no: queda arriba de las ventanas normales sin quedarse fijo.
            SetWindowPos(Hwnd, HWND_TOPMOST, 0, 0, 0, 0, QUIETO);
            SetWindowPos(Hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, QUIETO);
            // Si no se usa (o Windows no le dio el foco), a los 10 s vuelve atras.
            _asomo.Stop(); _asomo.Start();
        }
        if (activar) Activate();
    }

    // ---------- apartarse al pasar el raton (opcional) ----------

    bool Delante => !Detras || _asomado || EnPrimerPlano;

    void Apartarse()
    {
        if (!_config.Apartarse || _estaApartado || !Delante || Captura.Activa || Hwnd == IntPtr.Zero) return;
        if (CtrlPulsado || ContextMenu?.IsOpen == true) return;
        var estilo = GetWindowLong(Hwnd, GWL_EXSTYLE);
        SetWindowLong(Hwnd, GWL_EXSTYLE, estilo | WS_EX_LAYERED | WS_EX_TRANSPARENT);
        SetLayeredWindowAttributes(Hwnd, 0, 38, LWA_ALPHA); // ~15 %
        _estaApartado = true;
        _apartado.Start();
    }

    void RevisarApartado()
    {
        if (CtrlPulsado || !GetCursorPos(out var p) || !GetWindowRect(Hwnd, out var r) || p.X < r.L || p.X >= r.R || p.Y < r.T || p.Y >= r.B)
            Volver();
    }

    /// <summary>Deja de estar apartado: opaco y vuelve a recibir los clics.</summary>
    void Volver()
    {
        _apartado.Stop();
        if (!_estaApartado || Hwnd == IntPtr.Zero) return;
        _estaApartado = false;
        // Se queda «layered» a opacidad total y solo deja de ser transparente a los clics: quitar
        // el estilo layered puede dejar la imagen atenuada hasta el siguiente dibujo.
        SetLayeredWindowAttributes(Hwnd, 0, 255, LWA_ALPHA);
        var estilo = GetWindowLong(Hwnd, GWL_EXSTYLE);
        SetWindowLong(Hwnd, GWL_EXSTYLE, estilo & ~WS_EX_TRANSPARENT);
    }
}
