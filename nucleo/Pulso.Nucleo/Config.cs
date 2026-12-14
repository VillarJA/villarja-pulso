using System.Text.Json;
using System.Text.Json.Serialization;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Nucleo;

/// <summary>Preferencias del usuario, en %APPDATA%\VillarJA\Pulso\config.json.</summary>
public sealed class Config
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    static string Archivo => Path.Combine(Rutas.Config, "config.json");

    /// <summary>gota (de serie), pulso o bit.</summary>
    public string Personaje { get; set; } = "gota";
    /// <summary>completa, compacta o minima.</summary>
    public string Vista { get; set; } = "completa";
    public bool SiempreVisible { get; set; } = true;
    public double? X { get; set; }
    public double? Y { get; set; }

    /// <summary>Proveedores apagados (por id). Los demas, encendidos.</summary>
    public List<string> Apagados { get; set; } = [];
    /// <summary>Orden de los proveedores (por id); los que no estan van al final.</summary>
    public List<string> Orden { get; set; } = ["claude", "codex"];

    public bool SondaClaude { get; set; } = true;
    public int MinutosSonda { get; set; } = 5;
    public string ModeloSonda { get; set; } = "sonnet";
    public int MinutosCodex { get; set; } = 3;
    public int DiasHistorial { get; set; } = 90;

    /// <summary>Version 0.1: «solo el muñeco». Se migra a Vista = minima.</summary>
    [JsonPropertyName("SoloMuneco")]
    public bool? SoloMunecoAntiguo { get; set; }

    public OpcionesSonda Sonda => new(SondaClaude, TimeSpan.FromMinutes(Math.Max(1, MinutosSonda)), ModeloSonda);

    public bool Encendido(string id) => !Apagados.Contains(id);

    public static Config Cargar()
    {
        Config c;
        try
        {
            c = File.Exists(Archivo) ? JsonSerializer.Deserialize<Config>(File.ReadAllText(Archivo), Json) ?? new() : new();
        }
        catch (Exception e) { Registro.Escribir("config", e); c = new(); }
        if (c.SoloMunecoAntiguo is true) c.Vista = "minima";
        c.SoloMunecoAntiguo = null;
        if (c.Vista is not ("completa" or "compacta" or "minima")) c.Vista = "completa";
        return c;
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Rutas.Config);
            var tmp = Archivo + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, Archivo, overwrite: true);
        }
        catch (Exception e) { Registro.Escribir("config", e); }
    }
}
