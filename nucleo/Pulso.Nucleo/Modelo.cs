namespace Pulso.Nucleo;

/// <summary>Una ventana de limite: cuanto se ha usado (0-100) y cuando se reinicia.</summary>
public sealed record Limite(double Usado, DateTimeOffset? Reinicia, string? Ventana = null)
{
    /// <summary>Si la ventana ya se reinicio, el uso vuelve a cero aunque el dato sea viejo.</summary>
    public double UsadoEn(DateTimeOffset ahora) => Reinicia is { } r && r <= ahora ? 0 : Math.Clamp(Usado, 0, 100);
    public double UsadoAhora => UsadoEn(DateTimeOffset.Now);
}

/// <summary>Lo que se sabe del uso de un proveedor en un momento.</summary>
/// <param name="Corta">Ventana corta: 5 h en Claude y Codex; la del dia en otros.</param>
/// <param name="Larga">Ventana larga: la semana.</param>
public sealed record Uso(Limite? Corta, Limite? Larga, DateTimeOffset Leido, string Fuente, string? Plan = null)
{
    /// <summary>El uso que manda: el peor de las dos ventanas (si la semana se agoto, no queda nada).</summary>
    public double Peor => Math.Max(Corta?.UsadoAhora ?? 0, Larga?.UsadoAhora ?? 0);
}

public enum EstadoLectura { SinDatos, Ok, Error }

/// <summary>Lo que un proveedor sabe ahora: el ultimo uso bueno (si hay) y su estado.</summary>
public sealed record Lectura(string Proveedor, string Nombre, EstadoLectura Estado, Uso? Uso, string? Mensaje = null)
{
    public static Lectura Vacia(string id, string nombre, string? mensaje = null) => new(id, nombre, EstadoLectura.SinDatos, null, mensaje);
}

public enum Animo { Fresco, Concentrado, Cansado, Agotado, Dormido }

public static class Animos
{
    public static Animo De(double usado) => usado switch
    {
        >= 100 => Animo.Dormido,
        >= 90 => Animo.Agotado,
        >= 70 => Animo.Cansado,
        >= 40 => Animo.Concentrado,
        _ => Animo.Fresco,
    };

    public static string Clave(Animo a) => a.ToString().ToLowerInvariant();

    /// <summary>
    /// Ritmo uniforme: que % de la ventana ha pasado ya. Si el uso va por encima, se gasta mas
    /// rapido de lo que dura la ventana.
    /// </summary>
    public static double? Ritmo(Limite? l, TimeSpan duracion, DateTimeOffset ahora)
    {
        if (l?.Reinicia is not { } r || r <= ahora) return null;
        var pasado = duracion - (r - ahora);
        return Math.Clamp(100 * pasado / duracion, 0, 100);
    }
}

/// <summary>
/// Lo que QUEDA de cada ventana (0-100) y cuando vuelve. Es lo que muestran la cifra, la barra y la
/// Gota, para que nunca se contradigan. Si la semana se agoto, la ventana corta tambien queda a 0 y
/// vuelve cuando vuelve la semana.
/// </summary>
public sealed record Queda(double? Corta, double? Larga, DateTimeOffset? Vuelve)
{
    public static Queda De(Uso u, DateTimeOffset ahora)
    {
        double? corta = u.Corta is { } c ? 100 - c.UsadoEn(ahora) : null;
        double? larga = u.Larga is { } l ? 100 - l.UsadoEn(ahora) : null;
        if (larga is <= 0) return new Queda(0, 0, u.Larga!.Reinicia);
        return new Queda(corta, larga, u.Corta?.Reinicia);
    }

    /// <summary>Lo que queda del limite mas apretado (manda el animo y la Gota).</summary>
    public double Minimo => Math.Min(Corta ?? 100, Larga ?? 100);
}

/// <summary>Como se lee la cifra y la barra: lo que queda (100 → 0) o lo usado (0 → 100).</summary>
public enum Medida { Queda, Usado }

public static class Medidas
{
    /// <summary>
    /// Preferencia del usuario: «queda», «usado» o «servicio» (cada uno como en su propia app:
    /// Claude cuenta lo usado, Codex lo que queda).
    /// </summary>
    public static Medida Elegir(string preferencia, Medida nativa) => preferencia switch
    {
        "usado" => Medida.Usado,
        "queda" => Medida.Queda,
        _ => nativa,
    };

    /// <summary>Valor a mostrar (0-100) a partir de lo que queda.</summary>
    public static double Valor(Medida m, double queda) => m == Medida.Queda ? queda : 100 - queda;
}

public enum Aviso { Ninguno, BajoUmbral, Agotado, Volvio }

public static class Avisos
{
    /// <summary>
    /// Que avisar al pasar de <paramref name="antes"/> a <paramref name="ahora"/> (lo que queda, 0-100).
    /// Solo en los cruces, nunca de forma repetida: bajar del umbral, llegar a 0 y volver.
    /// </summary>
    public static Aviso Que(double? antes, double ahora, int umbral)
    {
        if (antes is not { } a) return Aviso.Ninguno; // primera lectura: no hay cruce
        if (a > 0 && ahora <= 0) return Aviso.Agotado;
        if (a <= 0 && ahora > 0) return Aviso.Volvio;
        if (a > umbral && ahora <= umbral) return Aviso.BajoUmbral;
        return Aviso.Ninguno;
    }
}

/// <summary>
/// Proyeccion de agotamiento: con el ritmo de la ultima hora dentro de la ventana actual, a que hora
/// se llegaria a 100 % usado. Solo tiene sentido si eso ocurre antes de que la ventana se renueve.
/// </summary>
public static class Proyeccion
{
    /// <param name="puntos">Uso de la ventana corta (hora, % usado) de un proveedor, en orden.</param>
    /// <param name="reinicia">Cuando se renueva la ventana actual.</param>
    /// <returns>Hora en que se agotaria, o null si no se agota antes del reinicio o no hay datos.</returns>
    public static DateTimeOffset? Agotamiento(IReadOnlyList<(DateTimeOffset t, double usado)> puntos, DateTimeOffset? reinicia, DateTimeOffset ahora)
    {
        if (reinicia is not { } r || r <= ahora || puntos.Count < 2) return null;
        // Solo los puntos de esta ventana (desde su inicio, 5 h antes del reinicio en Claude/Codex,
        // o desde el ultimo descenso, que es un reinicio) y de la ultima hora.
        var desde = ahora.AddHours(-1);
        var tramo = new List<(DateTimeOffset t, double usado)>();
        foreach (var p in puntos)
        {
            if (p.t < desde || p.t > ahora) continue;
            if (tramo.Count > 0 && p.usado + 0.5 < tramo[^1].usado) tramo.Clear(); // hubo reinicio
            tramo.Add(p);
        }
        if (tramo.Count < 2) return null;
        var (t0, u0) = tramo[0];
        var (t1, u1) = tramo[^1];
        var minutos = (t1 - t0).TotalMinutes;
        if (minutos < 10 || u1 <= u0) return null; // poco tramo o no esta gastando
        var porMinuto = (u1 - u0) / minutos;
        var falta = (100 - u1) / porMinuto;
        var cuando = t1.AddMinutes(falta);
        return cuando < r ? cuando : null;
    }
}
