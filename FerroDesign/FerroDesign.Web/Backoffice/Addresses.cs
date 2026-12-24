using System.Globalization;
using System.Text;
using FerroDesign.Web.Catalog;

namespace FerroDesign.Web.Backoffice;

/// <summary>
/// Web addresses of products and categories, and the keys of types. Created once and never changed, so
/// renaming something never breaks a link.
/// </summary>
public static class Addresses
{
    /// <param name="english">English name the address is made from.</param>
    /// <param name="fallback">Used when the name has no Latin letters or digits, e.g. the product's code.</param>
    /// <param name="taken">Addresses already in use; a number is added to stay clear of them.</param>
    public static string Create(string english, string fallback, IReadOnlySet<string> taken)
    {
        var address = Slug(english) is { Length: > 0 } fromName ? fromName
            : Slug(fallback) is { Length: > 0 } fromFallback ? fromFallback
            : "item";

        var free = address;
        for (var number = 2; taken.Contains(free); number++)
        {
            free = $"{address}-{number}";
        }

        return free;
    }

    // "é" is an "e" plus an accent once decomposed; the accent is dropped so that "Café" gives "cafe".
    private static string Slug(string text) => InMemoryCatalog.Slugify(string.Concat(text
        .Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)));
}
