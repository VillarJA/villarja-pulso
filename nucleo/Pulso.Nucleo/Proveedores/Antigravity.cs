namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Antigravity: `agy usage --output-format json` cada 5 min (idea y formato del PR #1 de Alex
/// Oller). Proceso corto: vive lo que dura la consulta; si falla, se espacia (5, 10, 20… hasta 60
/// min). Solo se anade al catalogo si agy esta en el equipo (Ejecutables). No lee credenciales.
/// </summary>
public sealed class Antigravity() : ProveedorBase("antigravity", "Antigravity")
{
    Timer? _reloj;
    readonly SemaphoreSlim _uno = new(1, 1);
    int _fallos;

    public override void Iniciar()
    {
        SinDatos("Leyendo Antigravity…");
        _reloj = new Timer(_ => _ = Actualizar(), null, TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);
    }

    public override async Task Actualizar()
    {
        if (!await _uno.WaitAsync(0)) return;
        try
        {
            if (Ejecutables.Buscar("agy") is not { } exe) { SinDatos("Antigravity no está instalado"); return; }
            var salida = await ProcesoCorto.Salida(exe, ["usage", "--output-format", "json"], Rutas.CarpetaPrivada(Rutas.AntigravityTrabajo), TimeSpan.FromSeconds(45));
            var uso = salida is null ? null : Analizar.Antigravity(salida, DateTimeOffset.Now);
            if (uso is not null) { _fallos = 0; Publicar(uso); }
            else
            {
                _fallos++;
                if (salida is null) Ejecutables.Olvidar("agy");
                Fallo(salida is null ? "Antigravity no responde" : "Antigravity no trajo cuotas (¿sesión sin iniciar?)");
            }
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            _fallos++;
            Fallo($"Antigravity: {e.Message}");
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
