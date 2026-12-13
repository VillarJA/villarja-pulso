using System;
using System.Threading;
using System.Windows;

namespace Pulso;

public partial class App : Application
{
    Mutex? _unico;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Una sola instancia: si ya corre, no se abre otra.
        _unico = new Mutex(true, @"Local\VillarJA.Pulso", out var primero);
        if (!primero)
        {
            Shutdown();
            return;
        }
        DispatcherUnhandledException += (_, a) => { Registro.Escribir("ui", a.Exception); a.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => { if (a.ExceptionObject is Exception x) Registro.Escribir("app", x); };
        base.OnStartup(e);
        new MainWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _unico?.Dispose();
        base.OnExit(e);
    }
}
