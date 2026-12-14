using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pulso.Nucleo;

/// <summary>
/// Historial de consumo, en JSONL por mes (%LOCALAPPDATA%\VillarJA\Pulso\historial\aaaa-mm.jsonl),
/// en UTC. Tres clases de punto:
/// - <c>uso</c>: % de cada ventana de un proveedor (solo si cambio o cada 15 min).
/// - <c>sonda</c>: cada sonda de Claude, con su coste en USD equivalentes.
/// - <c>widget</c>: lo que gasta el propio widget (CPU media y memoria), cada 15 min.
/// - <c>error</c>: un proveedor que dejo de responder (solo al pasar a error, no repetido).
/// </summary>
public sealed class Historial
{
    public sealed record Punto(
        [property: JsonPropertyName("t")] long T,
        [property: JsonPropertyName("k")] string Clase,
        [property: JsonPropertyName("p")] string? Proveedor = null,
        [property: JsonPropertyName("c")] double? Corta = null,
        [property: JsonPropertyName("l")] double? Larga = null,
        [property: JsonPropertyName("f")] string? Fuente = null,
        [property: JsonPropertyName("usd")] double? Usd = null,
        [property: JsonPropertyName("cpu")] double? Cpu = null,
        [property: JsonPropertyName("mb")] double? Mb = null)
    {
        [JsonIgnore] public DateTimeOffset Cuando => DateTimeOffset.FromUnixTimeMilliseconds(T);
    }

    static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    static readonly TimeSpan Repetir = TimeSpan.FromMinutes(15);

    readonly string _carpeta;
    readonly Lock _cerrojo = new();
    readonly Dictionary<string, (double? c, double? l, DateTimeOffset t)> _ultimo = new();

    public Historial(string? carpeta = null) => _carpeta = carpeta ?? Rutas.Historial;

    string ArchivoDe(DateTimeOffset t) => Path.Combine(_carpeta, $"{t.UtcDateTime:yyyy-MM}.jsonl");

    void Escribir(Punto p)
    {
        try
        {
            lock (_cerrojo)
            {
                Directory.CreateDirectory(_carpeta);
                File.AppendAllText(ArchivoDe(p.Cuando), JsonSerializer.Serialize(p, Json) + "\n");
            }
        }
        catch (IOException e) { Registro.Escribir("historial", e); }
    }

    /// <summary>Guarda el uso si cambio (≥ 0,5 puntos) o si hace 15 min del ultimo punto de ese proveedor.</summary>
    public bool RegistrarUso(string proveedor, Uso uso, DateTimeOffset? ahora = null)
    {
        var t = ahora ?? DateTimeOffset.Now;
        var c = uso.Corta is { } lc ? Math.Round(lc.UsadoEn(t), 1) : (double?)null;
        var l = uso.Larga is { } ll ? Math.Round(ll.UsadoEn(t), 1) : (double?)null;
        lock (_cerrojo)
        {
            if (_ultimo.TryGetValue(proveedor, out var u) && Igual(u.c, c) && Igual(u.l, l) && t - u.t < Repetir) return false;
            _ultimo[proveedor] = (c, l, t);
        }
        Escribir(new Punto(t.ToUnixTimeMilliseconds(), "uso", proveedor, c, l, uso.Fuente));
        return true;
    }

    static bool Igual(double? a, double? b) => a is null ? b is null : b is not null && Math.Abs(a.Value - b.Value) < 0.5;

    public void RegistrarSonda(double usd, bool conDato, DateTimeOffset? ahora = null) =>
        Escribir(new Punto((ahora ?? DateTimeOffset.Now).ToUnixTimeMilliseconds(), "sonda", "claude", Usd: Math.Round(usd, 5), Fuente: conDato ? "ok" : "sin dato"));

    public void RegistrarIncidencia(string proveedor, string mensaje, DateTimeOffset? ahora = null) =>
        Escribir(new Punto((ahora ?? DateTimeOffset.Now).ToUnixTimeMilliseconds(), "error", proveedor, Fuente: mensaje));

    public void RegistrarWidget(double cpu, double mb, DateTimeOffset? ahora = null) =>
        Escribir(new Punto((ahora ?? DateTimeOffset.Now).ToUnixTimeMilliseconds(), "widget", Cpu: Math.Round(cpu, 2), Mb: Math.Round(mb, 1)));

    /// <summary>Puntos desde una fecha (lee solo los meses necesarios).</summary>
    public List<Punto> Desde(DateTimeOffset desde)
    {
        var puntos = new List<Punto>();
        if (!Directory.Exists(_carpeta)) return puntos;
        var mesDesde = new DateTime(desde.UtcDateTime.Year, desde.UtcDateTime.Month, 1);
        foreach (var archivo in Directory.EnumerateFiles(_carpeta, "*.jsonl").Order())
        {
            if (!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(archivo), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes) || mes < mesDesde) continue;
            using var fs = new FileStream(archivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var lector = new StreamReader(fs);
            string? linea;
            while ((linea = lector.ReadLine()) is not null)
            {
                if (linea.Length == 0) continue;
                try
                {
                    var p = JsonSerializer.Deserialize<Punto>(linea, Json);
                    if (p is not null && p.Cuando >= desde) puntos.Add(p);
                }
                catch (JsonException) { }
            }
        }
        return puntos;
    }

    /// <summary>Resumen por dia local: maximo de cada ventana por proveedor, sondas y su coste.</summary>
    public sealed record Dia(DateOnly Fecha, Dictionary<string, (double? MaxCorta, double? MaxLarga)> Proveedores, int Sondas, double UsdSondas, double? CpuMedia, double? MbMax, int Errores = 0);

    public static List<Dia> PorDia(IEnumerable<Punto> puntos, TimeZoneInfo? zona = null)
    {
        zona ??= TimeZoneInfo.Local;
        return puntos
            .GroupBy(p => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(p.Cuando, zona).DateTime))
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var prov = g.Where(p => p.Clase == "uso" && p.Proveedor is not null)
                    .GroupBy(p => p.Proveedor!)
                    .ToDictionary(x => x.Key, x => (x.Max(p => p.Corta), x.Max(p => p.Larga)));
                var sondas = g.Where(p => p.Clase == "sonda").ToList();
                var widget = g.Where(p => p.Clase == "widget").ToList();
                return new Dia(g.Key, prov, sondas.Count, Math.Round(sondas.Sum(p => p.Usd ?? 0), 4),
                    widget.Count > 0 ? Math.Round(widget.Average(p => p.Cpu ?? 0), 2) : null,
                    widget.Count > 0 ? widget.Max(p => p.Mb) : null,
                    g.Count(p => p.Clase == "error"));
            })
            .ToList();
    }

    /// <summary>CSV (separador «;», como lo abre Excel en es-DO) con todos los puntos.</summary>
    public static string Csv(IEnumerable<Punto> puntos, TimeZoneInfo? zona = null)
    {
        zona ??= TimeZoneInfo.Local;
        var cs = CultureInfo.GetCultureInfo("es-DO");
        var sb = new StringBuilder("fecha;hora;clase;proveedor;uso_corta;uso_larga;fuente;usd;cpu;mb\n");
        foreach (var p in puntos.OrderBy(p => p.T))
        {
            var t = TimeZoneInfo.ConvertTime(p.Cuando, zona);
            sb.Append(t.ToString("yyyy-MM-dd", cs)).Append(';').Append(t.ToString("HH:mm:ss", cs)).Append(';')
              .Append(Celda(p.Clase)).Append(';').Append(Celda(p.Proveedor)).Append(';')
              .Append(p.Corta?.ToString(cs)).Append(';').Append(p.Larga?.ToString(cs)).Append(';')
              .Append(Celda(p.Fuente)).Append(';').Append(p.Usd?.ToString(cs)).Append(';')
              .Append(p.Cpu?.ToString(cs)).Append(';').Append(p.Mb?.ToString(cs)).Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>
    /// Texto para una celda del CSV: sin separadores ni saltos y, si empieza como una formula
    /// (= + - @), con un apostrofo delante para que Excel no la ejecute (el id de un proveedor por
    /// archivo sale del nombre de un archivo).
    /// </summary>
    public static string Celda(object? valor)
    {
        var t = (valor?.ToString() ?? "").Replace(';', ',').Replace('\n', ' ').Replace('\r', ' ');
        return t.Length > 0 && t[0] is '=' or '+' or '-' or '@' or '\t' ? "'" + t : t;
    }

    /// <summary>Borra los meses enteros mas viejos que <paramref name="dias"/>.</summary>
    public int Podar(int dias, DateTimeOffset? ahora = null)
    {
        if (!Directory.Exists(_carpeta)) return 0;
        var limite = (ahora ?? DateTimeOffset.Now).UtcDateTime.AddDays(-dias);
        var borrados = 0;
        foreach (var archivo in Directory.EnumerateFiles(_carpeta, "*.jsonl"))
        {
            if (!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(archivo), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes)) continue;
            if (mes.AddMonths(1) <= limite) { File.Delete(archivo); borrados++; }
        }
        return borrados;
    }

    public void BorrarTodo()
    {
        lock (_cerrojo)
        {
            if (Directory.Exists(_carpeta)) foreach (var a in Directory.EnumerateFiles(_carpeta, "*.jsonl")) File.Delete(a);
            _ultimo.Clear();
        }
    }
}
