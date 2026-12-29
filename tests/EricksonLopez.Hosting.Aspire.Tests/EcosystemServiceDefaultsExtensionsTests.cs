// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace EricksonLopez.Hosting.Aspire.Tests;

public sealed class EcosystemServiceDefaultsExtensionsTests
{
    [Fact]
    public void AddEcosystemServiceDefaults_WhenBuilderNull_ThrowsArgumentNullException()
    {
        IHostApplicationBuilder builder = null!;
        var act = () => builder.AddEcosystemServiceDefaults();
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddEcosystemServiceDefaults_RegistersHealthCheckServices()
    {
        var builder = WebApplication.CreateBuilder();

        builder.AddEcosystemServiceDefaults();

        var app = builder.Build();
        var healthCheckService = app.Services.GetService<HealthCheckService>();

        healthCheckService.Should().NotBeNull();
    }

    [Fact]
    public void MapDefaultEndpoints_WhenAppNull_ThrowsArgumentNullException()
    {
        WebApplication app = null!;
        var act = () => app.MapDefaultEndpoints();
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void MapDefaultEndpoints_AddsEndpointsToRouteTable()
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddEcosystemServiceDefaults();

        var app = builder.Build();
        var result = app.MapDefaultEndpoints();

        result.Should().NotBeNull();
    }
}
