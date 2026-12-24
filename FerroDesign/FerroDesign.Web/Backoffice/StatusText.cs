using FerroDesign.Web.Data;

namespace FerroDesign.Web.Backoffice;

/// <summary>Product statuses as the backoffice calls them, in the order they are offered.</summary>
public static class StatusText
{
    public static IReadOnlyList<(ProductStatus Status, string Name, string Meaning)> All { get; } =
    [
        (ProductStatus.Visible, "Ορατό", "φαίνεται στο site και μπορεί να παραγγελθεί"),
        (ProductStatus.SoldOut, "Εξαντλημένο", "φαίνεται με σήμανση, χωρίς κουμπιά παραγγελίας"),
        (ProductStatus.Hidden, "Κρυφό", "δεν φαίνεται πουθενά"),
    ];

    public static string Of(ProductStatus status) => All.First(s => s.Status == status).Name;
}
