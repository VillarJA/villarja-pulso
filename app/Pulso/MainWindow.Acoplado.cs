using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>
/// «Acoplado a un borde» (docs/diseno/posicion.md): una franja de lado a lado del monitor, abajo
/// (sobre la barra de tareas) o arriba, registrada como barra de escritorio de Windows (appbar):
/// Windows reserva ese espacio, las ventanas maximizadas se paran antes y nada la tapa. Lleva por
/// servicio el personaje a 28 px, nombre, cifra y barra, y al final el aviso de proyeccion.
/// </summary>
public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)] struct Rect32b { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)]
    struct DatosBarra { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage, uEdge; public Rect32b rc; public IntPtr lParam; }
    [StructLayout(LayoutKind.Sequential)]
    struct InfoMonitor { public int cbSize; public Rect32b rcMonitor, rcWork; public uint dwFlags; }
    [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint mensaje, ref DatosBarra datos);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string nombre);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr monitor, ref InfoMonitor info);
    const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3, ABE_TOP = 1, ABE_BOTTOM = 3;
    const int ABN_POSCHANGED = 1, ABN_FULLSCREENAPP = 2;

    /// <summary>Alto de la franja en DIP al 100 % (se escala con «Tamaño»).</summary>
    const double AltoFranja = 44;
    uint _mensajeBarra;
    bool _esBarra, _ganchoBarra;
    Effect? _sombra;
    TextBlock? _avisoFranja;

    bool Acoplado => _config.Posicion == "acoplado" && !Captura.Activa;
    /// <summary>La franja se dibuja acoplada o en una captura con --vista franja.</summary>
    bool EsFranja => _config.Posicion == "acoplado" || _config.Vista == "franja";

    /// <summary>Entra o sale del modo acoplado segun la configuracion.</summary>
    void AplicarAcoplado()
    {
        if (Acoplado) Acoplar();
        else if (_esBarra) Desacoplar();
    }

    void Acoplar()
    {
        if (Hwnd == IntPtr.Zero) return;
        if (!_ganchoBarra)
        {
            _mensajeBarra = RegisterWindowMessage("VillarJA.Pulso.Barra");
            HwndSource.FromHwnd(Hwnd)?.AddHook(AlMensajeBarra);
            // Se cierre como se cierre (Salir, Alt+F4, apagar), la franja se devuelve a Windows.
            Closed += (_, _) => Soltar();
            _ganchoBarra = true;
        }
        _sombra ??= Panel.Effect;
        Panel.Effect = null;
        Raiz.Margin = new Thickness(0);
        Panel.CornerRadius = new CornerRadius(0);
        SizeToContent = SizeToContent.Manual;
        if (!_esBarra)
        {
            var d = Datos();
            d.uCallbackMessage = _mensajeBarra;
            SHAppBarMessage(ABM_NEW, ref d);
            _esBarra = true;
        }
        Topmost = true;
        Ubicar();
    }

    DatosBarra Datos() => new() { cbSize = Marshal.SizeOf<DatosBarra>(), hWnd = Hwnd, uEdge = _config.Borde == "arriba" ? ABE_TOP : ABE_BOTTOM };

    /// <summary>Pide a Windows la franja del borde del monitor donde esta, y se pone ahi.</summary>
    void Ubicar()
    {
        if (!_esBarra) return;
        var info = new InfoMonitor { cbSize = Marshal.SizeOf<InfoMonitor>() };
        if (!GetMonitorInfo(MonitorFromWindow(Hwnd, 1 /* MONITOR_DEFAULTTOPRIMARY */), ref info)) return;
        var alto = (int)Math.Round(AltoFranja * VisualTreeHelper.GetDpi(this).DpiScaleY * _config.Tamano / 100.0);
        var d = Datos();
        d.rc = info.rcMonitor;
        Ajustar(ref d, alto);
        SHAppBarMessage(ABM_QUERYPOS, ref d);   // Windows la mueve si ya hay otra barra (la de tareas) en ese borde
        Ajustar(ref d, alto);
        SHAppBarMessage(ABM_SETPOS, ref d);
        SetWindowPos(Hwnd, HWND_TOPMOST, d.rc.L, d.rc.T, d.rc.R - d.rc.L, d.rc.B - d.rc.T, SWP_NOACTIVATE);
    }

    void Ajustar(ref DatosBarra d, int alto)
    {
        if (d.uEdge == ABE_TOP) d.rc.B = d.rc.T + alto; else d.rc.T = d.rc.B - alto;
    }

    void Desacoplar()
    {
        Soltar();
        if (_sombra is not null) Panel.Effect = _sombra;
        Raiz.Margin = new Thickness(14);
        SizeToContent = SizeToContent.WidthAndHeight;
        AplicarPosicion();
        ArmarVista();
        Dispatcher.BeginInvoke(Colocar);
    }

    /// <summary>Devuelve a Windows el espacio reservado. Siempre al salir del modo o de la app.</summary>
    void Soltar()
    {
        if (!_esBarra) return;
        var d = Datos();
        SHAppBarMessage(ABM_REMOVE, ref d);
        _esBarra = false;
    }

    IntPtr AlMensajeBarra(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool manejado)
    {
        if (_mensajeBarra == 0 || msg != (int)_mensajeBarra || !_esBarra) return IntPtr.Zero;
        switch (wp.ToInt32())
        {
            // Cambio la barra de tareas, otra barra o la resolucion: volver a pedir el sitio.
            case ABN_POSCHANGED: Ubicar(); break;
            // Una app a pantalla completa: la franja se aparta; al salir, vuelve.
            case ABN_FULLSCREENAPP:
                if (lp != IntPtr.Zero) { Topmost = false; SetWindowPos(Hwnd, HWND_BOTTOM, 0, 0, 0, 0, QUIETO); }
                else { Topmost = true; Ubicar(); }
                break;
        }
        manejado = true;
        return IntPtr.Zero;
    }

    // Franja: «PULSO» y, por servicio, personaje de 28 px, nombre, cifra y barra; al final, el aviso.
    FrameworkElement VistaFranja(IReadOnlyList<Nucleo.Proveedores.IProveedor> provs)
    {
        var raiz = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        raiz.Children.Add(new TextBlock
        {
            Text = "PULSO", FontFamily = (FontFamily)FindResource("Display"), FontSize = 12, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("TextoFuerte"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0),
        });
        foreach (var p in provs)
        {
            raiz.Children.Add(Divisor());
            var mu = NuevoMuneco(28);
            mu.VerticalAlignment = VerticalAlignment.Center;
            mu.Margin = new Thickness(10, 0, 8, 0);
            var me = new Medidor { Disposicion = Disposicion.Franja, Width = 170, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            raiz.Children.Add(mu);
            raiz.Children.Add(me);
            _tarjetas.Add(new Tarjeta(p, mu, me));
        }
        _avisoFranja = new TextBlock { FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
        raiz.Children.Add(_avisoFranja);
        return raiz;
    }
}
