using System.Net.Http.Json;
using System.Text.Json;
using Aspire.Hosting.Testing;
using FerroDesign.Web.Email;
using Microsoft.Extensions.Options;
using MimeKit;

namespace FerroDesign.Tests;

public class EmailTests(AppHostFixture fixture)
{
    [Fact]
    public void Line_break_in_subject_adds_no_header()
    {
        using var message = SmtpEmailSender.BuildMessage("site@ferrodesign.test", "shop@ferrodesign.test",
            "Hello\r\nBcc: other@example.com", "Body", replyTo: null);
        using var stream = new MemoryStream();
        message.WriteTo(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;

        using var reloaded = MimeMessage.Load(stream, TestContext.Current.CancellationToken);

        Assert.Empty(reloaded.Bcc);
        Assert.DoesNotContain(reloaded.Headers, header => header.Id == HeaderId.Bcc);
        Assert.Equal("Hello  Bcc: other@example.com", reloaded.Subject);
    }

    [Theory]
    [InlineData("", "site@ferrodesign.test", "Email:Host")]
    [InlineData("localhost", "", "Email:From")]
    public async Task Missing_settings_give_a_clear_error(string host, string from, string setting)
    {
        var sender = new SmtpEmailSender(Options.Create(new EmailOptions { Host = host, From = from }));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(
            "shop@ferrodesign.test", "Subject", "Body", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Contains(setting, error.Message);
    }

    [Fact]
    public async Task Missing_password_gives_a_clear_error()
    {
        var error = await SendWithLogin(password: null, useStartTls: true);

        Assert.Contains("Email:Password", error.Message);
    }

    [Fact]
    public async Task Login_is_never_sent_unencrypted()
    {
        var error = await SendWithLogin(password: "secret", useStartTls: false);

        Assert.Contains("Email:UseStartTls", error.Message);
    }

    // Port 1 has no server, so a sender that tries to connect fails with a different error.
    private static Task<InvalidOperationException> SendWithLogin(string? password, bool useStartTls)
    {
        var sender = new SmtpEmailSender(Options.Create(new EmailOptions
        {
            Host = "127.0.0.1",
            Port = 1,
            UseStartTls = useStartTls,
            UserName = "site@ferrodesign.test",
            Password = password,
            From = "site@ferrodesign.test",
        }));
        return Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(
            "shop@ferrodesign.test", "Subject", "Body", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Category", "Docker")]
    public async Task Email_reaches_mailpit()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var app = await fixture.App;
        var smtp = app.GetEndpoint("mailpit", "smtp");
        var sender = new SmtpEmailSender(Options.Create(new EmailOptions
        {
            Host = smtp.Host,
            Port = smtp.Port,
            UseStartTls = false,
            From = "site@ferrodesign.test",
        }));

        await sender.SendAsync("shop@ferrodesign.test", "Νέο μήνυμα", "Γεια σας", "visitor@example.com", cancellationToken);

        using var inbox = app.CreateHttpClient("mailpit", "http");
        var result = await inbox.GetFromJsonAsync<JsonElement>("/api/v1/messages", cancellationToken);
        var message = Assert.Single(result.GetProperty("messages").EnumerateArray());
        Assert.Equal("Νέο μήνυμα", message.GetProperty("Subject").GetString());
        Assert.Equal("visitor@example.com", message.GetProperty("ReplyTo")[0].GetProperty("Address").GetString());
    }
}
