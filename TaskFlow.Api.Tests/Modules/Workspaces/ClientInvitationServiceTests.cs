using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TaskFlow.Api.Common.Email;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using TaskFlow.Api.Tests.Modules.Clients;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ClientInvitationServiceTests
{
    private sealed class RecordingEmailService : IEmailService
    {
        public string? InvitationUrl { get; private set; }
        public bool Fail { get; set; }
        public Task SendClientInvitationAsync(string recipientEmail, string clientName, string invitationUrl,
            DateTime expiresAtUtc, CancellationToken cancellationToken)
        {
            if (Fail) throw new InvalidOperationException("SMTP unavailable");
            InvitationUrl = invitationUrl;
            return Task.CompletedTask;
        }
    }

    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static IConfiguration Configuration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:ClientInvitationBaseUrl"] = "https://taskflow.example/accept-client-invitation"
        }).Build();

    private static async Task<(TaskFlowDbContext Db, Guid WorkspaceId, Guid OwnerId, Guid ClientId)> SeedAsync()
    {
        var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = Guid.NewGuid().ToString("N"), OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = new Client
        {
            WorkspaceId = workspace.Id, CreatedByUserId = ownerId, Name = "Acme", Company = "Acme Co",
            Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            Relationship = "corporate", Status = "active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        return (db, workspace.Id, ownerId, client.Id);
    }

    [Fact]
    public async Task Invite_StoresOnlyTokenHash_AndVerifiedMatchingUserCanAcceptOnce()
    {
        var (db, workspaceId, ownerId, clientId) = await SeedAsync();
        try
        {
            var email = new RecordingEmailService();
            var service = new ClientInvitationService(db, new TestCurrentUser(ownerId, workspaceId), email, Configuration());
            var created = await service.CreateAsync(workspaceId, clientId, "client@example.com", CancellationToken.None);
            Assert.NotNull(created);
            Assert.NotNull(email.InvitationUrl);
            var token = Uri.UnescapeDataString(email.InvitationUrl!.Split("token=")[1]);
            var invitation = await db.ClientInvitations.SingleAsync();
            Assert.NotEqual(token, invitation.TokenHash);
            Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(token))), invitation.TokenHash);

            var userId = Guid.NewGuid();
            db.Users.Add(new ApplicationUser
            {
                Id = userId, UserName = "client@example.com", NormalizedUserName = "CLIENT@EXAMPLE.COM",
                Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM", EmailConfirmed = true
            });
            await db.SaveChangesAsync();

            var acceptance = new ClientInvitationService(db, new TestCurrentUser(userId, null), email, Configuration());
            Assert.True(await acceptance.AcceptAsync(token, CancellationToken.None));
            Assert.False(await acceptance.AcceptAsync(token, CancellationToken.None));
            Assert.Single(await db.ClientUsers.Where(x => x.ClientId == clientId && x.UserId == userId && x.IsActive).ToListAsync());
            Assert.NotNull((await db.ClientInvitations.SingleAsync()).AcceptedAtUtc);
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task Invite_RevokesPendingInvitationWhenEmailDeliveryFails()
    {
        var (db, workspaceId, ownerId, clientId) = await SeedAsync();
        try
        {
            var email = new RecordingEmailService { Fail = true };
            var service = new ClientInvitationService(db, new TestCurrentUser(ownerId, workspaceId), email, Configuration());
            await Assert.ThrowsAsync<EmailDeliveryException>(() =>
                service.CreateAsync(workspaceId, clientId, "client@example.com", CancellationToken.None));
            var invitation = await db.ClientInvitations.SingleAsync();
            Assert.NotNull(invitation.RevokedAtUtc);
            Assert.Null(invitation.AcceptedAtUtc);
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task InvitationDetailsArePublicButDeclineRequiresMatchingVerifiedIdentity()
    {
        var (db, workspaceId, ownerId, clientId) = await SeedAsync();
        try
        {
            var email = new RecordingEmailService();
            var ownerService = new ClientInvitationService(db, new TestCurrentUser(ownerId, workspaceId), email, Configuration());
            await ownerService.CreateAsync(workspaceId, clientId, "client@example.com", CancellationToken.None);
            var token = Uri.UnescapeDataString(email.InvitationUrl!.Split("token=")[1]);

            var details = await ownerService.GetPendingAsync(token, CancellationToken.None);
            Assert.NotNull(details);
            Assert.Equal("Acme", details!.ClientName);
            Assert.Equal("client@example.com", details.Email);

            var userId = Guid.NewGuid();
            db.Users.Add(new ApplicationUser
            {
                Id = userId, UserName = "client@example.com", NormalizedUserName = "CLIENT@EXAMPLE.COM",
                Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM", EmailConfirmed = true
            });
            await db.SaveChangesAsync();
            var recipientService = new ClientInvitationService(db, new TestCurrentUser(userId, null), email, Configuration());
            Assert.True(await recipientService.DeclineAsync(token, CancellationToken.None));
            Assert.Null(await recipientService.GetPendingAsync(token, CancellationToken.None));
            Assert.Empty(await db.ClientUsers.ToListAsync());
        }
        finally { await db.DisposeAsync(); }
    }


    [Fact]
    public async Task ArchivedClient_InvalidatesPendingInvitationForDetailsAcceptAndDecline()
    {
        var (db, workspaceId, ownerId, clientId) = await SeedAsync();
        try
        {
            var email = new RecordingEmailService();
            var ownerService = new ClientInvitationService(db, new TestCurrentUser(ownerId, workspaceId), email, Configuration());
            await ownerService.CreateAsync(workspaceId, clientId, "client@example.com", CancellationToken.None);
            var token = Uri.UnescapeDataString(email.InvitationUrl!.Split("token=")[1]);

            var client = await db.Clients.SingleAsync(x => x.Id == clientId);
            client.Status = "archived";
            await db.SaveChangesAsync();

            var userId = Guid.NewGuid();
            db.Users.Add(new ApplicationUser
            {
                Id = userId, UserName = "client@example.com", NormalizedUserName = "CLIENT@EXAMPLE.COM",
                Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM", EmailConfirmed = true
            });
            await db.SaveChangesAsync();

            var recipientService = new ClientInvitationService(db, new TestCurrentUser(userId, null), email, Configuration());
            Assert.Null(await recipientService.GetPendingAsync(token, CancellationToken.None));
            Assert.False(await recipientService.AcceptAsync(token, CancellationToken.None));
            Assert.False(await recipientService.DeclineAsync(token, CancellationToken.None));
            Assert.Empty(await db.ClientUsers.ToListAsync());
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task Accept_RejectsUserWithDifferentOrUnverifiedEmail()
    {
        var (db, workspaceId, ownerId, clientId) = await SeedAsync();
        try
        {
            var email = new RecordingEmailService();
            var service = new ClientInvitationService(db, new TestCurrentUser(ownerId, workspaceId), email, Configuration());
            await service.CreateAsync(workspaceId, clientId, "client@example.com", CancellationToken.None);
            var token = Uri.UnescapeDataString(email.InvitationUrl!.Split("token=")[1]);
            var userId = Guid.NewGuid();
            db.Users.Add(new ApplicationUser
            {
                Id = userId, UserName = "other@example.com", NormalizedUserName = "OTHER@EXAMPLE.COM",
                Email = "other@example.com", NormalizedEmail = "OTHER@EXAMPLE.COM", EmailConfirmed = true
            });
            await db.SaveChangesAsync();

            var acceptance = new ClientInvitationService(db, new TestCurrentUser(userId, null), email, Configuration());
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                acceptance.AcceptAsync(token, CancellationToken.None));
            Assert.Empty(await db.ClientUsers.ToListAsync());
        }
        finally { await db.DisposeAsync(); }
    }
}
