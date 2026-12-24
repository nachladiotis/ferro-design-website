using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;

namespace FerroDesign.Web.Backoffice;

public static class BackofficeSetup
{
    private static readonly TimeSpan RememberedFor = TimeSpan.FromDays(14);
    private static readonly TimeSpan SessionWithoutActivity = TimeSpan.FromHours(8);

    /// <summary>Sign-in for the backoffice: ASP.NET Core Identity with one user, no roles and our own pages.</summary>
    public static void AddBackoffice(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<BackofficeOptions>(builder.Configuration.GetSection("Backoffice"));
        builder.Services.AddSingleton<DatabaseState>();
        builder.Services.AddSingleton<CatalogPublisher>();
        builder.Services.AddScoped<ProductEditor>();
        builder.Services.AddScoped<ProductPhotos>();
        builder.Services.AddSingleton(services =>
        {
            var folder = builder.Configuration.GetSection("Media").Get<MediaOptions>()?.Path;
            if (string.IsNullOrWhiteSpace(folder) && builder.Environment.IsDevelopment())
            {
                folder = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "media");
            }

            return new PhotoStore(folder, services.GetRequiredService<ILogger<PhotoStore>>());
        });

        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.AddIdentityCore<IdentityUser>(options =>
            {
                options.Password.RequiredLength = 10;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<SiteDbContext>()
            .AddSignInManager()
            .AddErrorDescriber<GreekIdentityErrors>()
            .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/backoffice/login";
            options.Cookie.Name = "ferro-backoffice";
            // Public pages never receive the cookie, so they never need the database to check it.
            options.Cookie.Path = "/backoffice";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = RememberedFor;
            options.SlidingExpiration = true;
            options.Events.OnSigningIn = context =>
            {
                if (!context.Properties.IsPersistent)
                {
                    context.Properties.ExpiresUtc = DateTimeOffset.UtcNow + SessionWithoutActivity;
                }

                return Task.CompletedTask;
            };
        });
    }

    /// <summary>Password reset links use the address of the request, so only the site's own domains may be accepted.</summary>
    public static void CheckAllowedHosts(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && app.Configuration["AllowedHosts"] is null or "" or "*")
        {
            app.Logger.LogError("AllowedHosts is not set to the site's domains, so a password reset email could link to someone else's site.");
        }
    }

    /// <summary>Serves uploaded photos under "/media". A changed photo gets a new name, so browsers may keep them.</summary>
    public static void UseUploadedPhotos(this WebApplication app)
    {
        if (app.Services.GetRequiredService<PhotoStore>().Folder is not { } folder)
        {
            return;
        }

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(folder),
            RequestPath = "/media",
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                context.Context.Response.Headers.XContentTypeOptions = "nosniff";
            },
        });
    }
}
