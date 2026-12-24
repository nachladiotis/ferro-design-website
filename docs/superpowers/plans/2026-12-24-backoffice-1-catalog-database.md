# Backoffice Step 1: Catalog in the Database Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The site reads its products and categories from PostgreSQL and looks exactly the same.

**Architecture:** At startup the site applies EF Core migrations, copies in the current catalog once, and loads everything into an immutable in-memory snapshot. Pages keep using the synchronous `ICatalog`, now backed by a store whose snapshot can be swapped in one step. In development without a database, the store holds the sample catalog.

**Tech Stack:** .NET 11, EF Core 11, `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 17.0.2, PostgreSQL, xUnit v3.

**Spec:** `docs/superpowers/specs/2026-12-24-backoffice-design.md`. This plan covers delivery step 1 only. Steps 2 (sign-in and backoffice) and 3 (site settings) get their own plans.

## Global Constraints

- Branch `feature/backoffice`. All projects target `net11.0` and live under `FerroDesign/`.
- No visible change to any page. No statuses, sign-in, uploads or site settings in this step.
- `ICatalog` stays synchronous and is the only way pages read the catalog.
- Production never shows sample data.
- Every setting works as an environment variable. No passwords in code or git.
- Prices are whole euros: `numeric(10,0)`.
- Never edit a migration that has been applied; add a new one.
- Leave `graphify-out/` alone. Commit messages end with the Claude co-author line.
- The owner's Aspire app may be running and locks `bin/`. Don't stop it: add `--artifacts-path <temp folder>` to build and test commands, or ask.

## Review Focus

1. Production starts while the database is down: the site stops with a clear message and never serves sample data (Task 4).
2. The database starts more slowly than the site: the site waits and then starts normally (Task 4).
3. The database is reachable but refuses the site, e.g. a wrong password: development reports it instead of quietly showing sample data (Task 4).
4. The site restarts after a product was deleted: the product does not come back (Task 3).
5. The catalog is empty, or a featured product is gone: pages still load (Task 1).

## Files

Paths in the tasks are inside `FerroDesign/FerroDesign.Web/`, except those starting with `FerroDesign.Tests/`, which are next to it.

| File in `FerroDesign.Web` | Responsibility |
|---|---|
| `Catalog/CatalogSnapshot.cs` (new) | Immutable catalog and all its queries |
| `Catalog/CatalogStore.cs` (new) | Holds the current snapshot; the registered `ICatalog` |
| `Catalog/InMemoryCatalog.cs` | Sample data only |
| `Data/SiteDbContext.cs`, `Data/Entities.cs` (new) | Database model |
| `Data/SiteDbContextFactory.cs`, `Data/Migrations/` (new) | Migrations |
| `Data/StartingData.cs` (new) | Copies the sample catalog into an empty database, once |
| `Data/CatalogLoader.cs` (new) | Reads the database into a `CatalogSnapshot` |
| `Data/DatabaseStartup.cs`, `Data/StartupRetry.cs` (new) | Startup order and what happens when the database is down |

---

### Task 1: Separate the catalog's queries from its sample data

**Files:**
- Create: `Catalog/CatalogSnapshot.cs`, `Catalog/CatalogStore.cs`, `FerroDesign.Tests/CatalogTests.cs`
- Modify: `Catalog/InMemoryCatalog.cs`, `Catalog/ICatalog.cs` (comment only), `Program.cs`, `Pages/Shared/_Layout.cshtml`

**Interfaces:**
- Produces:
  - `sealed class CatalogSnapshot(IReadOnlyList<Category> categories, IReadOnlyList<Product> products) : ICatalog`, plus `IReadOnlyList<Product> Products { get; }` and `static CatalogSnapshot Empty { get; }`
  - `sealed class CatalogStore : ICatalog` with `CatalogSnapshot Current { get; }` and `void Replace(CatalogSnapshot snapshot)`; starts as `Empty`
  - `static CatalogSnapshot InMemoryCatalog.CreateSample()`; `InMemoryCatalog` becomes a static class and keeps `Slugify`

- [ ] **Step 1: Commit what is already there**, as two commits: the design and this plan ("Add backoffice design and first plan"), then the owner's pending package updates in the four `.csproj` files ("Update packages"). Only do the second with the owner's agreement; otherwise ask how to keep them apart, since later tasks edit two of those files.

- [ ] **Step 2: Write the failing tests**

```csharp
[Fact]
public void Featured_skips_products_that_no_longer_exist()
{
    var sample = InMemoryCatalog.CreateSample();
    var catalog = new CatalogSnapshot(sample.Categories, sample.Products.Where(p => p.Code != "FD-C110").ToList());
    Assert.Equal(["FD-S051", "FD-C100", "FD-S050"], catalog.Featured().Select(p => p.Code));
}

[Fact]
public async Task Pages_load_with_an_empty_catalog()
{
    await using var site = new WebApplicationFactory<SharedResource>();
    using var client = site.CreateClient();
    site.Services.GetRequiredService<CatalogStore>().Replace(CatalogSnapshot.Empty);
    // Assert: GET "/" and GET "/en/about" are 200; GET "/category/tables" is 404
}
```

- [ ] **Step 3: Run** `dotnet test FerroDesign/FerroDesign.slnx --filter "FullyQualifiedName~CatalogTests"`. Expected: does not compile, the types are missing.
- [ ] **Step 4: Implement.** Move the query methods to `CatalogSnapshot` unchanged, except that `Featured()` skips missing codes. `CatalogStore` keeps its snapshot in a `volatile` field and forwards every `ICatalog` member to it. Register `CatalogStore` as a singleton and `ICatalog` as that same instance; until Task 4, fill it with `CreateSample()` at registration.
- [ ] **Step 5:** In `_Layout.cshtml`, leave out the `menu__preview` figure when there are no categories.
- [ ] **Step 6: Run** `dotnet test FerroDesign/FerroDesign.slnx --filter "Category!=Docker"`. Expected: 23 passed (21 existing, 2 new).
- [ ] **Step 7: Commit** "Separate catalog queries from sample data"

---

### Task 2: Database model and first migration

**Files:**
- Create: `Data/Entities.cs`, `Data/SiteDbContext.cs`, `Data/SiteDbContextFactory.cs`, `Data/Migrations/*`, the local tool manifest (made by the command in Step 1), `FerroDesign.Tests/TestDatabase.cs`, `FerroDesign.Tests/DatabaseTests.cs`
- Modify: `FerroDesign.Web.csproj`, `Program.cs`

**Interfaces:**
- Produces: `SiteDbContext(DbContextOptions<SiteDbContext>)` with these sets. Every entity except the join and the seed record has `int Id`; every `Position` is an `int` starting at 0. "Text" is the existing `Text(El, En)` record.

| Set | Entity and properties |
|---|---|
| `Categories` | `CategoryEntity`: `Slug` (unique), `Name`, `Intro`, `PhotoNote` (Text), `Position`, `Types`, `Products` |
| `CategoryTypes` | `CategoryTypeEntity`: `CategoryId`, `Key` (unique per category), `Name` (Text), `Position` |
| `Products` | `ProductEntity`: `CategoryId`, `CategoryTypeId`, `Slug` (unique), `Code` (unique), `Name`, `Summary`, `Description` (Text), `Price`, `PriceMax?`, `Position`, `AddedOn` (`DateOnly`), `Photos`, `Specifications`, `Materials`, `Sizes` |
| `ProductPhotos` | `ProductPhotoEntity`: `ProductId`, `Path`, `Position` |
| `Specifications` | `SpecificationEntity`: `ProductId`, `Label`, `Value` (Text), `Position` |
| `OptionGroups` | `OptionGroupEntity`: `Name` (Text), `Position`, `Materials` |
| `Materials` | `MaterialEntity`: `OptionGroupId`, `Name` (Text), `Colour`, `Position` |
| `ProductMaterials` | `ProductMaterialEntity`: key `ProductId` + `MaterialId`, `IsSelected` |
| `ProductSizes` | `ProductSizeEntity`: `ProductId`, `Label` (string), `Position`, `IsSelected` |
| `SeedRecords` | `SeedRecord`: key `Name` (string), `AppliedAt` (`DateTimeOffset`) |

- Deleting a product deletes its photos, specifications, sizes and material links. Deleting a category with products, a type in use or a material in use is refused by the database (`DeleteBehavior.Restrict`).
- An empty `Description` is stored as `Text("", "")`, never null.
- Produces for tests: `TestDatabase.CreateAsync(AppHostFixture fixture)` returning an `IAsyncDisposable` with `string ConnectionString` and `SiteDbContext CreateContext()`. It takes the server from `app.GetConnectionStringAsync("ferrodb")`, uses a database named `test_<guid>`, and drops it on dispose.

- [ ] **Step 1: Packages and tool.** In the web project replace `Aspire.Npgsql` with `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 17.0.2 and add `Microsoft.EntityFrameworkCore.Design` 11.0.1 (`PrivateAssets="all"`). From the repository root run `dotnet tool install dotnet-ef --version 11.0.1 --create-manifest-if-needed` (the globally installed 10.0.8 is too old).

- [ ] **Step 2: Write the failing tests** (`[Trait("Category", "Docker")]`)

```csharp
[Fact] public async Task Migrations_create_the_tables_and_match_the_model()
    // MigrateAsync on a TestDatabase.
    // Assert: GetPendingMigrationsAsync is empty; HasPendingModelChanges() is false; Products.CountAsync() is 0

[Fact] public async Task Two_products_cannot_share_a_code()
    // Assert: SaveChangesAsync throws DbUpdateException whose inner PostgresException.SqlState is "23505"

[Fact] public async Task Category_with_products_cannot_be_deleted()
    // Categories.Where(...).ExecuteDeleteAsync(). Assert: PostgresException, SqlState "23001" or "23503"
```

- [ ] **Step 3: Implement the entities and context.** Map every `Text` with `ComplexProperty` (checked with EF Core 11: gives `Name_El` and `Name_En`, both `NOT NULL`).
- [ ] **Step 4: Register** with `builder.AddNpgsqlDbContext<SiteDbContext>("ferrodb", s => s.DisableRetry = true)` in place of `AddNpgsqlDataSource`. EF's own retries are off because Task 4 handles waiting. A missing connection string does not fail registration, only resolving the context.
- [ ] **Step 5: Add `SiteDbContextFactory : IDesignTimeDbContextFactory<SiteDbContext>`** with a password-free localhost connection string, so migrations can be created without a database. Then run
  `dotnet ef migrations add CreateCatalog --project FerroDesign/FerroDesign.Web --output-dir Data/Migrations`
  and read the result: ten tables, `numeric(10,0)` prices, `date` for `AddedOn`, the unique indexes above.
- [ ] **Step 6: Run** `dotnet test FerroDesign/FerroDesign.slnx`. Expected: all pass, including the existing `HealthTests`.
- [ ] **Step 7: Commit** "Add catalog tables"

---

### Task 3: Copy the current catalog in, and read it back

**Files:**
- Create: `Data/StartingData.cs`, `Data/CatalogLoader.cs`, `FerroDesign.Tests/StartingDataTests.cs`
- Modify: `Catalog/Models.cs`

**Interfaces:**
- Consumes: Task 1's `CatalogSnapshot` and `InMemoryCatalog.CreateSample()`; Task 2's context and `TestDatabase`.
- Produces:
  - `static Task StartingData.AddCatalogAsync(SiteDbContext db, CatalogSnapshot source, CancellationToken cancellationToken)`
  - `static Task<CatalogSnapshot> CatalogLoader.LoadAsync(SiteDbContext db, CancellationToken cancellationToken)`
  - `static readonly Text OptionGroup.SizeName = new("Μέγεθος", "Size")`, also used by the sample data

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
[Fact] public async Task Catalog_read_from_the_database_equals_the_sample()
{
    // migrate, AddCatalogAsync(sample), LoadAsync
    Assert.Equal(Json(sample.Categories), Json(loaded.Categories));
    Assert.Equal(Json(sample.Products), Json(loaded.Products));
}
// Json: JsonSerializer.Serialize, with Product.Popularity set to 0 first. It becomes the position
// within the category, so its values differ while the order stays the same.

[Fact] public async Task Shared_materials_are_stored_once()
    // Assert: 2 option groups ("Top", "Base finish"), 7 materials, 6 product sizes

[Fact] public async Task Deleted_product_does_not_come_back()
    // AddCatalogAsync, delete FD-S040, AddCatalogAsync again. Assert: 51 products

[Fact] public async Task Emptied_catalog_stays_empty()
    // AddCatalogAsync, delete all products and categories, AddCatalogAsync again. Assert: 0 products
```

- [ ] **Step 2: Run** `dotnet test FerroDesign/FerroDesign.slnx --filter "FullyQualifiedName~StartingDataTests"`. Expected: does not compile.
- [ ] **Step 3: Implement `AddCatalogAsync`.** Return if `SeedRecords` has `"catalog"`. Otherwise add everything and the record in one `SaveChangesAsync`, so a failure leaves nothing half done. In the sample, an option group whose choices have a `Swatch` is a shared group, matched by English name; a group without swatches holds the product's sizes. A null description becomes `Text("", "")`.
- [ ] **Step 4: Implement `LoadAsync`.** `AsNoTracking().AsSplitQuery()`. Categories by `Position`; products by category position, then `Position`; every child list by `Position`. Rebuild a product's `Options` as its material groups in group order, then sizes under `OptionGroup.SizeName`. An empty description becomes null; `Popularity` is `Position`.
- [ ] **Step 5: Run** the command from Step 2. Expected: 4 passed.
- [ ] **Step 6: Commit** "Copy the current catalog into the database"

---

### Task 4: Startup, and what happens without a database

**Files:**
- Create: `Data/DatabaseStartup.cs`, `Data/StartupRetry.cs`, `FerroDesign.Tests/DatabaseStartupTests.cs`
- Modify: `Program.cs`

**Interfaces:**
- Consumes: `CatalogStore.Replace`, `StartingData.AddCatalogAsync`, `CatalogLoader.LoadAsync`, `InMemoryCatalog.CreateSample`.
- Produces:
  - `sealed class DatabaseStartup : IHostedService`, registered with `AddHostedService`. Hosted services start before the server accepts requests and do not run under `dotnet ef`. Steps 2 and 3 of the design add their own startup work here.
  - `static Task StartupRetry.RunAsync(Func<CancellationToken, Task> action, TimeSpan limit, TimeSpan delay, CancellationToken cancellationToken)`: repeats `action` while it fails with an unavailable database, then rethrows the last error once `limit` has passed. A zero limit means one attempt.
  - `static bool StartupRetry.IsDatabaseUnavailable(Exception error)`: true when `error` or any inner exception is an `NpgsqlException` with `IsTransient` true. The inner check matters because EF may wrap it.
  - Setting `Database__StartupTimeoutSeconds`, default 60.

| Environment | No connection string | Database unavailable | Any other database error |
|---|---|---|---|
| Development | Sample catalog, log information | One attempt, sample catalog, log warning | Startup fails |
| All others | Startup fails at once: waiting cannot help | Retry every 2 seconds up to the limit, then startup fails | Startup fails |

Failure messages name `ConnectionStrings__ferrodb` and never include the connection string.

- [ ] **Step 1: Write the failing tests**

```csharp
// Without Docker
[Fact] public async Task Retry_waits_for_a_database_that_starts_late()
    // action throws new NpgsqlException("x", new TimeoutException()) twice, then succeeds;
    // limit 5 s, delay 1 ms. Assert: called 3 times
[Fact] public async Task Retry_gives_up_at_once_on_other_errors()
    // action throws InvalidOperationException. Assert: called once, same exception
[Fact] public async Task Production_without_a_connection_string_does_not_start()
    // UseEnvironment("Production"). Assert: CreateClient() throws; message contains "ConnectionStrings__ferrodb"
[Fact] public async Task Production_with_the_database_down_does_not_start()
    // the connection string from HealthTests, Database:StartupTimeoutSeconds=1. Assert: CreateClient() throws

// With Docker, on a TestDatabase
[Fact] public async Task New_database_is_filled_and_shown()
    // Production. GET "/en/category/tables": 200, contains "Z Side Table"; Products.CountAsync() is 52
[Fact] public async Task Pages_come_from_the_database_not_the_sample()
    // start once, rename FD-S051 to Text("Δοκιμή", "Renamed"), start again.
    // Assert: GET "/en/product/z-side-table" contains "Renamed"
[Fact] public async Task Wrong_password_is_reported_in_development()
    // Assert: CreateClient() throws
```

- [ ] **Step 2: Run** `dotnet test FerroDesign/FerroDesign.slnx --filter "FullyQualifiedName~DatabaseStartupTests"`. Expected: does not compile.
- [ ] **Step 3: Implement** both classes. Order: migrate, `AddCatalogAsync`, `LoadAsync`, `Replace`. Resolve `SiteDbContext` in a new scope on every attempt. Remove Task 1's temporary `CreateSample()` at registration.
- [ ] **Step 4: Run** `dotnet test FerroDesign/FerroDesign.slnx`. Expected: all pass. `Database_down_leaves_pages_up_and_health_unhealthy` must pass unchanged.
- [ ] **Step 5: Commit** "Load the catalog from PostgreSQL at startup"

---

### Task 5: Check the whole site and update the guide

**Files:**
- Modify: `CLAUDE.md`, `FerroDesign.Tests/AppHostTests.cs`

- [ ] **Step 1: Extend the AppHost test** `Site_is_healthy_with_a_real_database`: also assert that the AppHost's `ferrodb` has 52 products. This proves the site used the database under Aspire.
- [ ] **Step 2: Compare pages.** Save `/`, `/en`, all 7 category pages and `/en/product/ferro-dining-table-180` from `main` and from this branch running under the AppHost. After removing form tokens and asset version strings, the HTML must be identical.
- [ ] **Step 3: Update `CLAUDE.md`:**
  - Catalog: `CatalogStore` and snapshots; `InMemoryCatalog` is sample and starting data; editing it does not change an existing database.
  - Replace "The site must keep working without a database" with the table in Task 4.
  - Commands: how to add a migration; migrations run at startup, so the site must stay a single container.
  - Settings: `Database__StartupTimeoutSeconds`.
  - "Not wired up yet": remove the line about the unused PostgreSQL connection.
- [ ] **Step 4: Run** `dotnet test FerroDesign/FerroDesign.slnx`. Expected: all pass.
- [ ] **Step 5: Commit** "Document the catalog database"
