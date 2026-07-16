using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Common.Behaviors;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Infrastructure.Auth;
using EnterpriseApi.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Security.Claims;
using System.Text;
using Serilog;

namespace EnterpriseApi.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = typeof(CreateProductCommand).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(applicationAssembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(applicationAssembly);

        return services;
    }

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database connection — scoped (one per HTTP request)
        services.AddScoped<NpgsqlConnection>(_ =>
            new NpgsqlConnection(configuration.GetConnectionString("DefaultConnection")));

        // Repositories
        services.AddScoped<IProductRepository, ProductRepository>();

        // Unit of Work — simple implementation via connection
        services.AddScoped<IUnitOfWork, NpgsqlUnitOfWork>();

        // Auth services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        return services;
    }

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

    public static IHostApplicationBuilder AddSerilog(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSerilog(config =>
            config.ReadFrom.Configuration(builder.Configuration));
        return builder;
    }
}

// ─── Simple implementations ───────────────────────────────────────────────────

file sealed class NpgsqlUnitOfWork : IUnitOfWork
{
    // With Dapper, persistence is immediate. UoW is a no-op here but
    // allows future migration to a true transaction-based UoW.
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
}

file sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private readonly ClaimsPrincipal? _user = accessor.HttpContext?.User;

    public Guid? UserId => _user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) is { } claim
        ? Guid.TryParse(claim.Value, out var id) ? id : null
        : null;

    public string? Email => _user?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
    public bool IsAuthenticated => _user?.Identity?.IsAuthenticated is true;
}
