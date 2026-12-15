using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pulso.Nucleo;
using Forms = System.Windows.Forms;

namespace Pulso;

/// <summary>Ajustes recomendados: proyeccion de agotamiento, pantalla completa, tamaño y atajo.</summary>
public partial class MainWindow
{
    // ---------- proyeccion de agotamiento ----------

    // Memoria corta (ultimos 70 min) del uso de la ventana corta por proveedor, sin releer el historial.
    readonly Dictionary<string, List<(DateTimeOffset t, double usado)>> _reciente = new();
    readonly Dictionary<string, DateTimeOffset> _proyeccionAvisada = new();
    bool _recienteCargado;

    void CargarReciente()
    {
        if (_recienteCargado || Captura.Activa) return;
        _recienteCargado = true;
        foreach (var p in _historial.Desde(DateTimeOffset.Now.AddMinutes(-70)).Where(p => p.Clase == "uso" && p.Proveedor is not null && p.Corta is not null))
            Anotar(p.Proveedor!, p.Cuando, p.Corta!.Value);
    }

    void Anotar(string id, DateTimeOffset t, double usado)
    {
        if (!_reciente.TryGetValue(id, out var l)) _reciente[id] = l = [];
        if (l.Count > 0 && l[^1].t >= t) return;
        l.Add((t, usado));
        var limite = DateTimeOffset.Now.AddMinutes(-70);
        l.RemoveAll(x => x.t < limite);
    }

    /// <summary>A que hora se agotaria a este ritmo (null si llega al reinicio o no hay datos).</summary>
    DateTimeOffset? Agotara(string id, Uso uso)
    {
        if (!_config.Proyeccion) return null;
        if (Captura.Activa)
            return id == "claude" && Captura.Forzado is null ? DateTimeOffset.Now.AddMinutes(95) : null; // ejemplo para revisar el diseño
        if (uso.Corta is not { } c) return null;
        Anotar(id, uso.Leido, c.Usado);
        return _reciente.TryGetValue(id, out var l) ? Proyeccion.Agotamiento(l, c.Reinicia, DateTimeOffset.Now) : null;
    }

    /// <summary>Una notificacion por ventana cuando la proyeccion dice que se agota antes del reinicio.</summary>
    void AvisarProyeccion(string id, string nombre, DateTimeOffset cuando, DateTimeOffset? reinicia)
    {
        if (!_config.Avisos || Captura.Activa || _config.EnSilencio(DateTime.Now) || reinicia is not { } r) return;
        if (_proyeccionAvisada.TryGetValue(id, out var ya) && ya == r) return;
        _proyeccionAvisada[id] = r;
        _bandeja.ShowBalloonTip(6000, $"{nombre}: a este ritmo, sin margen a las {cuando.ToLocalTime():HH:mm}",
            $"Se renueva a las {r.ToLocalTime():HH:mm}. Baja el ritmo o pasa al otro servicio.", Forms.ToolTipIcon.None);
        Asomar(activar: false);
    }

    // ---------- pantalla completa ----------

    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int estado);
    readonly DispatcherTimer _pantalla = new() { Interval = TimeSpan.FromSeconds(5) };
    bool _ocultoPorPantalla;

    void IniciarPantallaCompleta()
    {
        _pantalla.Tick += (_, _) => RevisarPantallaCompleta();
        if (!Captura.Activa) _pantalla.Start();
    }

    /// <summary>
    /// Windows dice si hay una app a pantalla completa (3: Direct3D, 4: presentacion, 2: ocupado a
    /// pantalla completa). Mientras dure, el widget se oculta y luego vuelve solo.
    /// </summary>
    void RevisarPantallaCompleta()
    {
        var llena = _config.OcultarPantallaCompleta && SHQueryUserNotificationState(out var e) == 0 && e is 2 or 3 or 4;
        if (llena && IsVisible && !_ocultoPorPantalla) { _ocultoPorPantalla = true; Hide(); }
        else if (!llena && _ocultoPorPantalla) { _ocultoPorPantalla = false; Show(); AlFondo(); }
    }

    // ---------- tamaño ----------

    void AplicarTamano()
    {
        var s = _config.Tamano / 100.0;
        Muneco.Escala = s;
        Raiz.LayoutTransform = s == 1 ? Transform.Identity : new ScaleTransform(s, s);
    }

    // ---------- atajo global ----------

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    const int IdAtajo = 0x5055; // "PU"
    const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000, VK_P = 0x50;
    bool _atajoRegistrado;

    void IniciarAtajo()
    {
        if (Captura.Activa) return;
        var h = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(h)?.AddHook((IntPtr _, int msg, IntPtr wp, IntPtr _, ref bool manejado) =>
        {
            if (msg == 0x0312 && wp.ToInt32() == IdAtajo) { MostrarUOcultar(); manejado = true; }
            return IntPtr.Zero;
        });
        AplicarAtajo();
    }

    internal void AplicarAtajo()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero) return;
        if (_config.Atajo && !_atajoRegistrado)
        {
            _atajoRegistrado = RegisterHotKey(h, IdAtajo, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_P);
            if (!_atajoRegistrado) Registro.Escribir("atajo", "Ctrl+Alt+P ya lo usa otra aplicacion");
        }
        else if (!_config.Atajo && _atajoRegistrado) { UnregisterHotKey(h, IdAtajo); _atajoRegistrado = false; }
    }

    internal bool AtajoOcupado => _config.Atajo && !_atajoRegistrado;

    /// <summary>Ctrl+Alt+P: si esta oculto o detras, se asoma; si ya esta delante, se oculta.</summary>
    void MostrarUOcultar()
    {
        _ocultoPorPantalla = false;
        if (IsVisible && (EnPrimerPlano || !Detras)) Hide();
        else Asomar(activar: true);
    }
}
