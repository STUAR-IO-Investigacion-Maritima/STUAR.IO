namespace Stuar.IO.Web.Legal;

/// <summary>Metadatos comunes de los textos legales.</summary>
public static class LegalTexts
{
    /// <summary>Fecha de la última revisión de los textos. Actualízala al cambiarlos.</summary>
    public static readonly DateOnly LastUpdated = new(2026, 12, 26);

    public static string LastUpdatedText =>
        LastUpdated.ToString("d 'de' MMMM 'de' yyyy", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
}
