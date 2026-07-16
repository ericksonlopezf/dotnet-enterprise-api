using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Api.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ─── Logging ──────────────────────────────────────────────────────────────────
builder.AddSerilog();

// ─── Application Layer ────────────────────────────────────────────────────────
builder.Services.AddApplication();

// ─── Infrastructure Layer ─────────────────────────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ─── Authentication & Authorization ──────────────────────────────────────────
builder.Services.AddAuth(builder.Configuration);

// ─── API Features ─────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod()));

builder.Services.AddOutputCache(options =>
    options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromSeconds(30))));

// ─── App Pipeline ─────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseHttpsRedirection();
app.UseCors();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<RequestContextMiddleware>();

// ─── Endpoints ────────────────────────────────────────────────────────────────
app.MapProductEndpoints();
app.MapHealthChecks("/health");

await app.RunAsync();

// Required for integration test WebApplicationFactory
public partial class Program;
