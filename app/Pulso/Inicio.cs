using System;
using Microsoft.Win32;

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
}
