namespace Stuar.IO.Contracts.Coast;

/// <summary>Situación de una zona o polígono para la extracción de moluscos por biotoxinas marinas.</summary>
public enum HarvestStatus
{
    /// <summary>Se permite la extracción.</summary>
    Open,

    /// <summary>La extracción está prohibida.</summary>
    Closed,

    /// <summary>El polígono abarca varias zonas de producción y solo algunas están cerradas.</summary>
    PartiallyClosed,

    /// <summary>El INTECMAR no publica el estado de este polígono.</summary>
    Unknown,
}
