using System;
using Microsoft.Win32;
using Pulso.Nucleo;

namespace Pulso;

/// <summary>«Iniciar con Windows»: entrada en HKCU\...\Run (sin permisos de administrador).</summary>
static class Inicio
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Nombre = "VillarJA Pulso";

    public static bool ConWindows
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run);
            return k?.GetValue(Nombre) is string;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Run);
            if (value) k.SetValue(Nombre, $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue(Nombre, throwOnMissingValue: false);
        }
    }

    /// <summary>Si el arranque con Windows aun lanza vigilar.ps1 (rama del PR #1), lanza Pulso.exe.</summary>
    public static void QuitarVigilar()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run, writable: true);
            if (RestosVigilar.ArranqueCorregido(k?.GetValue(Nombre) as string, Environment.ProcessPath ?? "") is not { } nuevo) return;
            k!.SetValue(Nombre, nuevo);
            Registro.Escribir("inicio", "Iniciar con Windows lanzaba vigilar.ps1: ahora lanza Pulso.exe");
        }
        catch (Exception e) { Registro.Escribir("inicio", e); }
    }
}
