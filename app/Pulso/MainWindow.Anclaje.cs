using System;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Pulso.Nucleo;
using Forms = System.Windows.Forms;

namespace Pulso;

/// <summary>
/// Anclar a una esquina (docs/diseno/propuestas.md): con Esquina puesta, el widget vuelve a esa
/// esquina del area de trabajo de su monitor al cambiar de monitor, de resolucion, de barra de
/// tareas o de vista (cambia su tamaño). Al arrastrarlo se ancla a la esquina mas cercana.
/// </summary>
public partial class MainWindow
{
    bool _anclajeListo;

    void IniciarAnclaje()
    {
        if (_anclajeListo) return;
        _anclajeListo = true;
        SizeChanged += (_, _) => { if (_config.Esquina != "" && !Acoplado) Anclar(); };
        SystemEvents.DisplaySettingsChanged += AlCambiarPantalla;
        SystemParameters.StaticPropertyChanged += AlCambiarParametro;
        Closed += (_, _) =>
        {
            SystemEvents.DisplaySettingsChanged -= AlCambiarPantalla;
            SystemParameters.StaticPropertyChanged -= AlCambiarParametro;
        };
    }

    void AlCambiarPantalla(object? s, EventArgs e) => Dispatcher.BeginInvoke(Colocar);
    void AlCambiarParametro(object? s, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea)) Dispatcher.BeginInvoke(Colocar);
    }

    /// <summary>Area de trabajo del monitor donde esta, en DIP.</summary>
    Rect AreaDeTrabajo()
    {
        var pantalla = Hwnd != IntPtr.Zero ? Forms.Screen.FromHandle(Hwnd) : Forms.Screen.PrimaryScreen!;
        var a = pantalla.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        return new Rect(a.Left / dpi.DpiScaleX, a.Top / dpi.DpiScaleY, a.Width / dpi.DpiScaleX, a.Height / dpi.DpiScaleY);
    }

    void Anclar()
    {
        if (_config.Esquina == "" || Acoplado || ActualWidth <= 0) return;
        var a = AreaDeTrabajo();
        var (x, y) = Anclaje.Posicion(_config.Esquina, a.X, a.Y, a.Width, a.Height, ActualWidth, ActualHeight);
        Left = x; Top = y;
    }

    string EsquinaMasCercana()
    {
        var a = AreaDeTrabajo();
        return Anclaje.MasCercana(a.X, a.Y, a.Width, a.Height, Left, Top, ActualWidth, ActualHeight);
    }
}
