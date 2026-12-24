namespace FerroDesign.Web.Backoffice;

/// <summary>Model of _TextPair: one text in Greek and English, side by side.</summary>
/// <param name="Name">Name of the form field without the language, e.g. "Name" for "Name.El" and "Name.En".</param>
/// <param name="Rows">More than one gives a multi-line box.</param>
public sealed record TextPair(string Name, string Label, TextInput Value, int MaxLength, int Rows = 1, string? Hint = null);

/// <summary>Model of _TextField: one single-line field that is the same in both languages.</summary>
public sealed record TextField(string Name, string Label, string? Value, int MaxLength, string? Hint = null, bool IsNumber = false);

/// <summary>Model of _FieldError: the message next to one field.</summary>
public sealed record FieldError(string Name);

public static class FormParts
{
    /// <summary>Id of the element for a field, e.g. "Materials-0--Name-El".</summary>
    public static string Id(string name) => name.Replace('.', '-').Replace('[', '-').Replace(']', '-');
}
