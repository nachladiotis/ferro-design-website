using FerroDesign.Web;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Localization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddRazorPages(options => options.Conventions.Add(new CultureRouteConvention()))
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Sample data for now; swap for a PostgreSQL-backed ICatalog later.
builder.Services.AddSingleton<ICatalog, InMemoryCatalog>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Greek at "/", English under "/en". Runs before the 404 page so that page keeps the language.
app.UseRequestLocalization(Lang.CreateOptions());

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
