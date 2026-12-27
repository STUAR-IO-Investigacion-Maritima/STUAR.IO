namespace Stuar.IO.Web.Legal;

/// <summary>
/// Datos del titular del sitio que exigen el aviso legal (art. 10 LSSI-CE) y la política de
/// privacidad (art. 13 RGPD). Se leen de la sección <c>Legal</c> de la configuración.
/// </summary>
public sealed class LegalOptions
{
    public const string SectionName = "Legal";

    /// <summary>Nombre y apellidos o razón social del titular.</summary>
    public string OwnerName { get; set; } = "";

    /// <summary>NIF o CIF.</summary>
    public string TaxId { get; set; } = "";

    /// <summary>Domicilio completo.</summary>
    public string Address { get; set; } = "";

    /// <summary>Correo electrónico de contacto y para el ejercicio de derechos.</summary>
    public string ContactEmail { get; set; } = "";

    /// <summary>Datos registrales (solo si el titular es una sociedad). Vacío para personas físicas.</summary>
    public string? RegistryData { get; set; }

    /// <summary>Proveedor de alojamiento y país donde se encuentran sus servidores.</summary>
    public string HostingProvider { get; set; } = "";

    /// <summary>Días que se conservan los registros técnicos del servidor.</summary>
    public int LogRetentionDays { get; set; } = 30;

    /// <summary>Indica si todavía queda algún dato obligatorio sin completar (marcadores entre corchetes).</summary>
    public bool HasPlaceholders =>
        new[] { OwnerName, TaxId, Address, ContactEmail, HostingProvider }
            .Any(v => string.IsNullOrWhiteSpace(v) || v.TrimStart().StartsWith('['));
}
