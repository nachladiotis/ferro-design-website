using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public class DatabaseTests(AppHostFixture fixture)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migrations_create_the_tables_and_match_the_model()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using var db = database.CreateContext();

        await db.Database.MigrateAsync(Cancel);

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Cancel));
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(0, await db.Products.CountAsync(Cancel));
    }

    [Fact]
    public async Task Two_products_cannot_share_a_code()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using var db = database.CreateContext();
        await db.Database.MigrateAsync(Cancel);
        var category = Category();
        category.Products.Add(Product("first", "FD-1", category));
        category.Products.Add(Product("second", "FD-1", category));
        db.Add(category);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Cancel));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
    }

    [Fact]
    public async Task Category_with_products_cannot_be_deleted()
    {
        await using var database = await TestDatabase.CreateAsync(fixture);
        await using var db = database.CreateContext();
        await db.Database.MigrateAsync(Cancel);
        var category = Category();
        category.Products.Add(Product("first", "FD-1", category));
        db.Add(category);
        await db.SaveChangesAsync(Cancel);

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Categories.ExecuteDeleteAsync(Cancel));

        Assert.Contains(error.SqlState, new[] { PostgresErrorCodes.RestrictViolation, PostgresErrorCodes.ForeignKeyViolation });
    }

    private static CategoryEntity Category() => new()
    {
        Slug = "tables",
        Name = new Text("Τραπέζια", "Tables"),
        Intro = new Text("", ""),
        PhotoNote = new Text("", ""),
        Types = { new CategoryTypeEntity { Key = "side", Name = new Text("Βοηθητικά", "Side") } },
    };

    private static ProductEntity Product(string slug, string code, CategoryEntity category) => new()
    {
        Slug = slug,
        Code = code,
        Name = new Text(slug, slug),
        Summary = new Text("", ""),
        Description = new Text("", ""),
        Price = 100,
        Type = category.Types[0],
    };
}
