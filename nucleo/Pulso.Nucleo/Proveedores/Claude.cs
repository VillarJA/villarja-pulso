using System.Globalization;
using System.Text.Json;

namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Claude Code, por dos vias (gana el dato mas reciente):
/// 1. <b>Linea de estado</b> (Claude Code en terminal): scripts/statusline.mjs escribe claude.json.
///    Gratis, pero la app de escritorio de Claude no ejecuta la linea de estado.
/// 2. <b>Sonda</b> (para la app de escritorio): `claude -p` minimo en modo stream-json, que trae
///    `rate_limit_event`. Solo se lanza si hay actividad de Claude (alguna sesion escribe en
///    ~/.claude/projects), si el dato tiene mas de N minutos y como mucho una cada N minutos.
///    Coste medido: ~0,004 USD equivalentes con cache (la primera de cada hora, ~0,03).
/// </summary>
public sealed class Claude : ProveedorBase
{
    readonly Func<OpcionesSonda> _opciones;
    FileSystemWatcher? _vigiaLinea, _vigiaActividad;
    Timer? _reboteLinea, _reboteActividad, _arranque;
    readonly SemaphoreSlim _uno = new(1, 1);
    DateTimeOffset _ultimaSonda = DateTimeOffset.MinValue;

    /// <summary>Cada sonda hecha (para el historial de consumo): coste en USD y si trajo dato.</summary>
    public event Action<double, bool>? Sondeo;

    public Claude(Func<OpcionesSonda> opciones) : base("claude", "Claude Code") => _opciones = opciones;

    /// <summary>Claude Code (/usage y la app) cuenta lo usado: empieza en 0 %.</summary>
    public override Medida MedidaNativa => Medida.Usado;

    public override void Iniciar()
    {
        Directory.CreateDirectory(Rutas.Datos);
        _vigiaLinea = new FileSystemWatcher(Rutas.Datos, "claude.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        FileSystemEventHandler f = (_, _) => ReboteLinea();
        _vigiaLinea.Changed += f;
        _vigiaLinea.Created += f;
        _vigiaLinea.Renamed += (_, _) => ReboteLinea();
        LeerLineaDeEstado();

        if (Directory.Exists(Rutas.ClaudeProyectos))
        {
            _vigiaActividad = new FileSystemWatcher(Rutas.ClaudeProyectos, "*.jsonl")
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            _vigiaActividad.Changed += (_, _) => ReboteActividad();
            _vigiaActividad.Created += (_, _) => ReboteActividad();
        }

        if (Actual.Uso is null)
            SinDatos(_opciones().Activa ? "Leyendo Claude…" : "Usa Claude Code en una terminal o activa la sonda");
        // Al arrancar, una sonda si el dato es viejo (o no hay).
        _arranque = new Timer(_ => _ = SondearSiToca(), null, TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);
    }

    void ReboteLinea()
    {
        _reboteLinea?.Dispose();
        _reboteLinea = new Timer(_ => LeerLineaDeEstado(), null, TimeSpan.FromMilliseconds(400), Timeout.InfiniteTimeSpan);
    }

    // Una sesion escribe sin parar mientras trabajas: no se espera a que haya calma (nunca la hay;
    // asi la sonda no saltaba, 13-dic-2026), sino que se decide como mucho una vez cada 10 s.
    int _pendiente;
    void ReboteActividad()
    {
        if (Interlocked.Exchange(ref _pendiente, 1) == 1) return;
        _reboteActividad?.Dispose();
        _reboteActividad = new Timer(_ =>
        {
            Interlocked.Exchange(ref _pendiente, 0);
            _ = SondearSiToca();
        }, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);
    }

    void LeerLineaDeEstado()
    {
        try
        {
            if (!File.Exists(Rutas.ClaudeLineaDeEstado)) return;
            using var fs = new FileStream(Rutas.ClaudeLineaDeEstado, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var lector = new StreamReader(fs);
            var uso = Analizar.ClaudeLineaDeEstado(lector.ReadToEnd(), new DateTimeOffset(File.GetLastWriteTimeUtc(Rutas.ClaudeLineaDeEstado)));
            if (uso is not null) Publicar(uso);
        }
        catch (Exception e) when (e is IOException or JsonException) { Registro.Escribir("claude", e); }
    }

    async Task SondearSiToca()
    {
        var o = _opciones();
        if (!o.Activa) return;
        var ahora = DateTimeOffset.Now;
        var edad = ahora - (Actual.Uso?.Leido ?? DateTimeOffset.MinValue);
        if (edad < o.Cada || ahora - _ultimaSonda < o.Cada) return;
        await Sondear();
    }

    public override async Task Actualizar()
    {
        LeerLineaDeEstado();
        if (_opciones().Activa) await Sondear();
    }

    async Task Sondear()
    {
        if (!await _uno.WaitAsync(0)) return;
        try
        {
            _ultimaSonda = DateTimeOffset.Now;
            var o = _opciones();
            if (!Config.ModeloValido(o.Modelo)) { Fallo("Modelo de la sonda no válido"); return; }
            // claude del PATH o el de la app de escritorio, las extensiones… (Ejecutables). Si no esta,
            // no se lanza nada: solo se dice, sin repetir el error cada pocos minutos.
            if (Ejecutables.Buscar("claude") is not { } exe)
            {
                SinDatos("No encuentro Claude Code (ni la app de escritorio de Claude)");
                return;
            }
            Uso? uso = null;
            double coste = 0;
            // Carpeta vacia y solo ajustes de proyecto: no corren los hooks globales ni el CLAUDE.md
            // de nadie; sin herramientas, sin MCP y sin guardar sesion (no se dispara a si misma).
            string[] args = ["-p", "--setting-sources", "project", "--model", o.Modelo, "--system-prompt", "Responde: ok",
                "--tools", "", "--strict-mcp-config", "--no-session-persistence", "--output-format", "stream-json", "--verbose", "ok"];
            var termino = await ProcesoCorto.Correr(exe, args, Rutas.CarpetaPrivada(Rutas.Sonda), TimeSpan.FromSeconds(60),
                (linea, _) =>
                {
                    uso ??= Analizar.ClaudeEventoDeLimite(linea, DateTimeOffset.Now);
                    if (linea.Contains("\"type\":\"result\"", StringComparison.Ordinal))
                    {
                        coste = CosteDe(linea);
                        return Task.FromResult(true);
                    }
                    return Task.FromResult(false);
                });
            Sondeo?.Invoke(coste, uso is not null);
            if (uso is not null) Publicar(uso);
            else
            {
                // Si no respondio, la proxima vez se vuelve a buscar (la app de Claude cambia de carpeta al actualizarse).
                if (!termino) Ejecutables.Olvidar("claude");
                Fallo(termino ? "La sonda no trajo límites (¿sesión de Claude Code caducada?)" : "La sonda no respondió");
            }
        }
        catch (Exception e) { Fallo($"Sonda: {e.Message}"); }
        finally { _uno.Release(); }
    }

    static double CosteDe(string linea)
    {
        try
        {
            using var doc = JsonDocument.Parse(linea);
            return doc.RootElement.TryGetProperty("total_cost_usd", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetDouble() : 0;
        }
        catch (JsonException) { return 0; }
    }

    public override void Dispose()
    {
        _vigiaLinea?.Dispose();
        _vigiaActividad?.Dispose();
        _reboteLinea?.Dispose();
        _reboteActividad?.Dispose();
        _arranque?.Dispose();
    }
}

/// <summary>Como se comporta la sonda de Claude (sale de la configuracion).</summary>
public sealed record OpcionesSonda(bool Activa, TimeSpan Cada, string Modelo);
