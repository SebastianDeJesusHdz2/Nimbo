using System.Text.RegularExpressions;

namespace Nimbo.Core;

public record WorkLink(string WorkId, string ChapterId = "", string NodeId = "");

public static class Organization
{
    public static string[] Tags(string value) => value.Split(',', StringSplitOptions.TrimEntries |
        StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static int Words(string text)
    {
        var clean = Regex.Replace(Illustrations.Marker().Replace(text, " "),
            @"\[\[(?:Página|Índice|Paleta:[^\]]+|Firmas:[^\]]+)\]\]", " ");
        return Regex.Count(clean, @"[\p{L}\p{N}]+");
    }

    public static string Day(DateTime date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
