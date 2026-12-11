namespace TaskFlow.Api.Common.Email;

public interface IEmailService
{
    Task SendClientInvitationAsync(string recipientEmail, string clientName, string invitationUrl,
        DateTime expiresAtUtc, CancellationToken cancellationToken);
}

public sealed class EmailDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
}
