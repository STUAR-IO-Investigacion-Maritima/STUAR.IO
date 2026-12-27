using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Stuar.IO.Api.Coast.Intecmar;

/// <summary>
/// Asocia las zonas de producción del INTECMAR con los polígonos de bateas de Pesca de Galicia. Las dos fuentes no
/// comparten identificadores y nombran distinto algunos polígonos:
/// <list type="bullet">
/// <item>«A Pobra X» (INTECMAR) es «Caramiñal X» y «Grove X» es «O Grove X».</item>
/// <item>El INTECMAR divide algunos polígonos en subzonas: «Bueu A1» y «Bueu A2» son partes de «Bueu A»;
/// «A Pobra E.1» de «Caramiñal E»; «Cambados C (Norte)» y «(Sur)» de «Cambados C».</item>
/// <item>Dos casos no siguen ninguna regla y se resuelven con <see cref="Overrides"/>.</item>
/// </list>
/// </summary>
internal static partial class IntecmarZoneMatcher
{
    private static readonly Dictionary<string, string[]> Overrides = new(StringComparer.OrdinalIgnoreCase)
    {
        // Una zona que agrupa la subzona A2 de Cambados A y el polígono Cambados E.
        ["Cambados A2, E"] = ["Cambados A", "Cambados E"],
        // Zona de ostra «B» situada en el polígono F de O Grove.
        ["Grove B (F) (Ostra)"] = ["O Grove F"],
    };

    /// <summary>Nombres de polígono a los que puede corresponder una zona del INTECMAR.</summary>
    public static IReadOnlyList<string> PolygonNamesFor(string zoneName)
    {
        var name = zoneName.Trim();
        if (Overrides.TryGetValue(name, out var names))
        {
            return names;
        }

        name = Qualifier().Replace(name, "");
        name = PobraPrefix().Replace(name, "Caramiñal");
        name = GrovePrefix().Replace(name, "O Grove");
        name = SubzoneSuffix().Replace(name, "${letter}");
        return [name];
    }

    /// <summary>Clave de comparación: minúsculas, sin tildes y con espacios simples.</summary>
    public static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }
        return Spaces().Replace(builder.ToString(), " ");
    }

    [GeneratedRegex(@"\s*\((?:norte|sur|ostra)\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Qualifier();

    [GeneratedRegex(@"^A Pobra\b", RegexOptions.IgnoreCase)]
    private static partial Regex PobraPrefix();

    [GeneratedRegex(@"^Grove\b", RegexOptions.IgnoreCase)]
    private static partial Regex GrovePrefix();

    /// <summary>«A1» → «A», «E.1» → «E».</summary>
    [GeneratedRegex(@"\b(?<letter>[A-Z])(?:\d+|\.\d+)$")]
    private static partial Regex SubzoneSuffix();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
