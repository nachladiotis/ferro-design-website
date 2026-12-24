using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using FerroDesign.Web;
using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Data;
using FerroDesign.Web.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace FerroDesign.Tests;

/// <summary>The site in Production, on its own database, with one administrator and a temporary photo folder.</summary>
public sealed partial class BackofficeSite : IAsyncDisposable
{
    public const string Email = "admin@ferrodesign.test";
    public const string Password = "Test-Passw0rd!";

    private readonly TestDatabase _database;
    private readonly bool _ownsDatabase;
    private readonly WebApplicationFactory<SharedResource> _site;

    private BackofficeSite(TestDatabase database, bool ownsDatabase, string password, string? allowedHosts = null)
    {
        _database = database;
        _ownsDatabase = ownsDatabase;
        MediaFolder = Path.Combine(Path.GetTempPath(), $"ferro-media-{Guid.NewGuid():N}");
        _site = new WebApplicationFactory<SharedResource>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:ferrodb", database.ConnectionString);
            builder.UseSetting("Backoffice:Email", Email);
            builder.UseSetting("Backoffice:Password", password);
            builder.UseSetting("Media:Path", MediaFolder);
            if (allowedHosts is not null) builder.UseSetting("AllowedHosts", allowedHosts);
            builder.ConfigureLogging(logging => logging.AddProvider(Logs));
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Emails)));
        });
        Client = NewClient();
    }

    public HttpClient Client { get; }
    public string MediaFolder { get; }
    public RecordedLogs Logs { get; } = new();
    public RecordedEmails Emails { get; } = new();
    public IServiceProvider Services => _site.Services;

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public static async Task<BackofficeSite> StartAsync(AppHostFixture fixture, string password = Password, string? allowedHosts = null) =>
        new(await TestDatabase.CreateAsync(fixture), ownsDatabase: true, password, allowedHosts);

    /// <summary>A second start of the site on the same database, as after an update.</summary>
    public BackofficeSite StartAgain() => new(_database, ownsDatabase: false, Password);

    /// <summary>A separate browser: its own cookies, no automatic redirects.</summary>
    public HttpClient NewClient() => _site.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    public SiteDbContext CreateContext() => _database.CreateContext();

    /// <summary>Changes the database directly, then shows the result on the site as a saved form would.</summary>
    public async Task ChangeAsync(Func<SiteDbContext, Task> change)
    {
        await using var db = CreateContext();
        await change(db);
        await db.SaveChangesAsync(Cancel);
        await Services.GetRequiredService<CatalogPublisher>().RefreshAsync(Cancel);
    }

    public async Task SignInAsync()
    {
        using var response = await SignInAsync(Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    /// <param name="client">Another browser than <see cref="Client"/>, from <see cref="NewClient"/>.</param>
    public Task<HttpResponseMessage> SignInAsync(string password, string query = "", HttpClient? client = null) =>
        SendAsync(client ?? Client, "/backoffice/login" + query, "/backoffice/login" + query, [("Email", Email), ("Password", password)]);

    public Task<string> GetAsync(string url) => GetAsync(Client, url);

    private static async Task<string> GetAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, Cancel);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync(response);
    }

    public async Task<HttpStatusCode> StatusAsync(string url)
    {
        using var response = await Client.GetAsync(url, Cancel);
        return response.StatusCode;
    }

    /// <summary>Loads the page for its form protection token, then posts the fields to the same address.</summary>
    public Task<HttpResponseMessage> PostAsync(string url, params (string Name, string Value)[] fields) =>
        PostFromAsync(url, url, fields);

    /// <summary>Posts to an address that has no page of its own, with the token of the page that holds the form.</summary>
    public Task<HttpResponseMessage> PostFromAsync(string page, string url, params (string Name, string Value)[] fields) =>
        SendAsync(Client, page, url, fields);

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string page, string url, (string Name, string Value)[] fields)
    {
        var form = fields.Select(f => KeyValuePair.Create(f.Name, f.Value))
            .Append(KeyValuePair.Create("__RequestVerificationToken", await TokenAsync(client, page)));
        return await client.PostAsync(url, new FormUrlEncodedContent(form), Cancel);
    }

    /// <summary>Posts a form that includes a file.</summary>
    public async Task<HttpResponseMessage> PostFileAsync(string url, string name, byte[] file, (string Name, string Value)[] fields, string? page = null)
    {
        using var form = new MultipartFormDataContent();
        foreach (var field in fields) form.Add(new StringContent(field.Value), field.Name);
        form.Add(new StringContent(await TokenAsync(page ?? url)), "__RequestVerificationToken");
        form.Add(new ByteArrayContent(file), name, "photo.jpg");
        return await Client.PostAsync(url, form, Cancel);
    }

    public Task<string> TokenAsync(string page) => TokenAsync(Client, page);

    private static async Task<string> TokenAsync(HttpClient client, string page) =>
        Token().Match(await GetAsync(client, page)).Groups[1].Value;

    /// <summary>The page's text with HTML codes such as &amp;#x3A9; turned back into letters.</summary>
    public static async Task<string> ReadAsync(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancel));

    /// <summary>Names of the form fields that have an error message next to them, in page order.</summary>
    public static string[] FieldsWithErrors(string page) => FieldError().Matches(page).Select(m => m.Groups[1].Value).ToArray();

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _site.DisposeAsync();
        if (_ownsDatabase) await _database.DisposeAsync();
        if (Directory.Exists(MediaFolder)) Directory.Delete(MediaFolder, recursive: true);
    }

    [GeneratedRegex("data-error-for=\"([^\"]+)\"")]
    private static partial Regex FieldError();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex Token();
}

public sealed class RecordedEmails : IEmailSender
{
    public ConcurrentQueue<(string To, string Subject, string Body)> Sent { get; } = new();

    public bool Fails { get; set; }

    public Task SendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken cancellationToken = default)
    {
        if (Fails) throw new InvalidOperationException("Email:Host is not configured.");
        Sent.Enqueue((to, subject, body));
        return Task.CompletedTask;
    }
}

public sealed class RecordedLogs : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<string> _lines = new();

    public string Text => string.Join('\n', _lines);

    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _lines.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");

    public void Dispose()
    {
    }
}
