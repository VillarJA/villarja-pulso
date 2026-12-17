using System;
using System.Threading;
using System.Windows;
using Pulso.Nucleo;

namespace Pulso;

public partial class App : Application
{
    Mutex? _unico;

    protected override void OnStartup(StartupEventArgs e)
    {
        // --cerrar: pide al Pulso abierto desde esta carpeta que se cierre y espera (desinstalador e
        // instalador). No abre nada.
        if (Array.IndexOf(e.Args, "--cerrar") >= 0)
        {
            Cierre.Pedir(TimeSpan.FromSeconds(10));
            Shutdown();
            return;
        }
        // Una sola instancia: si ya corre, no se abre otra.
        // Las capturas (--captura) pueden correr junto al widget abierto.
        var primero = true;
        if (Array.IndexOf(e.Args, "--captura") < 0 && !Rutas.Aislada) _unico = new Mutex(true, @"Local\VillarJA.Pulso", out primero);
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
