using System.Text.RegularExpressions;
using FerroDesign.Web.Catalog;

namespace FerroDesign.Web.Backoffice;

/// <summary>Limits and checks shared by the backoffice forms.</summary>
public static partial class FormRules
{
    public const int NameLength = 100;
    public const int SummaryLength = 200;
    public const int SpecificationLength = 200;
    public const int LongTextLength = 4000;
    public const int CodeLength = 20;

    /// <summary>Trimmed, with the line endings browsers send turned into single ones; empty instead of null.</summary>
    public static string Clean(string? typed) => (typed ?? "").Replace("\r\n", "\n").Trim();

    /// <summary>A six-digit hex colour. Checked strictly because it ends up in a style attribute.</summary>
    public static bool IsColour(string? value) => value is not null && Colour().IsMatch(value);

    public static void CheckLength(List<Problem> problems, string field, Text text, int limit)
    {
        CheckLength(problems, field + ".El", text.El, limit);
        CheckLength(problems, field + ".En", text.En, limit);
    }

    public static void CheckLength(List<Problem> problems, string field, string text, int limit)
    {
        if (text.Length > limit)
        {
            problems.Add(new(field, $"Έως {limit} χαρακτήρες. Τώρα είναι {text.Length}."));
        }
    }

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex Colour();
}
