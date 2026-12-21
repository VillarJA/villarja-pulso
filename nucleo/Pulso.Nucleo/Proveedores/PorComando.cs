namespace Pulso.Nucleo.Proveedores;

/// <summary>Un comando de cuota rechazo la lectura con un motivo que se ensena tal cual (sin sesion…).</summary>
public sealed class CuotaRechazada(string motivo) : Exception(motivo);

/// <summary>
/// Proveedor que pregunta su cuota a un programa de linea de ordenes (`agy usage`, `muse usage`):
/// proceso corto cada 5 min que vive lo que dura la consulta; si falla, se espacia (5, 10, 20… hasta
/// 60 min). Solo se anade al catalogo si el programa esta en el equipo (Ejecutables). No lee
/// credenciales: el programa usa su propia sesion. Idea y formato de Antigravity: PR #1 de Alex Oller.
/// </summary>
public sealed class PorComando(string id, string nombre, string programa, string[] argumentos, string carpeta,
    Func<string, DateTimeOffset, Uso?> analizar) : ProveedorBase(id, nombre)
{
    public static PorComando Antigravity() => new("antigravity", "Antigravity", "agy", ["usage", "--output-format", "json"],
        Rutas.AntigravityTrabajo, Analizar.Antigravity);

    public static PorComando Muse() => new("muse", "Muse Code", "muse", ["usage", "--json"],
        Rutas.MuseTrabajo, Analizar.Muse);

    /// <summary>De donde sale el dato, para Ajustes («agy usage --output-format json, cada 5 min.»).</summary>
    public string Fuente => $"{programa} {string.Join(' ', argumentos)}, cada 5 min.";

    Timer? _reloj;
    readonly SemaphoreSlim _uno = new(1, 1);
    int _fallos;

    public override void Iniciar()
    {
        SinDatos($"Leyendo {Nombre}…");
        _reloj = new Timer(_ => _ = Actualizar(), null, TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);
    }

    public override async Task Actualizar()
    {
        if (!await _uno.WaitAsync(0)) return;
        try
        {
            if (Ejecutables.Buscar(programa) is not { } exe) { SinDatos($"{Nombre} no está instalado"); return; }
            var salida = await ProcesoCorto.Salida(exe, argumentos, Rutas.CarpetaPrivada(carpeta), TimeSpan.FromSeconds(45));
            var uso = salida is null ? null : analizar(salida, DateTimeOffset.Now);
            if (uso is not null) { _fallos = 0; Publicar(uso); }
            else
            {
                _fallos++;
                if (salida is null) Ejecutables.Olvidar(programa);
                Fallo(salida is null ? $"{Nombre} no responde" : $"{Nombre} no trajo cuotas (¿sesión sin iniciar?)");
            }
        }
        catch (CuotaRechazada e) { _fallos++; Fallo($"{Nombre}: {e.Message}"); }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            _fallos++;
            Fallo($"{Nombre}: {e.Message}");
        }
        finally
        {
            var espera = TimeSpan.FromMinutes(Math.Min(60, 5 * Math.Pow(2, Math.Min(_fallos, 4))));
            _reloj?.Change(espera, Timeout.InfiniteTimeSpan);
            _uno.Release();
        }
    }

    public override void Dispose() => _reloj?.Dispose();
}
