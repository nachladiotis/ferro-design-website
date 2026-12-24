# Backoffice Step 2: Sign-in and Catalog Screens Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The administrator signs in at `/backoffice` and manages products, categories, materials and photos, and the public site follows the Visible / Sold out / Hidden rules.

**Architecture:** Razor Pages under `Pages/Backoffice`, protected as a folder and drawn with their own layout. Page models stay thin: rules that can be tested without a database live in small classes under `Backoffice/`. Every save writes to PostgreSQL through `SiteDbContext`, then swaps a fresh snapshot into `CatalogStore`.

**Tech Stack:** Step 1's stack, plus ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` 11.0.1) and `Magick.NET-Q8-AnyCPU` 15.1.2.

**Spec:** `docs/superpowers/specs/2026-12-24-backoffice-design.md`. This plan covers delivery step 2. Home page, contact details and social links are step 3.

## Global Constraints

- Branch `feature/backoffice`. Paths are inside `FerroDesign/FerroDesign.Web/` unless they start with `FerroDesign.Tests/` or `FerroDesign.AppHost/`.
- Backoffice screens are in Greek only, written directly in the views. New public texts use `@L[...]` with Greek in `SharedResource.el.resx`.
- Use the tokens in `site.css`. Backoffice styles go in `wwwroot/css/backoffice.css` and scripts in `wwwroot/js/backoffice.js`. No libraries, no build step.
- Addresses and type keys never change once set. Prices are whole euros.
- Hidden products need only a code and a Greek name. Visible and Sold out ones must be complete.
- Files are deleted only after the database change succeeds.
- No passwords in code, git or logs. Every setting works as an environment variable.
- Every change is a POST with form protection. Never edit the `CreateCatalog` migration.
- Leave `graphify-out/` alone. Commit messages end with the Claude co-author line.
- If the owner's app is running it locks `bin/`: test a mirrored copy instead of stopping it.

## Review Focus

1. An English name with no Latin letters, or the same as another product's: the product still gets a usable, unique address (Task 3).
2. A phone photo taken sideways or in the iPhone's wider colours: it is saved upright with the right colours (Task 4).
3. A product is moved to another category while keeping its old type: it is refused, not saved with a type from elsewhere (Task 7).
4. A login link with someone else's address as the return page: the administrator is never sent off the site (Task 1).
5. The database goes down while the administrator is working: a clear Greek message, and nothing half saved (Task 1).

## Decisions made here

- Passwords need at least 10 characters, on top of Identity's default rules.
- Without "Remember me" the sign-in lasts until the browser closes, and at most 8 hours without activity.
- Photo changes on a product take effect at once; everything else waits for Save.
- **After this step the public site shows only Tables and Furniture bases, with 7 products,** until photos are added to the others. The spec asks for this.

---

### Task 1: Sign-in

**Files:**
- Create: `Backoffice/BackofficeOptions.cs`, `Backoffice/BackofficeUser.cs`, `Backoffice/DatabaseState.cs`, `Backoffice/BackofficeAvailability.cs`, `Pages/Backoffice/{Index,Login,Logout,Products/Index}.cshtml` with models, `Pages/Backoffice/{_ViewStart,_BackofficeLayout}.cshtml`, `wwwroot/css/backoffice.css`, a migration `AddUsers`, `FerroDesign.Tests/BackofficeSite.cs`, `FerroDesign.Tests/SignInTests.cs`
- Modify: `Data/SiteDbContext.cs`, `Data/DatabaseStartup.cs`, `Localization/CultureRouteConvention.cs`, `Program.cs`, `FerroDesign.Web.csproj`, `FerroDesign.AppHost/AppHost.cs`, `FerroDesign.Tests/AppHostFixture.cs`

**Interfaces:**
- Produces:
  - `SiteDbContext : IdentityUserContext<IdentityUser>` (users only, no role tables); call `base.OnModelCreating` first
  - `BackofficeOptions { string? Email; string? Password }`, bound to section `Backoffice`
  - `static Task BackofficeUser.EnsureCreatedAsync(UserManager<IdentityUser> users, BackofficeOptions options, ILogger logger)`, called from `DatabaseStartup.PrepareAsync` after the starting data
  - `DatabaseState { bool IsReady { get; set; } }`, a singleton set by `DatabaseStartup` once the catalog came from the database
  - Tests: `BackofficeSite.StartAsync(AppHostFixture fixture)`: a site in Production on its own `TestDatabase` with a seeded user and a temporary media folder. Members: `HttpClient Client` (base address `https://localhost`, no automatic redirects), `SiteDbContext CreateContext()`, `Task SignInAsync()`, `Task<HttpResponseMessage> PostAsync(string url, params (string Name, string Value)[] fields)`, which first loads the page for its form protection token

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
Backoffice_asks_for_sign_in()            // GET /backoffice/products: 302 to /backoffice/login?ReturnUrl=...
Sign_in_opens_the_backoffice()           // right password, then GET /backoffice/products: 200
Wrong_password_is_refused()              // 200 with "Λάθος email ή κωδικός", still signed out
Five_wrong_passwords_lock_the_account()  // 5 wrong, then the right one: still refused, same message
Sign_in_never_leaves_the_site()          // returnUrl=https://example.com and //example.com: 302 to /backoffice
Sign_out_ends_the_session()              // POST /backoffice/logout, then products redirects to login
Backoffice_has_no_english_address()      // GET /en/backoffice/login: 404
Changed_password_survives_a_restart()    // change it with UserManager, start a second site on the same database
                                         // with the original variables: new password works, old one does not; 1 user
Weak_password_leaves_the_site_running()  // Backoffice:Password=abc: GET / is 200, no user, log names
                                         // Backoffice__Password and does not contain "abc"
// Without Docker:
Backoffice_without_a_database_says_so()  // Development, no connection string: GET /backoffice/login is 503,
                                         // contains "Η βάση δεδομένων δεν είναι διαθέσιμη"
Lost_database_gives_the_same_page()      // BackofficeAvailability with a next step that throws a transient
                                         // NpgsqlException: 503; any other exception passes through
```

- [ ] **Step 2: Run** the `SignInTests`. Expected: does not compile.
- [ ] **Step 3: Implement sign-in.** `AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies()` and `AddIdentityCore<IdentityUser>().AddEntityFrameworkStores<SiteDbContext>().AddSignInManager().AddDefaultTokenProviders()` (checked with 11.0.1). Cookie: name `ferro-backoffice`, path `/backoffice`, `Secure` always outside Development, `SameSite=Lax`, login path `/backoffice/login`. Add `UseAuthentication()` before `UseAuthorization()`. Protect with `AuthorizeFolder("/Backoffice")` and allow only `Login` anonymously. Sign in with `lockoutOnFailure: true`.
- [ ] **Step 4: Keep the backoffice out of `/en`.** `CultureRouteConvention` skips pages whose `ViewEnginePath` starts with `/Backoffice/`.
- [ ] **Step 5: Implement `BackofficeAvailability`**, middleware for `/backoffice` placed before `UseAuthentication()`. It answers 503 with a small Greek page when `DatabaseState.IsReady` is false, or when the request fails with `StartupRetry.IsDatabaseUnavailable`.
- [ ] **Step 6: AppHost.** Pass `Backoffice__Email` = `admin@ferrodesign.test` and `Backoffice__Password` from `AddParameter("backoffice-password", new GenerateParameterDefault { MinLength = 16, MinLower = 1, MinUpper = 1, MinNumeric = 1, MinSpecial = 1 }, secret: true, persist: true)`. Aspire generates it once, keeps it in user secrets, and shows it in the dashboard. The test fixture passes its own value.
- [ ] **Step 7: Layout.** `_BackofficeLayout`: logo, the five menu entries from the spec (the last two are added in step 3), sign out as a POST form, `noindex`, link to the public site. `/backoffice` redirects to products, which is only a heading for now.
- [ ] **Step 8:** Add the migration. Run the whole suite. Expected: all pass. **Commit** "Add backoffice sign-in"

---

### Task 2: Change and reset the password

**Files:**
- Create: `Pages/Backoffice/{ChangePassword,ForgotPassword,ResetPassword}.cshtml` with models, `FerroDesign.Tests/PasswordTests.cs`

**Interfaces:** consumes `BackofficeSite` and `IEmailSender`. In tests, replace `IEmailSender` with one that records messages.

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
Changing_the_password_needs_the_current_one()   // wrong current: error, old password still works
Reset_link_sets_a_new_password()                // take the link from the recorded email, post a new password, sign in
Reset_link_works_once()                         // second use: "Ο σύνδεσμος δεν ισχύει πια"
Forgotten_password_does_not_reveal_accounts()   // known and unknown email: same status and same text; 1 email sent
Failed_email_does_not_break_the_page()          // sender throws: same answer, error logged
```

- [ ] **Step 2: Run** them. Expected: fail with 404.
- [ ] **Step 3: Implement** with `ChangePasswordAsync`, `GeneratePasswordResetTokenAsync` and `ResetPasswordAsync`. The two reset pages are anonymous. After a change or reset, sign in again and link to it from the layout. The token goes in the link Base64Url-encoded.
- [ ] **Step 4: Run** the whole suite. Expected: all pass. **Commit** "Let the administrator change and reset the password"

---

### Task 3: Statuses and the public site's rules

**Files:**
- Create: `Backoffice/PublishingRules.cs`, `Backoffice/Addresses.cs`, `Backoffice/CatalogPublisher.cs`, a migration `AddStatuses`, `FerroDesign.Tests/{PublishingTests,PublicRulesTests}.cs`
- Modify: `Data/Entities.cs`, `Data/SiteDbContext.cs`, `Data/StartingData.cs`, `Data/CatalogLoader.cs`, `Catalog/Models.cs`, `Catalog/InMemoryCatalog.cs`, `Pages/{Index,Category,Product}.cshtml`, `Pages/Shared/{_Layout,_ProductCard}.cshtml`, `wwwroot/js/site.js`, `wwwroot/css/site.css`, `SharedResource.el.resx`, `FerroDesign.Tests/StartingDataTests.cs`

**Interfaces:**
- Database changes:
  - `ProductEntity`: `ProductStatus Status` (`Hidden` = 0, `Visible` = 1, `SoldOut` = 2); `Slug`, `CategoryTypeId`, `Price` and `AddedOn` become nullable
  - `CategoryEntity`: `bool IsVisible`, `string? PhotoPath`, `Slug` becomes nullable, `PhotoNote` is removed
- Public model changes: `Category(string Slug, Text Name, Text Intro, IReadOnlyList<CategoryType> Types, Photo? Cover)` with `CategoryType(string Key, Text Name)`; `Product.IsSoldOut`. Pages use the stored `Key`, so renaming a type keeps its links.
- Produces:
  - `PublishingRules.Check(ProductEntity product) : IReadOnlyList<Problem>` and `Check(CategoryEntity category)`, with `Problem(string Field, string Message)`; empty means it may be shown
  - `Addresses.Create(string english, string fallback, IReadOnlySet<string> taken) : string`. The fallback is the code for products, `category` for categories and `type` for types.
  - `CatalogPublisher.RefreshAsync(CancellationToken)`: loads and replaces the snapshot, one refresh at a time so an older one never wins

- [ ] **Step 1: Write the failing tests without Docker**

```csharp
Address_comes_from_the_english_name()   // "Z Side Table" -> "z-side-table"
Taken_address_gets_a_number()           // taken {"z-side-table"} -> "z-side-table-2"
Name_without_latin_letters_uses_the_code()  // "Τραπέζι", fallback "FD-S051" -> "fd-s051"
Complete_product_can_be_shown()         // Check(...) is empty
Missing_part_stops_publishing(...)      // one case each: Greek or English name, Greek or English summary, type,
                                        // price, photo, half-written description, half-written specification
Highest_price_must_be_above_the_price()
Sample_catalog_still_shows_everything() // Development without a database: 52 products, 7 categories
```

- [ ] **Step 2: Write the failing tests with Docker**, changing data directly and calling `RefreshAsync`

```csharp
Existing_products_get_their_status()    // migrate to CreateCatalog, insert one product with a photo and one without,
                                        // migrate on: Visible and Hidden; the hidden one keeps its Slug, AddedOn is null
Hidden_product_is_nowhere()             // not in its category or the count; its address gives 404
Sold_out_product_can_be_asked_about()   // /en: "Sold out" on the card and page, "Ask about this piece" present,
                                        // no "Order by email", mail subject starts "Question:"
Empty_or_hidden_category_is_nowhere()   // not in the menu or on the home page; address 404; its products 404 too
Category_without_a_photo_uses_its_first_products_cover()
Renamed_type_keeps_its_link()           // rename "Side": /en/category/tables?type=side still filters
Home_page_without_featured_products_hides_the_section()
```

- [ ] **Step 3: Run** both. Expected: does not compile.
- [ ] **Step 4: Implement the model and migration.** The migration sets `Status` to Visible where a photo exists and clears `AddedOn` for the rest; all categories become visible. `StartingData` applies the same rule to a new database. Read the generated SQL: only `PhotoNote` columns may be dropped.
- [ ] **Step 5: Implement loading and views.** The loader leaves out hidden products, hidden categories and categories with nothing to show. Where a photo exists, home page cards and the menu preview show it; without one (sample data only) the grey box holds the category name. The "See all tables" link appears only when that category is shown. New texts:

| English | Greek |
|---|---|
| Sold out | Εξαντλήθηκε |
| Ask about this piece | Ρωτήστε για αυτό το κομμάτι |
| Question: {0} ({1}) | Ερώτηση: {0} ({1}) |
| Hello, I would like to ask about {0} ({1}). | Γεια σας, θα ήθελα να ρωτήσω για το {0} ({1}). |
| This piece is sold out. Ask us when it will be available again, or for a similar one made for you. | Το κομμάτι έχει εξαντληθεί. Ρωτήστε μας πότε θα είναι ξανά διαθέσιμο ή για ένα παρόμοιο, φτιαγμένο για εσάς. |

- [ ] **Step 6: Update `StartingDataTests`:** the loaded catalog equals the sample's 7 products with photos and their 2 categories; the database still holds 52 and 7.
- [ ] **Step 7: Run** the whole suite. Expected: all pass. **Commit** "Add product statuses and visibility rules"

---

### Task 4: Photo storage

**Files:**
- Create: `Backoffice/PhotoStore.cs`, `Backoffice/MediaOptions.cs`, `FerroDesign.Tests/PhotoStoreTests.cs`
- Modify: `Program.cs`, `FerroDesign.Web.csproj`, `.gitignore`

**Interfaces:**
- Produces:
  - `PhotoStore.SaveAsync(Stream content, CancellationToken) : Task<PhotoResult>`; `PhotoResult(Photo? Photo, string? Error)`, with the error in Greek. The photo's path is `~/media/<guid>`, so the existing `-600.jpg` and `-1200.jpg` names apply.
  - `PhotoStore.Delete(string path)`: deletes both sizes; ignores any path that is not exactly `~/media/<guid>`
  - `MediaOptions { string? Path }`, section `Media`. Development defaults to `App_Data/media`, which git ignores.

- [ ] **Step 1: Write the failing tests**, making the images in code

```csharp
Photo_is_saved_in_both_sizes(jpeg | png | webp)   // 450x600 and 900x1200 JPEGs
Sideways_phone_photo_is_saved_upright()           // orientation tag 6, red left half: check a pixel's place
Location_is_removed()                             // input with GPS tags: output has no EXIF profile
Wide_colour_photo_is_converted_to_srgb()          // Display P3 input: known pixel within 3 of its sRGB value
Small_photo_is_refused()                          // 800x1200: message contains "900 × 1200"
Huge_photo_is_refused_before_decoding()           // header says 20000x20000
Other_files_are_refused(text | svg | pdf | truncated jpeg)
Deleting_never_leaves_the_media_folder()          // "~/images/products/fd-s051/1", "~/media/../x": nothing deleted
```

- [ ] **Step 2: Run** them. Expected: does not compile.
- [ ] **Step 3: Implement.** Order matters: check the first bytes for JPEG, PNG or WebP; read the header and refuse over 50 megapixels; decode with that format forced, so ImageMagick never guesses (it recognises SVG); treat decoder warnings as errors, because it accepts truncated files otherwise; rotate; convert to sRGB; strip metadata; scale and crop from the centre; write to a temporary name, then rename. One photo at a time, to limit memory.
- [ ] **Step 4: Serve the folder** at `/media` with a one-year immutable cache. In production without `Media__Path`, or when the folder is not writable, log an error at startup and refuse uploads with a clear message; the site still runs.
- [ ] **Step 5: Run** the whole suite. Expected: all pass. **Commit** "Store and resize uploaded photos"

---

### Task 5: Materials screen

**Files:**
- Create: `Pages/Backoffice/Materials/{Index,Edit}.cshtml` with models, `wwwroot/js/backoffice.js`, `FerroDesign.Tests/MaterialsTests.cs`

**Interfaces:**
- Produces the shared form pieces that Tasks 6 and 7 reuse:
  - `Pages/Backoffice/_TextPair.cshtml`: Greek and English inputs side by side for a `TextInput { string? El; string? En }`
  - `data-rows` in `backoffice.js`: add, remove and move rows from a `<template>`, posting an `.Index` field per row so gaps are allowed
  - `data-unsaved`: asks before leaving a changed form; `data-confirm`: asks before a delete
- Input is trimmed. Limits: names 100, summaries 200, specification texts 200, descriptions and intros 4000, code 20.

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
Renamed_material_changes_on_every_product()   // "Oak" -> "Light oak": both dining table pages show it (made Visible first)
New_material_is_added_last()
Material_needs_both_languages_and_a_colour()  // errors next to the fields, typed values kept, nothing saved
Colour_must_be_a_hex_value()                  // "red;background:url(x)" refused; pattern ^#[0-9a-fA-F]{6}$
Material_in_use_cannot_be_deleted()           // message names a product that uses it
Option_group_in_use_cannot_be_deleted()
```

- [ ] **Step 2: Run** them. Expected: fail with 404.
- [ ] **Step 3: Implement.** The list shows each group with its swatches. The group form has its names and rows of Greek, English, colour and order. Save, call `RefreshAsync`, redirect with a "Αποθηκεύτηκε" message.
- [ ] **Step 4: Run** the whole suite. Expected: all pass. **Commit** "Add the materials screen"

---

### Task 6: Category screens

**Files:**
- Create: `Pages/Backoffice/Categories/{Index,Edit}.cshtml` with models, `FerroDesign.Tests/CategoriesTests.cs`

**Interfaces:**
- Consumes: `PublishingRules`, `Addresses`, `CatalogPublisher`, `PhotoStore`, Task 5's form pieces.
- Produces: `OnPostReorderAsync(int[] ids)` and `data-reorder` in `backoffice.js` (dragging, plus up and down buttons); Task 7 uses both.

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
New_category_appears_once_it_has_a_visible_product()  // address set from the English name on first show
Renamed_category_keeps_its_address()
Showing_a_category_needs_both_languages()             // hidden saves with Greek only; visible is refused
Category_with_products_cannot_be_deleted()            // message gives the number of products
Type_in_use_cannot_be_removed()                       // message names a product
New_type_gets_a_key_that_never_changes()
Category_photo_can_be_added_and_removed()             // file gone after removal
Reordering_changes_the_menu()                         // unknown ids ignored, missing ones kept at the end
```

- [ ] **Step 2: Run** them. Expected: fail with 404.
- [ ] **Step 3: Implement.** The list shows photo, name, number of products, and whether it is on the site; when it is set to visible but has nothing to show, it says so. Types are rows in the category form and always need both languages.
- [ ] **Step 4: Run** the whole suite. Expected: all pass. **Commit** "Add category screens"

---

### Task 7: Product list and form

**Files:**
- Create: `Pages/Backoffice/Products/Edit.cshtml` with model, `Backoffice/ProductInput.cs`, `Backoffice/ProductEditor.cs`, `FerroDesign.Tests/ProductsTests.cs`
- Modify: `Pages/Backoffice/Products/Index.cshtml` and model

**Interfaces:**
- `ProductInput`: every product field from the spec, `Status`, `MaterialIds`, `SelectedMaterialIds`, rows of `Specifications` and `Sizes`
- `ProductEditor.SaveAsync(int? id, ProductInput input, CancellationToken) : Task<SaveResult>`; `SaveResult(int Id, IReadOnlyList<Problem> Problems)`. With problems nothing is saved.
- `ProductEditor.DeleteAsync(int id, CancellationToken)`

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
Draft_needs_only_a_code_and_a_greek_name()
Published_product_appears_on_the_site()       // new product + photo + Visible: listed, address set, AddedOn is today
Incomplete_product_cannot_be_shown()          // each problem next to its field, typed values kept, nothing saved
Shown_product_cannot_be_saved_incomplete()    // clear the English name of a Visible one: refused
Renamed_product_keeps_its_address()
Hidden_and_shown_again_keeps_address_and_date()
Code_must_be_unique()                         // "fd-s051" refused too
Type_must_belong_to_the_category()            // Tables with a type from Benches: refused
Moved_product_goes_last_in_its_new_category()
Options_and_sizes_are_saved()                 // unticked preselected material: the first ticked one is used
Deleted_product_is_gone_with_its_photos()     // uploaded files gone, address 404
List_filters_by_category_and_status()
Reordering_changes_the_popular_order()        // only when one category and all statuses are listed
```

- [ ] **Step 2: Run** them. Expected: fail with 404.
- [ ] **Step 3: Implement the list** as in the spec's sketch, with a note on products whose category is hidden, and a hint to pick a category for reordering.
- [ ] **Step 4: Implement the form and editor.** New products start Hidden, in the first category. The type list follows the chosen category. A code taken at the last moment (unique violation) gives the same message as the check.
- [ ] **Step 5: Run** the whole suite. Expected: all pass. **Commit** "Add product list and form"

---

### Task 8: Product photos and preview

**Files:**
- Create: `Pages/Backoffice/Products/Preview.cshtml` with model, `Pages/Shared/_ProductPage.cshtml`, `FerroDesign.Tests/ProductPhotosTests.cs`
- Modify: `Pages/Product.cshtml`, `Pages/Backoffice/Products/Edit.cshtml` and model, `Data/CatalogLoader.cs`, `Localization/Lang.cs`, `Pages/Shared/_Layout.cshtml`, `wwwroot/js/backoffice.js`

**Interfaces:**
- Handlers on the product form: `AddPhoto` (one file, returns JSON with the photo or a Greek error), `RemovePhoto(int photoId)`, `ReorderPhotos(int[] ids)`
- `CatalogLoader.LoadProductAsync(SiteDbContext db, int id, CancellationToken) : Task<(Product Product, Category Category)?>`, whatever the status; gaps stay empty
- `_ProductPage` holds today's product page markup, used by the public page and the preview

- [ ] **Step 1: Write the failing tests** (Docker)

```csharp
Uploaded_photo_shows_on_the_product_page()   // and its file is served from /media
Refused_photo_says_why()                     // 400 with the Greek message, no database row, no file
Too_large_file_is_refused()                  // over 20 MB
First_photo_is_the_cover()                   // reorder, then the category card shows the new first
Last_photo_of_a_shown_product_stays()        // refused; allowed once hidden
Photos_need_sign_in()                        // AddPhoto signed out: no file saved
Hidden_product_can_be_previewed()            // signed in: 200 in Greek and with ?lang=en; signed out: login
Preview_shows_gaps()                         // a draft with only a code and Greek name: 200 in both languages
```

- [ ] **Step 2: Run** them. Expected: fail.
- [ ] **Step 3: Implement photos.** The script uploads chosen files one after another with a progress bar, using `accept="image/jpeg,image/png,image/webp"` so iPhones convert their own format. If saving the row fails, delete the new files.
- [ ] **Step 4: Implement the preview** at `/backoffice/products/{id}/preview`, in the public layout, with a bar showing the status, a language switch and a way back. In `Lang`, `?lang=en` counts only on that address. The normal language switch is hidden there.
- [ ] **Step 5: Run** the whole suite. Expected: all pass, and the public product page tests pass unchanged. **Commit** "Add product photos and preview"

---

### Task 9: Try it as the administrator, and update the guide

**Files:** Modify: `CLAUDE.md`, and whatever the check shows needs fixing

- [ ] **Step 1: Walk through in the browser** at 1280 and 375 px wide: sign in; create a category, a material and a product with three photos; preview both languages; publish; mark sold out; reorder; hide; delete; sign out. Check that nothing scrolls sideways, every control works with the keyboard, and the console has no errors. Show the owner screenshots of the list and the form.
- [ ] **Step 2: Compare the public site** with the previous commit for the 7 visible products in both languages. Only category photos, counts and the missing hidden items may differ.
- [ ] **Step 3: Update `CLAUDE.md`:** how the backoffice is organised; statuses and address rules; `CatalogPublisher.RefreshAsync` after every change; the variables `Backoffice__Email`, `Backoffice__Password`, `Media__Path` and `AllowedHosts`; the photo volume and its write permission for the container's user; a reverse proxy must allow 25 MB uploads; the database user must be allowed to create tables; where to find the local password.
- [ ] **Step 4: Run** the whole suite. Expected: all pass. **Commit** "Document the backoffice"
