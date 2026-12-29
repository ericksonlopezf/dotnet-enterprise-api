## Description

Brief description of the changes in this PR.

## Affected Projects

- [ ] `src/EnterpriseApi.Domain`
- [ ] `src/EnterpriseApi.Application`
- [ ] `src/EnterpriseApi.Infrastructure`
- [ ] `src/EnterpriseApi.Api`
- [ ] `src/EricksonLopez.Hosting.Aspire`
- [ ] `samples/EricksonLopez.EnterpriseApi.Showcase`
- [ ] `tests/` or `docs/`

## Type of Change

- [ ] 🐛 Bug fix (non-breaking change that fixes an issue)
- [ ] ✨ New feature (non-breaking change that adds functionality)
- [ ] 💥 Breaking change (fix or feature that would cause existing functionality to not work as expected)
- [ ] 📖 Documentation update
- [ ] ♻️ Refactoring (no functional changes)

## Quality Gate Checklist

- [ ] Clean Architecture dependency boundaries preserved (`Domain` ← `Application` ← `Infrastructure` ← `Api`)
- [ ] `dotnet build EnterpriseApi.slnx -c Release -warnaserror` succeeds (`CS1591 = 0`, `<ImplicitUsings>disable</ImplicitUsings>`)
- [ ] `Count == 1` top-level type per file in `src/` and `./scripts/verify-compliance.ps1` passes with `0` violations
- [ ] `dotnet format EnterpriseApi.slnx --verify-no-changes` passes
- [ ] Unit (`EnterpriseApi.Tests.Unit`), Aspire (`EricksonLopez.Hosting.Aspire.Tests`), integration (`EnterpriseApi.Tests.Integration`, when applicable), and Showcase (`-- --all`) suites pass
- [ ] `CHANGELOG.md` updated under `## [Unreleased]` (if user-visible) and `docs/` updated as needed

## Related Issues

Closes #<!-- issue number -->
