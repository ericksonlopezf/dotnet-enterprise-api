# Contributing to dotnet-enterprise-api

Thank you for your interest in contributing! This document provides guidelines for contributing to this project.

## Getting Started

1. **Fork** the repository
2. **Clone** your fork locally
3. Create a **feature branch** from `develop`: `git checkout -b feature/your-feature develop`
4. Make your changes
5. **Run tests** to ensure nothing is broken
6. **Commit** with a clear message
7. **Push** to your fork and create a **Pull Request** against `develop`

## Development Setup

```bash
# Clone
git clone https://github.com/<your-username>/dotnet-enterprise-api.git
cd dotnet-enterprise-api

# Restore and build
dotnet restore
dotnet build --configuration Release

# Run unit tests
dotnet test tests/EnterpriseApi.Tests.Unit --configuration Release

# Run integration tests (requires Docker)
dotnet test tests/EnterpriseApi.Tests.Integration --configuration Release
```

> **Note:** Integration tests use Testcontainers and require Docker Desktop or Docker Engine.

## Code Standards

This project enforces strict code quality. Your PR must pass all of these:

- **TreatWarningsAsErrors** — zero warnings allowed
- **Nullable enabled** — all reference types must be annotated
- **WarningLevel 5** — maximum warning sensitivity
- **EnforceCodeStyleInBuild** — code style rules are build errors
- **EditorConfig** — formatting rules in `.editorconfig`

## Pull Request Guidelines

- **One concern per PR** — keep changes focused
- **Include tests** — unit tests for logic, integration tests for API/database operations
- **Update CHANGELOG.md** — add your changes under `[Unreleased]`
- **Follow SemVer** — breaking changes require a major version bump discussion
- **Follow Clean Architecture** — respect the dependency rule (Domain ← Application ← Infrastructure ← Api)

## What to Contribute

- 🐛 Bug fixes with a failing test that proves the fix
- 📖 Documentation improvements
- ⚡ Performance improvements (with benchmark evidence)
- ✨ New features (open an issue first to discuss)

## What NOT to Contribute

- ❌ Breaking API changes without prior discussion
- ❌ Violations of Clean Architecture dependency rule
- ❌ Generated files or build artifacts

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).
