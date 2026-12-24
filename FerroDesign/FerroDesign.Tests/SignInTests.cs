using System.Net;
using FerroDesign.Web;
using FerroDesign.Web.Backoffice;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace FerroDesign.Tests;

public class SignInTests(AppHostFixture fixture)
{
    private const string Products = "/backoffice/products";
    private const string Refused = "Λάθος email ή κωδικός";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact, Trait("Category", "Docker")]
    public async Task Backoffice_asks_for_sign_in()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        using var response = await site.Client.GetAsync(Products, Cancel);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/backoffice/login?ReturnUrl=%2Fbackoffice%2Fproducts", response.Headers.Location!.PathAndQuery);
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Sign_in_opens_the_backoffice()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        await site.SignInAsync();

        Assert.Contains("Προϊόντα", await site.GetAsync(Products));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Wrong_password_is_refused()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        using var response = await site.SignInAsync("wrong");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Refused, await BackofficeSite.ReadAsync(response));
        Assert.Equal(HttpStatusCode.Redirect, await site.StatusAsync(Products));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Five_wrong_passwords_lock_the_account()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        for (var i = 0; i < 5; i++) (await site.SignInAsync("wrong")).Dispose();

        using var response = await site.SignInAsync(BackofficeSite.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Refused, await BackofficeSite.ReadAsync(response));
    }

    [Theory, Trait("Category", "Docker")]
    [InlineData("https://example.com", "/backoffice")]
    [InlineData("//example.com", "/backoffice")]
    [InlineData("/backoffice/products?x=1", "/backoffice/products?x=1")]
    public async Task Sign_in_never_leaves_the_site(string returnUrl, string expected)
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        using var response = await site.SignInAsync(BackofficeSite.Password, "?returnUrl=" + Uri.EscapeDataString(returnUrl));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location!.OriginalString);
    }

    // Browsers send the sign-in cookie only to "/backoffice" in small letters.
    [Theory, Trait("Category", "Docker")]
    [InlineData("/Backoffice", "/backoffice")]
    [InlineData("/BACKOFFICE/products?category=1", "/backoffice/products?category=1")]
    public async Task Capital_letters_lead_to_the_real_address(string typed, string expected)
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        using var response = await site.Client.GetAsync(typed, Cancel);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location!.OriginalString);
    }

    [Theory, Trait("Category", "Docker")]
    [InlineData(null, true)]
    [InlineData("localhost", false)]
    public async Task Missing_allowed_hosts_is_reported(string? allowedHosts, bool reported)
    {
        await using var site = await BackofficeSite.StartAsync(fixture, allowedHosts: allowedHosts);

        Assert.Equal(HttpStatusCode.OK, await site.StatusAsync("/"));

        Assert.Equal(reported, site.Logs.Text.Contains("Error: AllowedHosts"));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Sign_out_ends_the_session()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();

        using var response = await site.PostFromAsync(Products, "/backoffice/logout");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, await site.StatusAsync(Products));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Backoffice_has_no_english_address()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        Assert.Equal(HttpStatusCode.OK, await site.StatusAsync("/backoffice/login"));
        Assert.Equal(HttpStatusCode.NotFound, await site.StatusAsync("/en/backoffice/login"));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Changed_password_survives_a_restart()
    {
        const string changed = "Changed-Passw0rd!";
        await using var site = await BackofficeSite.StartAsync(fixture);
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = await users.FindByEmailAsync(BackofficeSite.Email);
            Assert.True((await users.ChangePasswordAsync(user!, BackofficeSite.Password, changed)).Succeeded);
        }

        await using var again = site.StartAgain();
        using var original = await again.SignInAsync(BackofficeSite.Password);
        using var current = await again.SignInAsync(changed);

        Assert.Equal(HttpStatusCode.OK, original.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, current.StatusCode);
        await using var db = site.CreateContext();
        Assert.Equal(1, await db.Users.CountAsync(Cancel));
    }

    [Fact, Trait("Category", "Docker")]
    public async Task Weak_password_leaves_the_site_running()
    {
        await using var site = await BackofficeSite.StartAsync(fixture, password: "qwzx");

        Assert.Equal(HttpStatusCode.OK, await site.StatusAsync("/"));

        await using var db = site.CreateContext();
        Assert.Equal(0, await db.Users.CountAsync(Cancel));
        Assert.Contains("Backoffice__Password", site.Logs.Text);
        Assert.DoesNotContain("qwzx", site.Logs.Text);
    }

    [Fact]
    public async Task Backoffice_without_a_database_says_so()
    {
        await using var site = new WebApplicationFactory<SharedResource>();
        using var client = site.CreateClient();

        using var response = await client.GetAsync("/backoffice/login", Cancel);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Η βάση δεδομένων δεν είναι διαθέσιμη", await response.Content.ReadAsStringAsync(Cancel));
    }

    [Fact]
    public async Task Lost_database_gives_the_same_page()
    {
        var context = await Run("/backoffice/products", new NpgsqlException("Lost", new TimeoutException()));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
    }

    [Fact]
    public async Task Other_errors_are_not_hidden() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Run("/backoffice/products", new InvalidOperationException()));

    private static async Task<HttpContext> Run(string path, Exception error)
    {
        var context = new DefaultHttpContext { Request = { Path = path } };
        var middleware = new BackofficeAvailability(_ => throw error, new DatabaseState { IsReady = true }, NullLogger<BackofficeAvailability>.Instance);
        await middleware.InvokeAsync(context);
        return context;
    }
}
