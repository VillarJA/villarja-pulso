using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Pulso.Nucleo;

namespace Pulso.Av;

public partial class App : Application
{
    Mutex? _unico;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime d) { base.OnFrameworkInitializationCompleted(); return; }
        // Una sola instancia, y el mismo nombre que la WPF: las dos comparten la configuracion y no
        // pueden estar abiertas a la vez (revision de Codex, B2). Las capturas y las instancias
        // aisladas (PULSO_DATOS/PULSO_CONFIG) si pueden.
        var primero = true;
        if (!Captura.Activa && !Rutas.Aislada) _unico = new Mutex(true, @"Local\VillarJA.Pulso", out primero);
        if (!primero) { d.Shutdown(); return; }
        Dispatcher_Errores();

        var w = new MainWindow();
        if (!Captura.Activa) w.Bandeja = CrearBandeja(w);
        d.MainWindow = w;
        d.Exit += (_, _) => _unico?.Dispose();
        w.Show();
        Captura.SiSePide(w);
        base.OnFrameworkInitializationCompleted();
    }

    static void Dispatcher_Errores()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, a) => { if (a.ExceptionObject is Exception x) Registro.Escribir("app", x); };
        Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (_, a) => { Registro.Escribir("ui", a.Exception); a.Handled = true; };
    }

    /// <summary>Icono en la bandeja (Windows), en la barra de menus (macOS) o StatusNotifierItem (Linux).</summary>
    static TrayIcon CrearBandeja(MainWindow w)
    {
        using var s = AssetLoader.Open(new Uri("avares://Pulso.Avalonia/Assets/pulso.ico"));
        var menu = new NativeMenu();
        var mostrar = new NativeMenuItem("Mostrar u ocultar");
        mostrar.Click += (_, _) => w.MostrarUOcultar();
        var salir = new NativeMenuItem("Salir");
        salir.Click += (_, _) => w.Cerrar();
        menu.Items.Add(mostrar);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(salir);
        var t = new TrayIcon { Icon = new WindowIcon(s), ToolTipText = "Villar JA Pulso", Menu = menu, IsVisible = true };
        t.Clicked += (_, _) => { w.Show(); w.Activate(); };
        TrayIcon.SetIcons(Current!, [t]);
        return t;
    }
}
