# Verified toolchain and package versions

Recorded from the build environment on 2026-12-10.

## SDK / runtime

| Component | Version |
|-----------|---------|
| .NET SDK | 11.0.100 |
| TargetFramework | net11.0 |
| LangVersion | 15.0 |
| ASP.NET Core shared framework | 11.0.0 |
| Docker CLI (host) | 29.10.1 |
| Docker Compose | v5.8.1 |

## NuGet packages (exact installed)

| Package | Version | Project(s) |
|---------|---------|------------|
| Microsoft.EntityFrameworkCore.SqlServer | 11.0.1 | Infrastructure, IntegrationTests, SecurityTests |
| Microsoft.EntityFrameworkCore.Design | 11.0.1 | Infrastructure, Api |
| Microsoft.EntityFrameworkCore.InMemory | 11.0.1 | UnitTests |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Api |
| Microsoft.AspNetCore.OpenApi | 11.0.0 | Api (template default) |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 | IntegrationTests, SecurityTests |
| System.IdentityModel.Tokens.Jwt | 8.16.0 | Infrastructure |
| Serilog.AspNetCore | 10.0.0 | Api |
| Serilog.Sinks.Console | 6.1.1 | Api |
| Testcontainers.MsSql | 4.17.0 | IntegrationTests, SecurityTests |
| xunit | 2.9.3 | all test projects |
| xunit.runner.visualstudio | 3.1.5 | all test projects |
| Microsoft.NET.Test.Sdk | 18.0.1 | all test projects |
| FluentAssertions | 8.8.0 | all test projects |
| Moq | 4.20.72 | UnitTests |

SQL Server container image referenced: `mcr.microsoft.com/mssql/server:2022-latest`.
