using Pulso.Nucleo.Proveedores;

namespace Pulso.Nucleo;

/// <summary>
/// Datos de ejemplo para `--captura` (las dos interfaces, WPF y Avalonia, pintan lo mismo y se
/// pueden comparar): Claude 42 % usado (o el forzado), Codex 12 %, otro 61 %.
/// </summary>
public static class Ejemplos
{
    public static Lectura Lectura(IProveedor p, double? forzado = null)
    {
        var ahora = DateTimeOffset.Now;
        var (c, l, falta) = p.Id switch
        {
            "claude" => (forzado ?? 42, (forzado ?? 42) / 6, TimeSpan.FromMinutes(125)),
            "codex" => (12.0, 4.0, TimeSpan.FromMinutes(251)),
            _ => (61.0, 20.0, TimeSpan.FromHours(10)),
        };
        var uso = new Uso(new Limite(c, ahora + falta, "5 h"), new Limite(l, ahora.AddDays(3), "semana"), ahora.AddMinutes(-2), "ejemplo");
        return new Lectura(p.Id, p.Nombre, EstadoLectura.Ok, uso);
    }

    /// <summary>24 h de ejemplo para la minigrafica (Claude baja y se renueva; Codex casi plano).</summary>
    public static IReadOnlyList<Historial.Punto> Historial()
    {
        var ahora = DateTimeOffset.Now;
        var puntos = new List<Historial.Punto>();
        double[] claude = [0, 4, 9, 15, 22, 30, 38, 46, 3, 8, 14, 20, 27, 33, 38, 42];
        double[] codex = [0, 0, 2, 2, 5, 7, 7, 8, 9, 9, 10, 10, 11, 11, 12, 12];
        for (var i = 0; i < claude.Length; i++)
        {
            var t = ahora.AddHours(-24 + 24.0 * i / (claude.Length - 1)).ToUnixTimeMilliseconds();
            puntos.Add(new Historial.Punto(t, "uso", "claude", claude[i], 5));
            puntos.Add(new Historial.Punto(t, "uso", "codex", codex[i], 3));
        }
        return puntos;
    }
}

public static class Textos
{
    /// <summary>Cuenta atras corta: «<1 min», «42 min», «2 h 05 min», «3 d 4 h».</summary>
    public static string Falta(TimeSpan d)
    {
        if (d.TotalMinutes < 1) return "<1 min";
        if (d.TotalHours < 1) return $"{(int)d.TotalMinutes} min";
        if (d.TotalDays < 1) return $"{(int)d.TotalHours} h {d.Minutes:00} min";
        return $"{(int)d.TotalDays} d {d.Hours} h";
    }
}
