using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Api.Data;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Common.Email;
using TaskFlow.Api.Infrastructure.Files;
using TaskFlow.Api.Infrastructure.Email;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Services;
using TaskFlow.Api.Modules.ClientPortal.Services;
using TaskFlow.Api.Modules.Deliverables.Services;
using TaskFlow.Api.Modules.Projects.Services;
using TaskFlow.Api.Modules.Workspaces.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration["TASKFLOW_SQLSERVER"]
    ?? "Server=(localdb)\\mssqllocaldb;Database=TaskFlow;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<TaskFlowDbContext>(options => options.UseSqlServer(connectionString));
var configuredPrivateStorageRoot = builder.Configuration["FileStorage:RootPath"];
var privateStorageRoot = string.IsNullOrWhiteSpace(configuredPrivateStorageRoot)
    ? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "private-files")
    : Path.IsPathRooted(configuredPrivateStorageRoot)
        ? configuredPrivateStorageRoot
        : Path.Combine(builder.Environment.ContentRootPath, configuredPrivateStorageRoot);
builder.Services.AddSingleton<IPrivateFileStorage>(_ =>
    new LocalPrivateFileStorage(privateStorageRoot, builder.Environment.WebRootPath));
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IClientContactService, ClientContactService>();
builder.Services.AddScoped<IClientActivityService, ClientActivityService>();
builder.Services.AddScoped<IClientProjectAccessService, ClientProjectAccessService>();
builder.Services.AddScoped<IClientInvitationService, ClientInvitationService>();
builder.Services.AddScoped<IClientUserService, ClientUserService>();
builder.Services.AddScoped<IClientPortalService, ClientPortalService>();
builder.Services.AddScoped<IClientReviewService, ClientReviewService>();
builder.Services.AddTransient<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IDeliverableService, DeliverableService>();
builder.Services.AddScoped<IChangeRequestService, ChangeRequestService>();
builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IWorkspaceMemberService, WorkspaceMemberService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IProjectMemberService, ProjectMemberService>();

var jwt = builder.Configuration.GetSection("Authentication:Jwt");
var signingKey = jwt["SigningKey"];
var issuer = jwt["Issuer"];
var audience = jwt["Audience"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException("Configure Authentication:Jwt:SigningKey with at least 32 UTF-8 bytes.");
if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
    throw new InvalidOperationException("Configure Authentication:Jwt:Issuer and Authentication:Jwt:Audience.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
