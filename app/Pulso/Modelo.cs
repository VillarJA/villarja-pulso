using System;

namespace Pulso;

/// <summary>Una ventana de limite: cuanto se ha usado (0-100) y cuando se reinicia.</summary>
public sealed record Limite(double Usado, DateTimeOffset? Reinicia)
{
    /// <summary>Si la ventana ya se reinicio, el uso vuelve a cero aunque el dato sea viejo.</summary>
    public double UsadoAhora => Reinicia is { } r && r <= DateTimeOffset.Now ? 0 : Math.Clamp(Usado, 0, 100);
}

/// <summary>Lo que se sabe de un servicio (Claude Code o Codex) en un momento.</summary>
public sealed record Uso(Limite? CincoHoras, Limite? Semanal, DateTimeOffset Leido, string? Plan = null)
{
    /// <summary>El uso que manda: el peor de las dos ventanas. Si la semanal se agoto, no queda nada.</summary>
    public double Peor => Math.Max(CincoHoras?.UsadoAhora ?? 0, Semanal?.UsadoAhora ?? 0);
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
}
