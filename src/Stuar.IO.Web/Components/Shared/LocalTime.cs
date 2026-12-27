using System.Globalization;

namespace Stuar.IO.Web.Components.Shared;

/// <summary>Formato de fechas y números para la península (Europe/Madrid, es-ES).</summary>
public static class LocalTime
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("es-ES");

    public static DateTimeOffset ToMadrid(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Madrid);

    public static string Format(DateTimeOffset utc) => ToMadrid(utc).ToString("dd/MM/yyyy HH:mm", Culture);

    public static string Format(DateOnly date) => date.ToString("dd/MM/yyyy", Culture);

    public static DateOnly Date(DateTimeOffset utc) => DateOnly.FromDateTime(ToMadrid(utc).DateTime);
}
