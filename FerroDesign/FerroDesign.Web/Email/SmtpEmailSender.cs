using System.Net;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace FerroDesign.Web.Email;

/// <summary>Sends plain-text email through the SMTP server in <see cref="EmailOptions"/>.</summary>
public sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var host = Required(settings.Host, nameof(EmailOptions.Host));
        var from = Required(settings.From, nameof(EmailOptions.From));
        var login = string.IsNullOrWhiteSpace(settings.UserName)
            ? null
            : new NetworkCredential(settings.UserName, Required(settings.Password, nameof(EmailOptions.Password)));
        if (login is not null && !settings.UseStartTls)
        {
            throw new InvalidOperationException("Email:UseStartTls must be true when Email:UserName is set, so the password is never sent unencrypted.");
        }

        using var message = BuildMessage(from, to, subject, body, replyTo);
        using var client = new SmtpClient();
        await client.ConnectAsync(host, settings.Port,
            settings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellationToken);
        if (login is not null)
        {
            await client.AuthenticateAsync(login, cancellationToken);
        }

        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }

    public static MimeMessage BuildMessage(string from, string to, string subject, string body, string? replyTo)
    {
        var message = new MimeMessage
        {
            // Visitors may type the subject, so a line break must not be able to start a new header.
            Subject = subject.Replace('\r', ' ').Replace('\n', ' '),
            Body = new TextPart("plain") { Text = body },
        };
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(to));
        if (!string.IsNullOrEmpty(replyTo))
        {
            message.ReplyTo.Add(MailboxAddress.Parse(replyTo));
        }

        return message;
    }

    private static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException($"Email:{name} is not configured.") : value;
}
