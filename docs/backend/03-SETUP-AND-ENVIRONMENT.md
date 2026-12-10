# 03 — Local Setup, Configuration & Migrations

## Requirements
Windows + Visual Studio with .NET 10 support, .NET 10 SDK, SQL Server LocalDB or SQL Server Express, EF Core CLI/Package Manager Console; Git. Match Microsoft.EntityFrameworkCore.* versions to the 10.x major of the target framework.

## Existing project location (from archive)
`TaskFlow/backend/TaskFlow/TaskFlow.Api/` (`TaskFlow.Api.csproj`, `Program.cs`, `Data/TaskFlowDbContext.cs`). Solution file lives in the backend solution folder. Use real paths on each team member's machine.

## Configuration
- `ConnectionStrings:DefaultConnection`: local only, e.g. `Server=(localdb)\MSSQLLocalDB;Database=TaskFlowDb;Trusted_Connection=True;TrustServerCertificate=True;`.
- `ASPNETCORE_ENVIRONMENT=Development` for local testing only.
- SMTP sender settings, external storage keys and authentication secrets in User Secrets or environment; never commit passwords/tokens.
- Configure allowed CORS origins precisely if frontend is served from another origin; do not allow credentials with wildcard origins.

## EF Core workflows (Visual Studio Package Manager Console)
```powershell
# Default project: TaskFlow.Api; Startup project: TaskFlow.Api
Add-Migration InitialIdentitySchema -OutputDir Data/Migrations
Update-Database
Get-Migration
```

When baseline migration exists, do NOT recreate it. New domain entities need later named migrations, e.g. `AddWorkspaceAndProjects`. Review generated migration before `Update-Database`. Commit migration plus snapshot as a unit. Coordinate concurrent migrations on one branch or rebase/recreate after merges.

## Health checks
- `dotnet restore`, `dotnet build` and `dotnet test` must pass; don't assume they pass from an earlier zip.
- Use a development-only DB connectivity check (or ASP.NET Core Health Checks) instead of publishing unauthenticated diagnostics to production.
- Confirm identity tables after initial migration (`AspNetUsers`, etc.) and then each module table after its migration.

## Build/publish
```powershell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
dotnet publish TaskFlow.Api/TaskFlow.Api.csproj -c Release -o publish
```

**Note:** The scaffold contains empty C# files, which is permitted, but their presence is not feature completion. Server and email/file integrations must be separately configured.
