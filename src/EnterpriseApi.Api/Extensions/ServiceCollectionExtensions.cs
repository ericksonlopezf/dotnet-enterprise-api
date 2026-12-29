// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Infrastructure.Auth;
using EnterpriseApi.Infrastructure.Persistence.Repositories;
using EricksonLopez.Events.OpenTelemetry;
using EricksonLopez.Mediator;
using EricksonLopez.Result.OpenTelemetry;
using EricksonLopez.SqlBuilder.OpenTelemetry;
using EricksonLopez.Transaction;
using EricksonLopez.Transaction.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;

namespace EnterpriseApi.Api.Extensions;

/// <summary>
/// Provides extension methods for registering application, infrastructure, authentication, and observability services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers application-layer Mediator handlers, FluentValidation pipeline behaviors, and command validators.
    /// </summary>
    /// <remarks>
    /// Configures EricksonLopez Mediator, registers <see cref="CreateProductValidator"/>,
    /// <see cref="CreateProductsBatchValidator"/>, <see cref="GetProductsByIdsValidator"/>, and <see cref="UpdateProductValidator"/>,
    /// and enables validation failure factories for <see cref="Guid"/>, <see cref="IReadOnlyList{T}"/> of <see cref="Guid"/>,
    /// and <see cref="IReadOnlyList{T}"/> of <see cref="ProductDto"/>.
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add service registrations to.</param>
    /// <returns>The same <paramref name="services"/> instance for method chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddEricksonLopezMediator();
        services.AddMediatorFluentValidation();
        services.AddMediatorFluentValidationValidator<CreateProductValidator, CreateProductCommand>();
        services.AddMediatorFluentValidationValidator<CreateProductsBatchValidator, CreateProductsBatchCommand>();
        services.AddMediatorFluentValidationValidator<GetProductsByIdsValidator, GetProductsByIdsQuery>();
        services.AddMediatorFluentValidationValidator<UpdateProductValidator, UpdateProductCommand>();
        services.AddMediatorValidationFailureFactory<Guid>();
        services.AddMediatorValidationFailureFactory<IReadOnlyList<Guid>>();
        services.AddMediatorValidationFailureFactory<IReadOnlyList<ProductDto>>();

        return services;
    }

    /// <summary>
    /// Registers infrastructure database connections, repositories, transaction management, and authentication adapters.
    /// </summary>
    /// <remarks>
    /// Registers <see cref="IDbConnectionFactory"/> (<see cref="PostgreSqlConnectionFactory"/>) as <c>Singleton</c>,
    /// and registers <see cref="NpgsqlConnection"/>, <see cref="IProductRepository"/> (<see cref="ProductRepository"/>),
    /// <see cref="ITransactionManager"/> (<see cref="TransactionManager"/>), <see cref="IJwtTokenService"/>
    /// (<see cref="JwtTokenService"/>), and <see cref="ICurrentUser"/> (<see cref="HttpContextCurrentUser"/>) as <c>Scoped</c>,
    /// along with <see cref="Microsoft.AspNetCore.Http.IHttpContextAccessor"/>.
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add service registrations to.</param>
    /// <param name="configuration">The application configuration providing the <c>DefaultConnection</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for method chaining.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<NpgsqlConnection>(_ =>
            new NpgsqlConnection(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IProductRepository, ProductRepository>();

        services.AddSingleton<IDbConnectionFactory>(_ =>
            new PostgreSqlConnectionFactory(configuration.GetConnectionString("DefaultConnection") ?? string.Empty));
        services.AddScoped<ITransactionManager, TransactionManager>();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        return services;
    }

    /// <summary>
    /// Configures JWT Bearer authentication and authorization services using the <c>Jwt</c> configuration section.
    /// </summary>
    /// <remarks>
    /// Validates token issuer, audience, lifetime, and HMAC-SHA256 signing key from <c>Jwt:SecretKey</c>
    /// with <see cref="TimeSpan.Zero"/> clock skew (no expiration grace period).
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add authentication and authorization services to.</param>
    /// <param name="configuration">The application configuration providing <c>Jwt:SecretKey</c>, <c>Jwt:Issuer</c>, and <c>Jwt:Audience</c>.</param>
    /// <returns>The same <paramref name="services"/> instance for method chaining.</returns>
    public static IServiceCollection AddAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("Jwt");
        var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.Zero // No grace period on token expiry
                };
            });

        services.AddAuthorization();
        return services;
    }

    /// <summary>
    /// Registers OpenTelemetry tracing, metrics, ecosystem instrumentation, and console exporters.
    /// </summary>
    /// <remarks>
    /// Registers <see cref="ResultMetrics"/>, ASP.NET Core and HTTP client instrumentation,
    /// <see cref="SqlBuilderInstrumentation.ActivitySourceName"/>, <c>EricksonLopez.Mediator</c>,
    /// and EricksonLopez Events instrumentation with console exporters.
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add OpenTelemetry services to.</param>
    /// <returns>The same <paramref name="services"/> instance for method chaining.</returns>
    public static IServiceCollection AddOpenTelemetryObservability(this IServiceCollection services)
    {
        services.AddResultMetrics();

        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddSource(SqlBuilderInstrumentation.ActivitySourceName)
                    .AddSource("EricksonLopez.Mediator")
                    .AddEventsInstrumentation()
                    .AddConsoleExporter();
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter(ResultMetrics.MeterName)
                    .AddMeter("EricksonLopez.Mediator")
                    .AddEventsInstrumentation()
                    .AddConsoleExporter();
            });

        return services;
    }

    /// <summary>
    /// Configures Serilog structured logging bound to the host application configuration.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder"/> whose services and configuration are used.</param>
    /// <returns>The same <paramref name="builder"/> instance for method chaining.</returns>
    public static IHostApplicationBuilder AddSerilog(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSerilog(config =>
            config.ReadFrom.Configuration(builder.Configuration));
        return builder;
    }
}
