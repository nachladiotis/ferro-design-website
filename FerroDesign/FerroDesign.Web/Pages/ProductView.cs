using FerroDesign.Web.Catalog;

namespace FerroDesign.Web.Pages;

/// <summary>Model of _ProductPage, shown on the site and in the backoffice preview.</summary>
public sealed record ProductView(Product Product, Category Category, IReadOnlyList<Product> Related);
