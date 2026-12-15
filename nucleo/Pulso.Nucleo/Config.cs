using System.Text.Json;
using System.Text.Json.Serialization;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Nucleo;

/// <summary>Preferencias del usuario, en %APPDATA%\VillarJA\Pulso\config.json.</summary>
public sealed class Config
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    static string Archivo => Path.Combine(Rutas.Config, "config.json");

    /// <summary>Personaje de serie: gota, pulso o bit.</summary>
    public string Personaje { get; set; } = "gota";
    /// <summary>Personaje propio de un proveedor (id → personaje); si no esta, el de serie.</summary>
    public Dictionary<string, string> Personajes { get; set; } = new();
    /// <summary>duo, lista, tira, compacta o minima.</summary>
    public string Vista { get; set; } = "duo";
    /// <summary>La vista a la que vuelve el doble clic desde «minima».</summary>
    public string VistaAnterior { get; set; } = "duo";
    /// <summary>queda, usado o servicio (cada uno como en su propia app).</summary>
    public string Medida { get; set; } = "queda";
    /// <summary>
    /// detras (de serie): al fondo, nunca tapa una ventana; se asoma con el atajo, la bandeja o un
    /// aviso. encima: por encima de todo. acoplado: franja reservada en un borde (Borde), como la
    /// barra de tareas. Sustituye a «SiempreVisible» (0.9).
    /// </summary>
    public string Posicion { get; set; } = "detras";
    public static readonly string[] Posiciones = ["detras", "encima", "acoplado"];
    /// <summary>Borde de la franja acoplada: abajo (sobre la barra de tareas) o arriba.</summary>
    public string Borde { get; set; } = "abajo";

    /// <summary>Horario sin avisos (opcional): apagado de serie, los avisos siempre salen.</summary>
    public bool HorarioSinAvisos { get; set; }
    /// <summary>Desde que hora (0-23) no avisar, si HorarioSinAvisos.</summary>
    public int SinAvisosDesde { get; set; } = 22;
    /// <summary>Hasta que hora (0-23) no avisar, si HorarioSinAvisos.</summary>
    public int SinAvisosHasta { get; set; } = 7;
    /// <summary>Esquina a la que vuelve (Anclaje.Esquinas) o vacio: donde se deje.</summary>
    public string Esquina { get; set; } = "";

    /// <summary>Ahora no hay que avisar (horario sin avisos activo y dentro de su franja).</summary>
    public bool EnSilencio(DateTime hora) => HorarioSinAvisos && Silencio.Ahora(hora, SinAvisosDesde, SinAvisosHasta);

    /// <summary>Lo que se ve marcado en Ajustes y en el menu: detras, encima, abajo o arriba.</summary>
    public string PosicionVisible() => Posicion == "acoplado" ? Borde : Posicion;

    /// <summary>De lo elegido en Ajustes o el menu (detras, encima, abajo, arriba) a la configuracion.</summary>
    public void ElegirPosicion(string id)
    {
        if (id is "abajo" or "arriba") { Posicion = "acoplado"; Borde = id; }
        else if (Array.IndexOf(Posiciones, id) >= 0) Posicion = id;
    }
    /// <summary>Una vez al dia, mirar en GitHub si hay una version nueva (docs/diseno/actualizar.md).</summary>
    public bool BuscarActualizaciones { get; set; } = true;
    /// <summary>Cuando se miro por ultima vez (una vez al dia, aunque se reinicie Pulso).</summary>
    public DateTimeOffset? UltimaBusqueda { get; set; }
    /// <summary>La ultima version de la que ya se aviso (para no repetir el aviso).</summary>
    public string? VersionAvisada { get; set; }
    /// <summary>Delante y con el raton encima: casi transparente y los clics atraviesan (Ctrl para usarlo).</summary>
    public bool Apartarse { get; set; }
    /// <summary>Aviso (rojo y notificacion) cuando lo que queda baja de este %.</summary>
    public int Umbral { get; set; } = 30;
    /// <summary>Notificacion de Windows al cruzar el umbral, al agotarse y al volver.</summary>
    public bool Avisos { get; set; } = true;
    /// <summary>opaco, medio o vidrio (transparencia del panel).</summary>
    public string Opacidad { get; set; } = "opaco";
    /// <summary>Mostrar «a este ritmo, sin margen a las HH:mm» y avisar una vez por ventana.</summary>
    public bool Proyeccion { get; set; } = true;
    /// <summary>Ocultar el widget mientras una app esta en pantalla completa (video, juego, presentacion).</summary>
    public bool OcultarPantallaCompleta { get; set; } = true;
    /// <summary>Escala del widget en % (80, 100, 125 o 150).</summary>
    public int Tamano { get; set; } = 100;
    /// <summary>Atajo global Ctrl+Alt+P para mostrar u ocultar.</summary>
    public bool Atajo { get; set; } = true;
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

    /// <summary>Alias o id de modelo (sonnet, haiku, claude-sonnet-5-5, opus[1m]…): letras, cifras, «.-_[]».</summary>
    public static bool ModeloValido(string? m) =>
        !string.IsNullOrEmpty(m) && m.Length <= 64 && m.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '-' or '_' or '[' or ']');

    public static readonly string[] Vistas = ["duo", "lista", "tira", "compacta", "minima"];

    public OpcionesSonda Sonda => new(SondaClaude, TimeSpan.FromMinutes(Math.Max(1, MinutosSonda)), ModeloSonda);

    public bool Encendido(string id) => !Apagados.Contains(id);

    public string PersonajeDe(string proveedor) =>
        Personajes.TryGetValue(proveedor, out var p) && !string.IsNullOrEmpty(p) ? p : Personaje;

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
        if (c.Vista == "completa") c.Vista = "lista"; // 0.2: la «completa» era la lista
        if (!Vistas.Contains(c.Vista)) c.Vista = "duo";
        if (!Vistas.Contains(c.VistaAnterior) || c.VistaAnterior == "minima") c.VistaAnterior = "duo";
        if (c.Medida is not ("queda" or "usado" or "servicio")) c.Medida = "queda";
        if (c.Opacidad is not ("opaco" or "medio" or "vidrio")) c.Opacidad = "opaco";
        c.Umbral = Math.Clamp(c.Umbral, 5, 60);
        if (c.Tamano is not (80 or 100 or 125 or 150)) c.Tamano = 100;
        if (Array.IndexOf(Posiciones, c.Posicion) < 0) c.Posicion = "detras";
        if (c.Borde is not ("abajo" or "arriba")) c.Borde = "abajo";
        if (c.SinAvisosDesde is < 0 or > 23) c.SinAvisosDesde = 22;
        if (c.SinAvisosHasta is < 0 or > 23) c.SinAvisosHasta = 7;
        if (c.Esquina != "" && Array.IndexOf(Anclaje.Esquinas, c.Esquina) < 0) c.Esquina = "";
        c.MinutosSonda = Math.Clamp(c.MinutosSonda, 1, 60);
        // Va en la linea de comandos de la sonda: solo un nombre de modelo, nunca otra cosa.
        if (!ModeloValido(c.ModeloSonda)) c.ModeloSonda = "sonnet";
        c.Personajes ??= new();
        return c;
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Rutas.Config);
            // Temporal propio de este proceso: dos instancias que guardan a la vez no se pisan el .tmp.
            var tmp = $"{Archivo}.{Environment.ProcessId}.tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, Archivo, overwrite: true);
        }
        catch (Exception e) { Registro.Escribir("config", e); }
    }
}
