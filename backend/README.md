# Nahda Backend

This folder contains the ASP.NET Core solution. The current implementation is **Phase 1 scaffolding in progress**, not a deployable application yet.

## Projects

- `Nahda.Api` — HTTP composition root, middleware, authentication configuration, Swagger and health endpoint.
- `Nahda.Application` — application use cases (to be filled in subsequent phases).
- `Nahda.Domain` — domain entities and enums.
- `Nahda.Infrastructure` — ASP.NET Identity, EF Core SQL Server model.
- `Nahda.Tests` — persistence-model smoke tests and later business/security tests.

## Prerequisites

- .NET 8 SDK (latest available patch, 8.0.34 as of this repository update).
- Visual Studio 2022 17.10 or later with the **ASP.NET and web development** workload.
- SQL Server 2022+ or a compatible SQL Server instance. The checked-in development example uses the default local SQL Server instance (`Server=.`); replace it in User Secrets if your instance name differs.
- EF Core CLI 8.x when creating/applying migrations. Keep the EF CLI and EF Core packages on the same major version.

> **Support warning:** .NET 8 and EF Core 8 reached end of support on November 10, 2026. This target is retained because the development machine is restricted to .NET 8 / Visual Studio 2022. Do not use this configuration for a public production deployment; plan an upgrade to a currently supported .NET LTS release and keep the SDK/runtime updated.

## Run from Visual Studio

1. Open `Nahda.sln` in Visual Studio 2022 17.10 or later.
2. Set `Nahda.Api` as the Startup Project.
3. Select the `Nahda.Api` launch profile and press **F5**. The profile starts the API in `Development` and opens Swagger.
4. The API requires a JWT signing key. Store it in User Secrets (never in source control):

   ```powershell
   dotnet user-secrets set "Authentication:Jwt:SigningKey" "<a-random-secret-at-least-32-bytes>" --project .\Nahda.Api\Nahda.Api.csproj
   ```

   The API project has a stable `UserSecretsId`, so Visual Studio and `dotnet run` load the same secret store. Do not share the secret value.

The profile binds the API to HTTPS `https://localhost:7240` and HTTP `http://localhost:5240`. This is the local development web server address; the SQL Server connection is configured separately and is not `localhost`.

## Local configuration

The checked-in `appsettings.json` contains only a local connection-string example and non-secret JWT issuer/audience values. **Do not put signing keys, passwords, or real bank details in source control.** Override the database connection securely if needed:

```powershell
dotnet user-secrets set "ConnectionStrings:Nahda" "Server=.;Database=Nahda;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true" --project .\Nahda.Api\Nahda.Api.csproj
```

Set `ForwardedHeaders:KnownProxies:0` only to actual trusted reverse-proxy IPs. Never trust arbitrary client-supplied forwarded headers.

## Database migrations

The repository currently has no checked-in EF migration. A developer-created migration on another working copy is not available here; do not assume the local database has a portable schema. Once the model is ready, create and apply migrations with EF Core 8 tools, then check in the migration source files:

```powershell
dotnet tool update --global dotnet-ef --version 8.0.34
dotnet ef migrations add InitialCreate --project .\Nahda.Infrastructure\Nahda.Infrastructure.csproj --startup-project .\Nahda.Api\Nahda.Api.csproj --output-dir Persistence\Migrations
dotnet ef database update --project .\Nahda.Infrastructure\Nahda.Infrastructure.csproj --startup-project .\Nahda.Api\Nahda.Api.csproj
```

A .NET 10 / EF Core 10 migration should not be treated as a verified EF Core 8 migration. Review and test the regenerated migration against a clean development database before relying on it.

## Current limitations

- No EF migration is currently checked in or applied as part of this repository state.
- Phase 2 now includes registration, login, refresh-token rotation, logout, and `/auth/me`; profile/identity/covenant/subscription summaries are not yet wired into `/auth/me`.
- Password recovery/admin reset, change-password, admin bootstrap, file storage, remaining business use cases, and frontend are not implemented yet.
- Do not deploy this scaffold. Run restore/build/tests and complete the remaining phases first.
