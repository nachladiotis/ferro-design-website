using FerroDesign.Web;
using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using FerroDesign.Web.Email;
using FerroDesign.Web.Localization;

var builder = WebApplication.CreateBuilder(args);

// Health checks, logs and tracing; the connection string comes from the AppHost or the server's settings.
builder.AddServiceDefaults();
// EF Core's own retries are off: DatabaseStartup does the waiting.
builder.AddNpgsqlDbContext<SiteDbContext>("ferrodb", settings => settings.DisableRetry = true);

// Add services to the container.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddRazorPages(options =>
    {
        options.Conventions.Add(new CultureRouteConvention());
        options.Conventions.AuthorizeFolder("/Backoffice");
        options.Conventions.AllowAnonymousToPage("/Backoffice/Login");
        options.Conventions.AllowAnonymousToPage("/Backoffice/ForgotPassword");
        options.Conventions.AllowAnonymousToPage("/Backoffice/ResetPassword");
    })
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Pages read the catalog from memory; DatabaseStartup fills it before the first request.
builder.Services.AddSingleton<CatalogStore>();
builder.Services.AddSingleton<ICatalog>(services => services.GetRequiredService<CatalogStore>());
builder.Services.AddHostedService<DatabaseStartup>();
builder.AddBackoffice();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

var app = builder.Build();
app.CheckAllowedHosts();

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
app.UseUploadedPhotos();

app.UseRouting();

// Before sign-in, which already needs the database.
app.UseMiddleware<BackofficeAvailability>();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapDefaultEndpoints();

app.Run();
