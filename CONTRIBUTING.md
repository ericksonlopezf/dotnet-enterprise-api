# Contributing to `dotnet-enterprise-api`

Thank you for your interest in contributing! This document provides guidelines for contributing to `EricksonLopez.EnterpriseApi`.

## Prerequisites

- **[.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)**: `10.0.100` pinned in `global.json` (`rollForward: latestFeature`, `allowPrerelease: false`).
- **PowerShell (`pwsh` / Windows PowerShell 5.1)**: Required to run `./scripts/verify-compliance.ps1`.
- **Docker Desktop / Docker Engine** *(optional)*: Required only when running `tests/EnterpriseApi.Tests.Integration` (`Testcontainers.PostgreSql`) or building `src/EnterpriseApi.Api/Dockerfile`.

## Getting Started

1. **Fork** the repository on GitHub (`ericksonlopezf/dotnet-enterprise-api`).
2. **Clone** your fork locally.
3. Create a **feature branch** from `main`: `git checkout -b feature/your-feature main` (note: `.github/workflows/ci.yml` also runs on `develop`).
4. Make your changes inside the appropriate architectural layer.
5. **Run build, compliance, tests, and showcase** locally before committing.
6. **Commit** using [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`).
7. **Push** to your fork and open a **Pull Request** targeting `main`.

## Development Setup & Verification Commands

```powershell
# Restore and build with strict warnings-as-errors
dotnet restore EnterpriseApi.slnx
dotnet build EnterpriseApi.slnx --no-restore --configuration Release -warnaserror

# Verify .editorconfig formatting
dotnet format EnterpriseApi.slnx --verify-no-changes --no-restore

# Run architecture & documentation compliance script
./scripts/verify-compliance.ps1

# Run unit and Aspire service-defaults tests
dotnet test tests/EnterpriseApi.Tests.Unit/EnterpriseApi.Tests.Unit.csproj --no-build --configuration Release
dotnet test tests/EricksonLopez.Hosting.Aspire.Tests/EricksonLopez.Hosting.Aspire.Tests.csproj --no-build --configuration Release

# Run executable showcase verification (no PostgreSQL required)
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase/EricksonLopez.EnterpriseApi.Showcase.csproj --no-build --configuration Release -- --all

# Run PostgreSQL integration tests (requires Docker)
dotnet test tests/EnterpriseApi.Tests.Integration/EnterpriseApi.Tests.Integration.csproj --no-build --configuration Release
```

## Code & Documentation Standards

Every Pull Request must satisfy all ecosystem invariants enforced by `Directory.Build.props` and `scripts/verify-compliance.ps1`:

- **Clean Architecture Dependency Rule**: Respect `EnterpriseApi.Domain` ← `EnterpriseApi.Application` ← `EnterpriseApi.Infrastructure` ← `EnterpriseApi.Api` (plus standalone `EricksonLopez.Hosting.Aspire`).
- **Explicit Imports (`<ImplicitUsings>disable</ImplicitUsings>`)**: Declare all `using` directives explicitly; `GlobalUsings.cs` is prohibited.
- **Single Top-Level Type Per File (`Count == 1`)**: Every `.cs` file in `src/` must declare strictly one top-level type whose name matches the filename.
- **Strict Compiler & XML Docs**: `LangVersion 14.0`, `Nullable=enable`, `WarningLevel 5`, `AnalysisLevel=10.0-recommended`, `TreatWarningsAsErrors=true`, `EnforceCodeStyleInBuild=true`, and complete XML `///` documentation (`CS1591 = 0`).
- **Test Naming Convention**: Follow Roy Osherove naming (`Method_Scenario_Result`).
- **Language & Identity**: 100% English prose and code comments, clean UTF-8 without mojibake, and ASCII author/copyright identity (`Erickson Lopez`).

## Pull Request Guidelines

- **One concern per PR** — keep changes focused and aligned with `.github/PULL_REQUEST_TEMPLATE.md`.
- **Include tests** — unit tests in `EnterpriseApi.Tests.Unit`, Aspire tests in `EricksonLopez.Hosting.Aspire.Tests`, and PostgreSQL integration tests in `EnterpriseApi.Tests.Integration` when persistence or endpoints change.
- **Update `CHANGELOG.md`** — document user-visible or breaking changes under `## [Unreleased]` following [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/).
- **Review CI/CD Gates** — see [docs/cicd.md](docs/cicd.md) for full workflow details.

## Community & Support

- Participation is governed by our [Code of Conduct](CODE_OF_CONDUCT.md).
- Report security issues privately per [SECURITY.md](SECURITY.md).
- For questions and support channels, see [SUPPORT.md](SUPPORT.md).

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).
