using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Pulso;

/// <summary>
/// Transparencia por pixel compuesta por DWM en la GPU. Con AllowsTransparency=True, WPF usa una
/// ventana en capas y copia la ventana entera en cada fotograma de una animacion (medido: 8,5 % de
/// un nucleo solo por la respiracion). Extendiendo el marco de DWM a toda la ventana y dejando el
/// fondo transparente, solo se compone lo que cambia.
/// </summary>
static class Vidrio
{
    [StructLayout(LayoutKind.Sequential)]
    struct Margenes { public int Izq, Der, Arr, Aba; }

    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margenes m);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int valor, int tam);

    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWA_BORDER_COLOR = 34;
    const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    const int DWMWCP_DONOTROUND = 1;
    const int DWMSBT_NONE = 1;
    const int DWMWA_COLOR_NONE = unchecked((int)0xFFFFFFFE);

    /// <summary>Barra de titulo oscura (Windows 10 20H1+ / 11) para las ventanas normales.</summary>
    public static void TituloOscuro(Window w)
    {
        var h = new WindowInteropHelper(w).EnsureHandle();
        int si = 1;
        DwmSetWindowAttribute(h, 20, ref si, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE
        int borde = 0x001C1C1C;                  // COLORREF 0x00BBGGRR
        DwmSetWindowAttribute(h, 35, ref borde, 4); // DWMWA_CAPTION_COLOR
    }

    public static void Aplicar(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (HwndSource.FromHwnd(h) is { CompositionTarget: { } ct }) ct.BackgroundColor = Colors.Transparent;
        var m = new Margenes { Izq = -1, Der = -1, Arr = -1, Aba = -1 };
        DwmExtendFrameIntoClientArea(h, ref m);
        int v = DWMWCP_DONOTROUND; DwmSetWindowAttribute(h, DWMWA_WINDOW_CORNER_PREFERENCE, ref v, 4);
        v = DWMWA_COLOR_NONE; DwmSetWindowAttribute(h, DWMWA_BORDER_COLOR, ref v, 4);
        v = DWMSBT_NONE; DwmSetWindowAttribute(h, DWMWA_SYSTEMBACKDROP_TYPE, ref v, 4);
    }
}
