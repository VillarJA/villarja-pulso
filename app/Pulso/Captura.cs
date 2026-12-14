using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso;

/// <summary>
/// Pulso.exe --captura salida.png [--personaje gota|pulso|bit] [--vista completa|compacta|minima]
/// [--medida queda|usado|servicio] [--uso n] [--menu]: dibuja el widget con datos de ejemplo (sin arrancar proveedores ni sondas, sin tocar
/// la configuracion) y guarda un PNG. Sirve para revisar el diseno sin capturar el escritorio.
/// </summary>
static class Captura
{
    static readonly string[] A = Environment.GetCommandLineArgs();
    static string? Valor(string n) { var i = Array.IndexOf(A, n); return i >= 0 && i + 1 < A.Length ? A[i + 1] : null; }

    public static bool Activa => Valor("--captura") is not null;
    public static string? Personaje => Valor("--personaje");
    public static string? Vista => Valor("--vista");
    public static string? Medida => Valor("--medida");
    public static double? Forzado => Valor("--uso") is { } s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    /// <summary>Datos de ejemplo (13-dic-2026): Claude 42 % usado (o el forzado), Codex 12 %.</summary>
    public static Lectura Ejemplo(IProveedor p)
    {
        var ahora = DateTimeOffset.Now;
        var (c, l, falta) = p.Id switch
        {
            "claude" => (Forzado ?? 42, (Forzado ?? 42) / 6, TimeSpan.FromMinutes(125)),
            "codex" => (12.0, 4.0, TimeSpan.FromMinutes(251)),
            _ => (61.0, 20.0, TimeSpan.FromHours(10)),
        };
        var uso = new Uso(new Limite(c, ahora + falta, "5 h"), new Limite(l, ahora.AddDays(3), "semana"), ahora.AddMinutes(-2), "ejemplo");
        return new Lectura(p.Id, p.Nombre, EstadoLectura.Ok, uso);
    }

    /// <summary>Historial de ejemplo de 24 h para la minigrafica (Claude baja y se renueva; Codex casi plano).</summary>
    public static IReadOnlyList<Historial.Punto> HistorialEjemplo()
    {
        var ahora = DateTimeOffset.Now;
        var puntos = new List<Historial.Punto>();
        double[] claude = [0, 4, 9, 15, 22, 30, 38, 46, 3, 8, 14, 20, 27, 33, 38, 42];
        double[] codex = [0, 0, 2, 2, 5, 7, 7, 8, 9, 9, 10, 10, 11, 11, 12, 12];
        for (var i = 0; i < claude.Length; i++)
        {
            var t = ahora.AddHours(-24 + 24.0 * i / (claude.Length - 1)).ToUnixTimeMilliseconds();
            puntos.Add(new Historial.Punto(t, "uso", "claude", claude[i], 5));
            puntos.Add(new Historial.Punto(t, "uso", "codex", codex[i], 3));
        }
        return puntos;
    }

    static void Guardar(Visual v, double ancho, double alto, string ruta, bool fondo = true)
    {
        var bmp = new RenderTargetBitmap((int)(ancho * 2), (int)(alto * 2), 192, 192, PixelFormats.Pbgra32);
        if (fondo)
        {
            var f = new DrawingVisual();
            using (var dc = f.RenderOpen())
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x5B, 0x6E, 0x8C)), null, new Rect(0, 0, bmp.Width, bmp.Height));
            bmp.Render(f);
        }
        bmp.Render(v);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(ruta);
        enc.Save(fs);
    }

    public static void SiSePide(MainWindow w)
    {
        if (Valor("--captura") is not { } ruta) return;
        w.QuitarBandeja();
        if (Array.IndexOf(A, "--menu") >= 0) { CapturarMenu(w, ruta); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            w.Detener();
            w.UpdateLayout();
            var raiz = w.RaizVisual;
            Guardar(w, raiz.ActualWidth + 28, raiz.ActualHeight + 28, ruta);
            // Sin Cerrar(): no se guarda la posicion ni nada de la configuracion.
            Application.Current.Shutdown();
        };
        t.Start();
    }

    /// <summary>--menu: abre el menu y su submenu «Vista» y guarda ruta y ruta-sub.png.</summary>
    static void CapturarMenu(MainWindow w, string ruta)
    {
        var menu = w.Menu;
        var paso = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        t.Tick += (_, _) =>
        {
            paso++;
            if (paso == 1)
            {
                menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Absolute;
                menu.HorizontalOffset = 40;
                menu.VerticalOffset = 40;
                menu.IsOpen = true;
                t.Interval = TimeSpan.FromSeconds(1);
            }
            else if (paso == 2)
            {
                menu.UpdateLayout();
                Guardar(menu, menu.ActualWidth, menu.ActualHeight, ruta, fondo: false);
                if (menu.Items[0] is System.Windows.Controls.MenuItem vista) vista.IsSubmenuOpen = true;
            }
            else
            {
                t.Stop();
                if (menu.Items[0] is System.Windows.Controls.MenuItem vista
                    && vista.Template.FindName("PART_Popup", vista) is System.Windows.Controls.Primitives.Popup pop
                    && pop.Child is FrameworkElement hijo)
                {
                    hijo.UpdateLayout();
                    Guardar(hijo, hijo.ActualWidth, hijo.ActualHeight, Path.ChangeExtension(ruta, null) + "-sub.png", fondo: false);
                }
                Application.Current.Shutdown();
            }
        };
        t.Start();
    }
}

static class Lecturas
{
    public static Lectura Para(IProveedor p, bool captura) => captura ? Captura.Ejemplo(p) : p.Actual;
}
