using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Email;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientInvitationService(
    TaskFlowDbContext db,
    ICurrentUserService currentUser,
    IEmailService email,
    IConfiguration configuration) : IClientInvitationService
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    public async Task<ClientInvitationDetailsResponse?> GetPendingAsync(
        string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var tokenHash = HashToken(token);
        var now = DateTime.UtcNow;
        return await (
            from invitation in db.ClientInvitations.AsNoTracking()
            join client in db.Clients.AsNoTracking() on invitation.ClientId equals client.Id
            where invitation.TokenHash == tokenHash && invitation.AcceptedAtUtc == null &&
                  invitation.RevokedAtUtc == null && invitation.ExpiresAtUtc > now && client.Status == "active"
            select new ClientInvitationDetailsResponse(client.Name, invitation.Email, invitation.ExpiresAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DeclineAsync(string token, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (string.IsNullOrWhiteSpace(token)) return false;
        var tokenHash = HashToken(token);
        var now = DateTime.UtcNow;
        var invitation = await (
            from item in db.ClientInvitations
            join client in db.Clients on item.ClientId equals client.Id
            where item.TokenHash == tokenHash && item.AcceptedAtUtc == null &&
                  item.RevokedAtUtc == null && item.ExpiresAtUtc > now && client.Status == "active"
            select item).SingleOrDefaultAsync(cancellationToken);
        if (invitation is null) return false;
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null || !user.EmailConfirmed ||
            !string.Equals(user.NormalizedEmail, invitation.NormalizedEmail, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Sign in with the verified email address that received this invitation.");
        invitation.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ClientInvitationResponse?> CreateAsync(
        Guid workspaceId, Guid clientId, string emailAddress, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        await EnsureWorkspaceAdminAsync(workspaceId, actorId, cancellationToken);
        var client = await db.Clients.SingleOrDefaultAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (client is null) return null;

        var normalizedEmail = NormalizeEmail(emailAddress);
        var existingUser = await db.Users.SingleOrDefaultAsync(
            x => x.NormalizedEmail == normalizedEmail, cancellationToken);
        var existingMapping = existingUser is null ? null : await db.ClientUsers.SingleOrDefaultAsync(
            x => x.ClientId == clientId && x.UserId == existingUser.Id, cancellationToken);
        if (existingMapping?.IsActive == true)
            throw new InvalidOperationException("This user already has active access to the client.");

        var invitation = await db.ClientInvitations.SingleOrDefaultAsync(
            x => x.ClientId == clientId && x.NormalizedEmail == normalizedEmail, cancellationToken);
        if (invitation?.AcceptedAtUtc is not null)
        {
            if (existingMapping is null || existingMapping.IsActive)
                throw new InvalidOperationException("This invitation has already been accepted.");
            invitation.AcceptedAtUtc = null;
        }

        var token = CreateToken();
        var now = DateTime.UtcNow;
        var expiresAt = now.Add(InvitationLifetime);
        if (invitation is null)
        {
            invitation = new ClientInvitation
            {
                ClientId = clientId, Email = emailAddress.Trim(), NormalizedEmail = normalizedEmail,
                TokenHash = HashToken(token), CreatedByUserId = actorId,
                CreatedAtUtc = now, ExpiresAtUtc = expiresAt
            };
            db.ClientInvitations.Add(invitation);
        }
        else
        {
            invitation.Email = emailAddress.Trim();
            invitation.TokenHash = HashToken(token);
            invitation.CreatedByUserId = actorId;
            invitation.CreatedAtUtc = now;
            invitation.ExpiresAtUtc = expiresAt;
            invitation.RevokedAtUtc = null;
        }
        await db.SaveChangesAsync(cancellationToken);

        var baseUrl = configuration["Email:ClientInvitationBaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            invitation.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            throw new EmailDeliveryException("Client invitation URL is not configured.");
        }

        var invitationUrl = $"{baseUrl.TrimEnd('/')}?token={Uri.EscapeDataString(token)}";
        try
        {
            await email.SendClientInvitationAsync(invitation.Email, client.Name, invitationUrl, expiresAt, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            invitation.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            invitation.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
            throw new EmailDeliveryException("Invitation email could not be delivered; the invitation was revoked.", ex);
        }
        return ToResponse(invitation);
    }

    public async Task<bool> RevokeAsync(
        Guid workspaceId, Guid clientId, Guid invitationId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        await EnsureWorkspaceAdminAsync(workspaceId, actorId, cancellationToken);
        var invitation = await (
            from invite in db.ClientInvitations
            join client in db.Clients on invite.ClientId equals client.Id
            where invite.Id == invitationId && invite.ClientId == clientId && client.WorkspaceId == workspaceId
            select invite).SingleOrDefaultAsync(cancellationToken);
        if (invitation is null) return false;
        if (invitation.AcceptedAtUtc is not null)
            throw new InvalidOperationException("An accepted invitation cannot be revoked; revoke the client user mapping instead.");
        if (invitation.RevokedAtUtc is null)
        {
            invitation.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        return true;
    }

    public async Task<bool> AcceptAsync(string token, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var normalizedToken = HashToken(token);
        var now = DateTime.UtcNow;
        var invitation = await (
            from item in db.ClientInvitations
            join client in db.Clients on item.ClientId equals client.Id
            where item.TokenHash == normalizedToken && item.AcceptedAtUtc == null &&
                  item.RevokedAtUtc == null && item.ExpiresAtUtc > now && client.Status == "active"
            select item).SingleOrDefaultAsync(cancellationToken);
        if (invitation is null) return false;

        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null || !user.EmailConfirmed ||
            !string.Equals(user.NormalizedEmail, invitation.NormalizedEmail, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Sign in with the verified email address that received this invitation.");

        var mapping = await db.ClientUsers.SingleOrDefaultAsync(
            x => x.ClientId == invitation.ClientId && x.UserId == userId, cancellationToken);
        if (mapping is null)
        {
            mapping = new ClientUser
            {
                ClientId = invitation.ClientId, UserId = userId, LinkedAtUtc = now, IsActive = true
            };
            db.ClientUsers.Add(mapping);
        }
        else if (!mapping.IsActive)
        {
            mapping.IsActive = true;
            mapping.RevokedAtUtc = null;
            mapping.LinkedAtUtc = now;
        }
        else
        {
            throw new InvalidOperationException("This user already has access to the client.");
        }

        invitation.AcceptedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureWorkspaceAdminAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Role).SingleOrDefaultAsync(cancellationToken);
        if (role is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Workspace owner or admin access is required.");
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }

    private static string NormalizeEmail(string emailAddress)
    {
        try { return new MailAddress(emailAddress.Trim()).Address.ToUpperInvariant(); }
        catch (FormatException) { throw new ArgumentException("A valid email address is required.", nameof(emailAddress)); }
    }

    private static string CreateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static ClientInvitationResponse ToResponse(ClientInvitation invitation) =>
        new(invitation.Id, invitation.ClientId, invitation.Email, invitation.CreatedAtUtc,
            invitation.ExpiresAtUtc, invitation.AcceptedAtUtc, invitation.RevokedAtUtc);
}
