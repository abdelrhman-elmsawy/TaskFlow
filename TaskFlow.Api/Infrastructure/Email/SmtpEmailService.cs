using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using TaskFlow.Api.Common.Email;

namespace TaskFlow.Api.Infrastructure.Email;

public sealed class SmtpEmailService(IConfiguration configuration) : IEmailService
{
    public async Task SendClientInvitationAsync(
        string recipientEmail, string clientName, string invitationUrl,
        DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var host = configuration["Email:Smtp:Host"];
        var fromAddress = configuration["Email:Smtp:FromAddress"];
        var fromName = configuration["Email:Smtp:FromName"] ?? "TaskFlow";
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromAddress))
            throw new InvalidOperationException("SMTP host and sender address must be configured.");

        var port = int.TryParse(configuration["Email:Smtp:Port"], out var configuredPort) ? configuredPort : 587;
        var enableSsl = !bool.TryParse(configuration["Email:Smtp:EnableSsl"], out var ssl) || ssl;
        using var message = new MailMessage
        {
            From = new MailAddress(fromAddress, fromName),
            Subject = $"Invitation to collaborate with {clientName}",
            IsBodyHtml = true,
            Body = $"""
                <p>You have been invited to the TaskFlow client portal for <strong>{HtmlEncoder.Default.Encode(clientName)}</strong>.</p>
                <p><a href="{HtmlEncoder.Default.Encode(invitationUrl)}">Accept invitation</a></p>
                <p>This invitation expires at {expiresAtUtc:yyyy-MM-dd HH:mm} UTC and can only be used once.</p>
                """
        };
        message.To.Add(new MailAddress(recipientEmail));
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password ?? string.Empty);
        await client.SendMailAsync(message, cancellationToken);
    }
}
