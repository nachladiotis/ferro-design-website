namespace FerroDesign.Web.Email;

public interface IEmailSender
{
    /// <param name="replyTo">Where replies go, e.g. the visitor who filled in the contact form.</param>
    Task SendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken cancellationToken = default);
}
