# CI/CD, Quality Gates & Supply Chain — `dotnet-enterprise-api`

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **SDK Pin**: `.NET 10.0.100` (`global.json`, `rollForward: latestFeature`, `allowPrerelease: false`)  
> **Source of Truth**: Derived strictly from `.github/workflows/*.yml`, `.github/dependabot.yml`, `Directory.Build.props`, and `scripts/`.

---

## 1. Pipeline Architecture Overview

```mermaid
flowchart LR
    Commit["Commit / PR (main / develop)"] --> Compliance["Compliance Audit (verify-compliance.ps1)"]
    Compliance --> Build["Build Release (-warnaserror, LangVersion 14.0)"]
    Build --> Format["Format Check (dotnet format --verify-no-changes)"]
    Build --> Unit["Unit & Aspire Tests (Unit + Hosting.Aspire.Tests)"]
    Build --> Showcase["Showcase Gate (Showcase -- --all)"]
    Commit --> IntTests["Integration Tests (Testcontainers PostgreSQL)"]
    Tag["Git Tag (v*.*.*)"] --> PreDeployTest["Unit Test Gate"]
    PreDeployTest --> DockerBuild["Docker Build (src/EnterpriseApi.Api/Dockerfile)"]
    DockerBuild --> PushDO["DigitalOcean Registry & App Platform Deploy"]
    PushDO --> GHRelease["GitHub Release (softprops/action-gh-release)"]
```

---

## 2. GitHub Actions Workflows Inventory

All third-party and reusable GitHub Actions in `.github/workflows/` are pinned to full 40-character commit SHAs.

| Workflow File | Name | Triggers | Permissions | Jobs & Key Steps | Referenced Secrets |
|---|---|---|---|---|---|
| `.github/workflows/ci.yml` | `CI — Enterprise API` | `push` / `pull_request` on `[main, develop]` | `contents: read` | 1. `compliance-audit`: runs `./scripts/verify-compliance.ps1`.<br>2. `unit-tests` (needs `compliance-audit`): invokes `ericksonlopezf/dotnet-shared-kernel/.github/workflows/dotnet-build-test.yml@0fb94a6d99933657aa317884a5a2a798b1f83195` on `tests/EnterpriseApi.Tests.Unit/EnterpriseApi.Tests.Unit.csproj`.<br>3. `integration-tests`: `dotnet restore`, `dotnet build -c Release`, runs `tests/EnterpriseApi.Tests.Integration/EnterpriseApi.Tests.Integration.csproj` (Testcontainers PostgreSQL), uploads `integration-test-results`. | `SONAR_TOKEN` |
| `.github/workflows/repo-compliance.yml` | `Repository Compliance & Quality Gate` | `push` / `pull_request` on `[main]`, `workflow_dispatch` | `contents: read` | `compliance-audit`: runs `./scripts/verify-compliance.ps1`, `dotnet restore EnterpriseApi.slnx`, `dotnet build EnterpriseApi.slnx --no-restore --configuration Release -warnaserror`, `dotnet format EnterpriseApi.slnx --verify-no-changes --no-restore`, `EnterpriseApi.Tests.Unit`, `EricksonLopez.Hosting.Aspire.Tests`, and `samples/EricksonLopez.EnterpriseApi.Showcase -- --all`. | None |
| `.github/workflows/deploy.yml` | `Deploy — Digital Ocean` | `push` tags `v*.*.*` | Top-level `contents: read`; job `build-and-deploy` elevates to `contents: write` | Runs `EnterpriseApi.Tests.Unit`, logs into DigitalOcean Container Registry via `doctl`, builds `src/EnterpriseApi.Api/Dockerfile` (`VERSION=${GITHUB_REF_NAME#v}`), pushes `:VERSION` and `:latest`, triggers App Platform deployment, and publishes a GitHub Release (`prerelease` when tag contains `-`). | `DIGITALOCEAN_ACCESS_TOKEN`, `DIGITALOCEAN_REGISTRY`, `DIGITALOCEAN_APP_ID` |

---

## 3. Deterministic Build & Compiler Governance

Defined in `Directory.Build.props`, `Directory.Packages.props`, and `global.json`:

- **SDK & Language**: `.NET 10.0` (`net10.0`), SDK `10.0.100` (`global.json`), `<LangVersion>14.0</LangVersion>`, `<AnalysisLevel>10.0-recommended</AnalysisLevel>`, `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`.
- **Zero Warnings & Explicitness**: `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<WarningLevel>5</WarningLevel>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>disable</ImplicitUsings>`.
- **XML Documentation**: `<GenerateDocumentationFile>true</GenerateDocumentationFile>` on all `src/` projects (`CS1591 = 0`).
- **Central Package Management**: `Directory.Packages.props` enables `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>` and `<CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>`.
- **Deterministic Builds**: `<Deterministic>true</Deterministic>` and `<ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>`.
- **AOT & Trimming**: `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>` are enabled for `EnterpriseApi.Domain`, `EnterpriseApi.Application`, `EnterpriseApi.Infrastructure`, and `EricksonLopez.Hosting.Aspire`, while `EnterpriseApi.Api` sets both to `false` for ASP.NET Core / Serilog / Npgsql host integration.

---

## 4. Quality Gates & Scripts

1. **Compliance & Architecture Auditor (`scripts/verify-compliance.ps1`)**:
   - Enforces `kebab-case.md` naming under `docs/`, clean MIT headers and ASCII `Erickson Lopez`, `Count == 1` top-level type per file in `src/`, zero `[Obsolete]` attributes, `<ImplicitUsings>disable</ImplicitUsings>`, `<NoWarn>` governance, `ericksonlopezf@gmail.com` / `ericksonlopezf` identity, zero Spanish prose, case-sensitive relative Markdown links, and SHA-40 pinned workflow actions.
2. **Formatting Verification**:
   - `dotnet format EnterpriseApi.slnx --verify-no-changes --no-restore` against `.editorconfig` (enforced in `repo-compliance.yml`).
3. **Mutation Gate Script (`scripts/verify-mutation-gate.js`)**:
   - Present in `scripts/` with default thresholds `high: 100`, `low: 98`, `break: 95` (`MAX_REPORT_AGE_DAYS = 7`).
   - **Scope Boundary**: No `stryker-config.json` file or `mutation-testing.yml` workflow is currently configured in `dotnet-enterprise-api`.
4. **Dependency Updates (`.github/dependabot.yml`)**:
   - Weekly (Monday) automated update PRs for `nuget` (limit `10`, label `dependencies`) and `github-actions` (limit `5`, labels `dependencies`, `ci`).

---

## 5. Branch Strategy, Releases & Supply Chain Security

- **Active Branches**: `main` (primary compliance & release baseline) and `develop` (referenced in `ci.yml` triggers).
- **Tag-Driven Deployment**: Pushing a SemVer tag `v*.*.*` triggers `.github/workflows/deploy.yml`, which builds `src/EnterpriseApi.Api/Dockerfile` (multi-stage `sdk:10.0-alpine` → `aspnet:10.0-alpine`, non-root `appuser`, port `8080`, `HEALTHCHECK` on `/health`), pushes to DigitalOcean Container Registry, deploys to DigitalOcean App Platform, and creates a GitHub Release.
- **Assembly Strong-Name Signing (`PublicSign`)**: Because all five `src/` projects declare `<IsPackable>false</IsPackable>` (never published to NuGet.org), `Directory.Build.props` uses `<SignAssembly>true</SignAssembly>` and `<PublicSign>true</PublicSign>` with `EricksonLopez.snk` (no `SNK_KEY` secret is required or referenced in workflows).
- **NuGet Vulnerability Auditing**: `Directory.Build.props` enables `<NuGetAudit>true</NuGetAudit>`, `<NuGetAuditMode>all</NuGetAuditMode>`, and `<NuGetAuditLevel>low</NuGetAuditLevel>`.
