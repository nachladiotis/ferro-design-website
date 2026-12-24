using System.Net;
using System.Text.RegularExpressions;

namespace FerroDesign.Tests;

[Trait("Category", "Docker")]
public partial class PasswordTests(AppHostFixture fixture)
{
    private const string NewPassword = "Another-Passw0rd!";
    private const string Change = "/backoffice/change-password";
    private const string Forgot = "/backoffice/forgot-password";
    private const string LinkSent = "Αν το email είναι σωστό, θα λάβετε έναν σύνδεσμο";
    private const string LinkExpired = "Ο σύνδεσμος δεν ισχύει πια";

    [Fact]
    public async Task Password_can_be_changed()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();

        using var response = await site.PostAsync(Change,
            ("CurrentPassword", BackofficeSite.Password), ("NewPassword", NewPassword), ("ConfirmPassword", NewPassword));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Ο κωδικός άλλαξε", await site.GetAsync("/backoffice/products"));
        Assert.False(await CanSignInAsync(site, BackofficeSite.Password));
        Assert.True(await CanSignInAsync(site, NewPassword));
    }

    [Fact]
    public async Task Changing_the_password_needs_the_current_one()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();

        using var response = await site.PostAsync(Change,
            ("CurrentPassword", "wrong"), ("NewPassword", NewPassword), ("ConfirmPassword", NewPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Ο τωρινός κωδικός δεν είναι σωστός", await BackofficeSite.ReadAsync(response));
        Assert.True(await CanSignInAsync(site, BackofficeSite.Password));
    }

    [Fact]
    public async Task Weak_new_password_is_refused_in_greek()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        await site.SignInAsync();

        using var response = await site.PostAsync(Change,
            ("CurrentPassword", BackofficeSite.Password), ("NewPassword", "Ab1!"), ("ConfirmPassword", "Ab1!"));

        Assert.Contains("τουλάχιστον 10 χαρακτήρες", await BackofficeSite.ReadAsync(response));
        Assert.True(await CanSignInAsync(site, BackofficeSite.Password));
    }

    [Fact]
    public async Task Reset_link_sets_a_new_password_and_unlocks_the_account()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        for (var i = 0; i < 5; i++) (await site.SignInAsync("wrong")).Dispose();
        var link = await RequestLinkAsync(site);

        using var response = await site.PostAsync(link, ("NewPassword", NewPassword), ("ConfirmPassword", NewPassword));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await CanSignInAsync(site, NewPassword));
    }

    [Fact]
    public async Task Reset_link_works_once()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        var link = await RequestLinkAsync(site);
        (await site.PostAsync(link, ("NewPassword", NewPassword), ("ConfirmPassword", NewPassword))).Dispose();

        using var second = await site.PostFromAsync(Forgot, link, ("NewPassword", "Third-Passw0rd!"), ("ConfirmPassword", "Third-Passw0rd!"));

        Assert.Contains(LinkExpired, await BackofficeSite.ReadAsync(second));
        Assert.Contains(LinkExpired, await site.GetAsync(link));
        Assert.True(await CanSignInAsync(site, NewPassword));
    }

    [Theory]
    [InlineData("/backoffice/reset-password")]
    [InlineData("/backoffice/reset-password?user=nobody&code=%25%25")]
    public async Task Broken_reset_link_is_explained(string link)
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        Assert.Contains(LinkExpired, await site.GetAsync(link));
    }

    [Fact]
    public async Task Forgotten_password_does_not_reveal_accounts()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);

        using var known = await site.PostAsync(Forgot, ("Email", BackofficeSite.Email));
        using var unknown = await site.PostAsync(Forgot, ("Email", "someone@example.com"));

        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
        Assert.Equal(await BackofficeSite.ReadAsync(known), await BackofficeSite.ReadAsync(unknown));
        Assert.Contains(LinkSent, await BackofficeSite.ReadAsync(known));
        Assert.Equal(BackofficeSite.Email, Assert.Single(site.Emails.Sent).To);
    }

    [Fact]
    public async Task Failed_email_does_not_break_the_page()
    {
        await using var site = await BackofficeSite.StartAsync(fixture);
        site.Emails.Fails = true;

        using var response = await site.PostAsync(Forgot, ("Email", BackofficeSite.Email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(LinkSent, await BackofficeSite.ReadAsync(response));
        Assert.Contains("Error: The password reset email could not be sent", site.Logs.Text);
    }

    private static async Task<string> RequestLinkAsync(BackofficeSite site)
    {
        (await site.PostAsync(Forgot, ("Email", BackofficeSite.Email))).Dispose();
        var link = Link().Match(Assert.Single(site.Emails.Sent).Body);
        Assert.True(link.Success, "The email has no link to this site.");
        return link.Groups[1].Value;
    }

    /// <summary>Tries the password in a separate browser.</summary>
    private static async Task<bool> CanSignInAsync(BackofficeSite site, string password)
    {
        using var client = site.NewClient();
        using var response = await site.SignInAsync(password, client: client);
        return response.StatusCode == HttpStatusCode.Redirect;
    }

    [GeneratedRegex(@"https://localhost(/backoffice/reset-password\?\S+)")]
    private static partial Regex Link();
}
