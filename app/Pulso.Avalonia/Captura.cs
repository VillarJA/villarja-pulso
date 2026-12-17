using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>
/// Pulso.Avalonia --captura salida.png [--vista …] [--personaje …] [--medida …] [--tamano …] [--uso n]:
/// los mismos argumentos que la WPF. Dibuja el widget con los datos de ejemplo del nucleo (sin
/// proveedores ni sondas, sin tocar la configuracion) y guarda un PNG a 2x, para comparar las dos
/// interfaces lado a lado. --estres N, como en la WPF, para buscar fugas.
/// </summary>
static class Captura
{
    /// <summary>Los argumentos (las pruebas de interfaz los ponen sin lanzar un proceso).</summary>
    internal static string[] A { get; set; } = Environment.GetCommandLineArgs();
    static string? Valor(string n) { var i = Array.IndexOf(A, n); return i >= 0 && i + 1 < A.Length ? A[i + 1] : null; }

    public static bool Activa => Valor("--captura") is not null;
    public static string? Personaje => Valor("--personaje");
    public static string? Vista => Valor("--vista");
    public static string? Medida => Valor("--medida");
    public static int? Tamano => int.TryParse(Valor("--tamano"), out var t) ? t : null;
    public static double? Forzado => Valor("--uso") is { } s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    public static void SiSePide(MainWindow w)
    {
        if (Valor("--captura") is not { } ruta) return;
        if (Valor("--estres") is { } seg) { Estres(w, int.Parse(seg), ruta); return; }
        if (Valor("--ventana") is { } cual) { CapturarVentana(w, cual, ruta); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            w.Detener();
            // El mismo fondo azul gris que las capturas de la WPF.
            w.Background = new SolidColorBrush(Color.FromRgb(0x5B, 0x6E, 0x8C));
            Dispatcher.UIThread.Post(() =>
            {
                // Pase lo que pase, la captura termina (y con codigo 1 si fallo): quien la espera no
                // se queda colgado (revision de Codex, B3).
                try
                {
                    var tam = w.ClientSize;
                    using var bmp = new RenderTargetBitmap(new PixelSize((int)(tam.Width * 2), (int)(tam.Height * 2)), new Vector(192, 192));
                    bmp.Render(w);
                    // Avalonia 12 marca obsoleto Save(Stream) a favor de BitmapEncoderOptions (abstracta,
                    // sin documentar aun); sigue funcionando. Cambiarlo cuando haya una opcion PNG publica.
#pragma warning disable CS0618
                    using (var fs = File.Create(ruta)) bmp.Save(fs);
#pragma warning restore CS0618
                }
                catch (Exception e) { Registro.Escribir("captura", e); Environment.ExitCode = 1; }
                finally { w.Cerrar(); }
            }, DispatcherPriority.Background);
        };
        t.Start();
    }

    /// <summary>--ventana ajustes|historial: abre esa ventana y guarda su contenido (como la WPF).</summary>
    static void CapturarVentana(MainWindow w, string cual, string ruta)
    {
        if (cual == "historial") w.AbrirHistorial(); else if (cual == "acerca") w.AbrirAcerca(); else w.AbrirAjustes();
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            try
            {
                if (Avalonia.Application.Current?.ApplicationLifetime is not Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime vida)
                    throw new InvalidOperationException("Sin ventanas de escritorio");
                var v = vida.Windows.First(x => x != w);
                var tam = v.ClientSize;
                using var bmp = new RenderTargetBitmap(new PixelSize((int)(tam.Width * 2), (int)(tam.Height * 2)), new Vector(192, 192));
                bmp.Render(v);
#pragma warning disable CS0618
                using (var fs = File.Create(ruta)) bmp.Save(fs);
#pragma warning restore CS0618
            }
            catch (Exception e) { Registro.Escribir("captura", e); Environment.ExitCode = 1; }
            finally { w.Cerrar(); }
        };
        t.Start();
    }

    static void Estres(MainWindow w, int segundos, string ruta)
    {
        var vistas = Config.Vistas;
        var personajes = Av.Personaje.Todos;
        var inicio = DateTime.Now;
        var i = 0;
        var csv = new System.Text.StringBuilder("segundo;gestionada_mb;privada_mb;trabajo_mb\n");
        void Medir()
        {
            var p = System.Diagnostics.Process.GetCurrentProcess();
            csv.Append(FormattableString.Invariant($"{(int)(DateTime.Now - inicio).TotalSeconds};{GC.GetTotalMemory(false) / 1048576.0:0.0};{p.PrivateMemorySize64 / 1048576.0:0.0};{p.WorkingSet64 / 1048576.0:0.0}\n"));
        }
        Medir();
        var cambio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        var medida = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        cambio.Tick += (_, _) => { w.ProbarCambio(vistas[i % vistas.Length], personajes[i % personajes.Length], personajes[(i + 1) % personajes.Length]); i++; };
        medida.Tick += (_, _) =>
        {
            Medir();
            if ((DateTime.Now - inicio).TotalSeconds < segundos) return;
            cambio.Stop(); medida.Stop();
            w.ProbarCambio("duo", "gota", "gota");
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            Medir();
            csv.Append($"# cambios: {i}\n");
            try { File.WriteAllText(ruta, csv.ToString()); }
            catch (Exception e) { Registro.Escribir("captura", e); Environment.ExitCode = 1; }
            finally { w.Cerrar(); }
        };
        cambio.Start(); medida.Start();
    }
}
