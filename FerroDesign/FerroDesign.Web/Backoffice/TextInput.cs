using FerroDesign.Web.Catalog;

namespace FerroDesign.Web.Backoffice;

/// <summary>A text typed in both languages. Named "X.El" and "X.En" in the form.</summary>
public sealed class TextInput
{
    public string? El { get; set; }
    public string? En { get; set; }

    public static TextInput From(Text text) => new() { El = text.El, En = text.En };

    /// <summary>What gets saved: trimmed, and empty instead of missing.</summary>
    public Text ToText() => new(FormRules.Clean(El), FormRules.Clean(En));
}
