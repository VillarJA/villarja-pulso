using System;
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
/// [--uso n]: dibuja el widget con datos de ejemplo (sin arrancar proveedores ni sondas, sin tocar
/// la configuracion) y guarda un PNG. Sirve para revisar el diseno sin capturar el escritorio.
/// </summary>
static class Captura
{
    static readonly string[] A = Environment.GetCommandLineArgs();
    static string? Valor(string n) { var i = Array.IndexOf(A, n); return i >= 0 && i + 1 < A.Length ? A[i + 1] : null; }

    public static bool Activa => Valor("--captura") is not null;
    public static string? Personaje => Valor("--personaje");
    public static string? Vista => Valor("--vista");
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

    public static void SiSePide(MainWindow w)
    {
        if (Valor("--captura") is not { } ruta) return;
        w.QuitarBandeja();
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            w.Detener();
            w.UpdateLayout();
            var raiz = w.RaizVisual;
            var bmp = new RenderTargetBitmap((int)(raiz.ActualWidth * 2 + 56), (int)(raiz.ActualHeight * 2 + 56), 192, 192, PixelFormats.Pbgra32);
            var fondo = new DrawingVisual();
            using (var dc = fondo.RenderOpen())
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x5B, 0x6E, 0x8C)), null, new Rect(0, 0, bmp.Width, bmp.Height));
            bmp.Render(fondo);
            bmp.Render(w);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var fs = File.Create(ruta)) enc.Save(fs);
            // Sin Cerrar(): no se guarda la posicion ni nada de la configuracion.
            Application.Current.Shutdown();
        };
        t.Start();
    }
}

static class Lecturas
{
    public static Lectura Para(IProveedor p, bool captura) => captura ? Captura.Ejemplo(p) : p.Actual;
}
