namespace Pulso.Nucleo;

/// <summary>
/// Horario sin avisos (opcional; de serie los avisos siempre salen): de «desde» a «hasta», en horas
/// enteras, cruzando la medianoche si hace falta (22 → 7).
/// </summary>
public static class Silencio
{
    public static bool Ahora(DateTime hora, int desde, int hasta)
    {
        var h = hora.Hour;
        if (desde == hasta) return false;
        return desde < hasta ? h >= desde && h < hasta : h >= desde || h < hasta;
    }
}

/// <summary>
/// Anclar el widget a una esquina del area de trabajo (sin la barra de tareas): vuelve a ella al
/// cambiar de monitor, de resolucion o de vista. Coordenadas en las unidades que use quien llama.
/// </summary>
public static class Anclaje
{
    public static readonly string[] Esquinas = ["abajo-derecha", "abajo-izquierda", "arriba-derecha", "arriba-izquierda"];
    public const double Margen = 8;

    /// <summary>Arriba a la izquierda de la ventana para dejarla en esa esquina del area.</summary>
    public static (double X, double Y) Posicion(string esquina, double areaX, double areaY, double areaAncho, double areaAlto, double ancho, double alto)
    {
        var derecha = esquina.EndsWith("derecha", StringComparison.Ordinal);
        var abajo = esquina.StartsWith("abajo", StringComparison.Ordinal);
        return (derecha ? areaX + areaAncho - ancho - Margen : areaX + Margen,
                abajo ? areaY + areaAlto - alto - Margen : areaY + Margen);
    }

    /// <summary>La esquina mas cercana al centro de la ventana (al soltarla tras arrastrar).</summary>
    public static string MasCercana(double areaX, double areaY, double areaAncho, double areaAlto, double x, double y, double ancho, double alto)
    {
        var abajo = y + alto / 2 >= areaY + areaAlto / 2;
        var derecha = x + ancho / 2 >= areaX + areaAncho / 2;
        return $"{(abajo ? "abajo" : "arriba")}-{(derecha ? "derecha" : "izquierda")}";
    }
}
