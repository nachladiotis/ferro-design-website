using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;

namespace FerroDesign.Web.Backoffice;

/// <param name="Field">Name of the form field the message belongs next to, e.g. "Name.En".</param>
public sealed record Problem(string Field, string Message);

/// <summary>What must be filled in before visitors may see a product or category. An empty list means it may be shown.</summary>
public static class PublishingRules
{
    public const string Greek = "Συμπληρώστε το ελληνικό κείμενο.";
    public const string English = "Συμπληρώστε το αγγλικό κείμενο.";

    public static IReadOnlyList<Problem> Check(ProductEntity product)
    {
        var problems = new List<Problem>();
        CheckBoth(problems, "Name", product.Name);
        CheckBoth(problems, "Summary", product.Summary);
        if (product.CategoryTypeId is null && product.Type is null)
        {
            problems.Add(new("CategoryTypeId", "Διαλέξτε τύπο."));
        }

        if (product.Price is not > 0)
        {
            problems.Add(new("Price", "Συμπληρώστε την τιμή."));
        }
        else if (product.PriceMax <= product.Price)
        {
            problems.Add(new("PriceMax", "Η υψηλότερη τιμή πρέπει να είναι πάνω από την τιμή."));
        }

        if (product.Photos.Count == 0)
        {
            problems.Add(new("Photos", "Προσθέστε τουλάχιστον μία φωτογραφία."));
        }

        if (!IsBlank(product.Description))
        {
            CheckBoth(problems, "Description", product.Description);
        }

        for (var i = 0; i < product.Specifications.Count; i++)
        {
            CheckBoth(problems, $"Specifications[{i}].Label", product.Specifications[i].Label);
            CheckBoth(problems, $"Specifications[{i}].Value", product.Specifications[i].Value);
        }

        for (var i = 0; i < product.Sizes.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(product.Sizes[i].Label))
            {
                problems.Add(new($"Sizes[{i}].Label", "Συμπληρώστε το μέγεθος."));
            }
        }

        return problems;
    }

    public static IReadOnlyList<Problem> Check(CategoryEntity category)
    {
        var problems = new List<Problem>();
        CheckBoth(problems, "Name", category.Name);
        CheckBoth(problems, "Intro", category.Intro);
        return problems;
    }

    public static bool IsBlank(Text text) => string.IsNullOrWhiteSpace(text.El) && string.IsNullOrWhiteSpace(text.En);

    /// <summary>Asks for whichever language is missing.</summary>
    public static void CheckBoth(List<Problem> problems, string field, Text text)
    {
        if (string.IsNullOrWhiteSpace(text.El)) problems.Add(new(field + ".El", Greek));
        if (string.IsNullOrWhiteSpace(text.En)) problems.Add(new(field + ".En", English));
    }
}
