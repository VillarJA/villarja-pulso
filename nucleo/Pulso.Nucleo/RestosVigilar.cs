using System.Text.Json;

namespace Pulso.Nucleo;

/// <summary>
/// Lo que dejaron los scripts detectar.ps1 / vigilar.ps1 de la rama del PR #1 (no se integraron, pero
/// hubo quien los uso). vigilar.ps1 apagaba Claude o Codex en config.json si al arrancar no los
/// encontraba y los apuntaba en detectados.json; solo el mismo script los volvia a encender. Sin el,
/// Codex se quedaba apagado para siempre aunque se instalara (Alex Oller, 21-dic-2026). Tambien podia
/// quedar «Iniciar con Windows» apuntando a vigilar.ps1.
/// </summary>
public static class RestosVigilar
{
    public static string ArchivoDetectados => Path.Combine(Rutas.Datos, "detectados.json");

    /// <summary>
    /// Vuelve a encender lo que vigilar.ps1 apago por su cuenta (sus «Automaticos»), nunca lo que
    /// apago el usuario, y retira detectados.json para no repetirlo. Devuelve los ids encendidos.
    /// </summary>
    public static IReadOnlyList<string> EncenderLoApagadoPorVigilar(Config config)
    {
        var ruta = ArchivoDetectados;
        if (!File.Exists(ruta)) return [];
        List<string> encendidos = [];
        try
        {
            using (var doc = JsonDocument.Parse(File.ReadAllText(ruta)))
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("Automaticos", out var auto) && auto.ValueKind == JsonValueKind.Array)
                    foreach (var id in auto.EnumerateArray())
                        if (id.GetString() is { } s && config.Apagados.Remove(s)) encendidos.Add(s);
            if (encendidos.Count > 0) config.Guardar();
            File.Delete(ruta);
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            Registro.Escribir("detectados.json", e);
        }
        return encendidos;
    }

    /// <summary>
    /// El valor de «Iniciar con Windows» corregido si todavia lanza vigilar.ps1 (que volveria a apagar
    /// servicios); null si no hay que tocarlo.
    /// </summary>
    public static string? ArranqueCorregido(string? valor, string exe) =>
        valor is not null && valor.Contains("vigilar.ps1", StringComparison.OrdinalIgnoreCase) ? $"\"{exe}\"" : null;
}
