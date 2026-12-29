# Security Policy

## Supported Versions

| Version | Status | Notes |
|---|---|---|
| `2.0.0` (current `main`) | ✅ Supported | `.NET 10.0` (`net10.0`), `EricksonLopez.Mediator` `3.0.0`, `Result` `4.0.0`, `SharedKernel` `5.0.0`, `Pagination` `3.0.0`, `Transaction` `3.0.0` |
| `1.0.0` (`2026-07-16` tag) | ⚠️ Legacy Baseline | Superseded by `2.0.0` (`BC-001`–`BC-005` in [CHANGELOG.md](CHANGELOG.md)) |

## Reporting a Vulnerability

If you discover a security vulnerability, **please do not open a public issue.**

Instead, email **[ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com)** with:

1. **Description** of the vulnerability
2. **Steps to reproduce** (or a proof-of-concept)
3. **Impact assessment** — what an attacker could achieve
4. **Suggested fix** (optional)

### What to Expect

- **Acknowledgement** within 48 hours
- **Resolution target** within 14 days for critical issues
- Credit in the release notes (unless you prefer to remain anonymous)

## Supply Chain Security

- **Strong-Name Signing (`PublicSign`)**: All assemblies in `src/` are strong-name signed via `<SignAssembly>true</SignAssembly>` and `<PublicSign>true</PublicSign>` using `EricksonLopez.snk` in `Directory.Build.props`. Because all projects declare `<IsPackable>false</IsPackable>`, no NuGet packages are published from this repository.
- **Dependency Vulnerability Auditing**: `Directory.Build.props` enforces `<NuGetAudit>true</NuGetAudit>`, `<NuGetAuditMode>all</NuGetAuditMode>`, and `<NuGetAuditLevel>low</NuGetAuditLevel>` under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- **Pinned GitHub Actions**: All workflow actions in `.github/workflows/*.yml` (`ci.yml`, `repo-compliance.yml`, `deploy.yml`) are pinned to 40-character commit SHAs, and `.github/dependabot.yml` checks `nuget` and `github-actions` weekly.
- **Hardened Container Runtime**: `src/EnterpriseApi.Api/Dockerfile` uses multi-stage Alpine images (`sdk:10.0-alpine` → `aspnet:10.0-alpine`) and drops privileges to non-root `appuser`.

## Security Boundaries & Known Risks

- **JWT Signing Keys & Validation**: `JwtTokenService` throws `ArgumentException` if `Jwt:SecretKey` is null or empty, and `ServiceCollectionExtensions.AddAuth` enforces `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, and `ClockSkew = TimeSpan.Zero`. The placeholder `Jwt:SecretKey` in `src/EnterpriseApi.Api/appsettings.json` is for local development only and **must** be replaced via environment variables (`Jwt__SecretKey`) or a secret manager before deployment.
- **Parameterized Persistence**: `ProductRepository` uses Dapper `CommandDefinition` with explicit `@` parameters (no string concatenation of user inputs).
- **CORS Reference Default**: `src/EnterpriseApi.Api/Program.cs` currently configures `policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()` for local reference testing; restrict CORS to explicit trusted origins in production deployments.
- **Exception Masking**: `app.UseExceptionHandler()` and `app.UseStatusCodePages()` prevent unhandled exceptions from exposing internal stack traces over HTTP.

For vulnerabilities in upstream `EricksonLopez.*` libraries, please report to the corresponding repository (`dotnet-result`, `dotnet-shared-kernel`, `dotnet-mediator`, `dotnet-pagination`, `dotnet-transaction`, `dotnet-events`, `dotnet-sql-builder`).
