using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace Pulso;

/// <summary>Preferencias del usuario, en %APPDATA%\VillarJA\Pulso\config.json.</summary>
public sealed class Config
{
    public static readonly string Carpeta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VillarJA", "Pulso");
    /// <summary>Datos que escribe la linea de estado de Claude Code (local, no se sincroniza).</summary>
    public static readonly string CarpetaDatos = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VillarJA", "Pulso");
    static readonly string Archivo = Path.Combine(Carpeta, "config.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>gota (de serie), pulso o bit.</summary>
    public string Personaje { get; set; } = "gota";
    public bool SiempreVisible { get; set; } = true;
    public bool SoloMuneco { get; set; }
    public double? X { get; set; }
    public double? Y { get; set; }
    public int MinutosCodex { get; set; } = 3;

    public static Config Cargar()
    {
        try
        {
            if (File.Exists(Archivo))
                return JsonSerializer.Deserialize<Config>(File.ReadAllText(Archivo)) ?? new Config();
        }
        catch (Exception e) { Registro.Escribir("config", e); }
        return new Config();
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            var tmp = Archivo + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, Archivo, overwrite: true);
        }
        catch (Exception e) { Registro.Escribir("config", e); }
    }

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IniciaConWindows
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run);
            return k?.GetValue("VillarJA Pulso") is string;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Run);
            if (value) k.SetValue("VillarJA Pulso", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("VillarJA Pulso", throwOnMissingValue: false);
        }
    }
}

/// <summary>Registro de errores minimo, para diagnosticar sin consola.</summary>
public static class Registro
{
    static readonly object Cerrojo = new();

    public static void Escribir(string donde, Exception e)
    {
        try
        {
            lock (Cerrojo)
            {
                Directory.CreateDirectory(Config.CarpetaDatos);
                var ruta = Path.Combine(Config.CarpetaDatos, "pulso.log");
                if (File.Exists(ruta) && new FileInfo(ruta).Length > 256 * 1024) File.Delete(ruta);
                File.AppendAllText(ruta, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{donde}] {e.GetType().Name}: {e.Message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
