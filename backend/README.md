# Nahda Backend

This folder contains the ASP.NET Core solution. The current implementation is **Phase 1 scaffolding in progress**, not a deployable application yet.

## Projects

- `Nahda.Api` — HTTP composition root, middleware, authentication configuration, Swagger and health endpoint.
- `Nahda.Application` — application use cases (to be filled in subsequent phases).
- `Nahda.Domain` — domain entities and enums.
- `Nahda.Infrastructure` — ASP.NET Identity, EF Core SQL Server model.
- `Nahda.Tests` — persistence-model smoke tests and later business/security tests.

## Prerequisites

- .NET 10 SDK (the repository environment did not have `dotnet` during initial setup).
- SQL Server 2022+ or a compatible SQL Server instance.
- EF Core CLI matching EF Core 10 for creating/applying migrations.

## Local configuration

The checked-in `appsettings.json` contains only a local connection-string example and non-secret JWT issuer/audience values. **Do not put signing keys, passwords, or real bank details in source control.** Set a private secret, for example:

```bash
export Authentication__Jwt__SigningKey='use-a-random-secret-at-least-32-bytes-long'
export ConnectionStrings__Nahda='Server=localhost;Database=Nahda;...'
```

Set `ForwardedHeaders__KnownProxies__0` only to the actual trusted reverse-proxy IPs. Never trust arbitrary client-supplied forwarded headers.

## Current limitations

- No EF migration has been generated or applied.
- No registration/login/token issuance endpoints exist yet; the current API config only validates bearer JWTs.
- No admin bootstrap, file storage, feature use cases, or frontend exists yet.
- Do not deploy this scaffold. Run restore/build/tests and complete the remaining phases first.
