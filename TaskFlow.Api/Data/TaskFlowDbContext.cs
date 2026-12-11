using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Deliverables.Entities;
using TaskFlow.Api.Modules.Projects.Entities;
using TaskFlow.Api.Modules.Workspaces.Entities;

namespace TaskFlow.Api.Data;

public sealed class TaskFlowDbContext(DbContextOptions<TaskFlowDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ClientActivityEvent> ClientActivityEvents => Set<ClientActivityEvent>();
    public DbSet<ClientUser> ClientUsers => Set<ClientUser>();
    public DbSet<ClientInvitation> ClientInvitations => Set<ClientInvitation>();
    public DbSet<ClientProjectAccess> ClientProjectAccesses => Set<ClientProjectAccess>();
    public DbSet<Deliverable> Deliverables => Set<Deliverable>();
    public DbSet<DeliverableVersion> DeliverableVersions => Set<DeliverableVersion>();
    public DbSet<DeliverableReview> DeliverableReviews => Set<DeliverableReview>();
    public DbSet<ChangeRequest> ChangeRequests => Set<ChangeRequest>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(TaskFlowDbContext).Assembly);
    }
}
