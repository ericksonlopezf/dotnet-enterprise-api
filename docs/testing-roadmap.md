# Testing & Quality Gates — `dotnet-enterprise-api`

> **Category**: D — Enterprise Reference Consumer (`<IsPackable>false</IsPackable>`)  
> **Target Framework**: `.NET 10.0` (`net10.0`)  
> **Source of Truth**: Derived strictly from `tests/**/*.csproj`, `Directory.Packages.props`, `samples/`, `.github/workflows/*.yml`, and `scripts/`.

---

## 1. Test Suites & Executable Verification

| Project | Framework & Libraries (`Directory.Packages.props`) | Scope & Execution Requirement |
|---|---|---|
| `tests/EnterpriseApi.Tests.Unit` | `xunit`, `AwesomeAssertions`, `NSubstitute`, `coverlet.collector` | Unit tests for `EnterpriseApi.Domain` (`ProductTests`) and `EnterpriseApi.Application` (`ProductHandlerTests`, `ProductBatchTests`). Runs standalone without Docker. |
| `tests/EricksonLopez.Hosting.Aspire.Tests` | `xunit`, `AwesomeAssertions`, `coverlet.collector` | Unit tests for `EcosystemServiceDefaultsExtensions` (`AddEcosystemServiceDefaults`, `ConfigureOpenTelemetry`, `AddDefaultHealthChecks`, `MapDefaultEndpoints`). Runs standalone without Docker. |
| `tests/EnterpriseApi.Tests.Integration` | `xunit`, `AwesomeAssertions`, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql`, `Npgsql`, `EricksonLopez.Pagination.AspNetCore`, `EricksonLopez.Result`, `coverlet.collector` | End-to-end Minimal API + PostgreSQL integration tests (`PostgreSqlApiFixture`, `ProductEndpointsIntegrationTests`). Requires Docker Engine / Docker Desktop. |
| `samples/EricksonLopez.EnterpriseApi.Showcase` | In-memory ports (`InMemoryProductRepository`, `InMemoryTransactionManager`, `MockCurrentUser`) | 12-level executable showcase (`Levels 00–11`) verifying 100% public API AST coverage (`-- --all`) with zero database dependencies. |

---

## 2. Running Tests Locally

```powershell
# Build entire solution in Release mode with warnings-as-errors
dotnet build EnterpriseApi.slnx -c Release -warnaserror

# Unit & Aspire service-defaults tests (no Docker required)
dotnet test tests/EnterpriseApi.Tests.Unit/EnterpriseApi.Tests.Unit.csproj --no-build -c Release
dotnet test tests/EricksonLopez.Hosting.Aspire.Tests/EricksonLopez.Hosting.Aspire.Tests.csproj --no-build -c Release

# Full-stack PostgreSQL integration tests (requires Docker)
dotnet test tests/EnterpriseApi.Tests.Integration/EnterpriseApi.Tests.Integration.csproj --no-build -c Release

# Executable Showcase verification
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase/EricksonLopez.EnterpriseApi.Showcase.csproj --no-build -c Release -- --all

# Repository compliance audit
./scripts/verify-compliance.ps1
```

---

## 3. Test Naming & Build Invariants

- **Roy Osherove Convention (`ADR-038`)**: Test methods follow `Method_Scenario_Result` (`CA1707` and `IDE1006` are intentionally suppressed in test projects via `Directory.Build.props`).
- **Compiler Rigor**: All `src/` projects enforce `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<ImplicitUsings>disable</ImplicitUsings>`, `<Nullable>enable</Nullable>`, and `CS1591 = 0`.
- **Coverage Collector**: `coverlet.collector` (`10.0.1`) is referenced in all three test projects for XPlat coverage collection.

---

## 4. Mutation Gate Script & Scope Boundaries

- **`scripts/verify-mutation-gate.js`**: Provides a CI release gate helper (`loadThresholds`, `evaluateScore`, `verifyMutationGate`) with default thresholds `high: 100`, `low: 98`, `break: 95` (`MAX_REPORT_AGE_DAYS = 7`) when no `stryker-config.json` file is present.
- **Scope Boundary**: No `stryker-config.json` file or `mutation-testing.yml` GitHub Actions workflow is currently configured in `dotnet-enterprise-api`; CI gates run `verify-compliance.ps1`, `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, `EnterpriseApi.Tests.Unit`, `EricksonLopez.Hosting.Aspire.Tests`, `EnterpriseApi.Tests.Integration`, and `EricksonLopez.EnterpriseApi.Showcase -- --all` (see [CI/CD & Quality Gates](cicd.md)).
