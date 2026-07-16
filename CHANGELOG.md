# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] — 2026-07-16

### Added
- Clean Architecture REST API template (ASP.NET Core 10 Minimal APIs)
- CQRS with MediatR 12 (Commands + Queries co-located by feature)
- FluentValidation 11 pipeline behavior (automatic input validation)
- JWT Bearer authentication with refresh token rotation
- Dapper + Npgsql persistence layer (via `dapper-extensions-pg`)
- Result pattern for error handling (via `dotnet-shared-kernel`)
- Serilog structured logging with correlation IDs
- Unit tests (NSubstitute + AwesomeAssertions)
- Integration tests (Testcontainers + WebApplicationFactory)
- GitHub Actions CI (unit + integration test jobs)

[Unreleased]: https://github.com/ericksonlopezf/dotnet-enterprise-api/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/ericksonlopezf/dotnet-enterprise-api/releases/tag/v1.0.0
