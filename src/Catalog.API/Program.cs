using Scalar.AspNetCore;
using Catalog.API.Apis;
using Catalog.API.Infrastructure;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(); // OpenTelemetry, Health Checks, Resilience
builder.AddNpgsqlDbContext<CatalogDbContext>("catalogdb");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.AddRabbitMQClient("messaging");
builder.Services.AddHostedService<OrderCreatedConsumerWorker>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("fixed", limiter =>
    {
        limiter.PermitLimit = 100;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("CatalogList", policy =>
        policy.Expire(TimeSpan.FromSeconds(30)).Tag("catalog"));
});
builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer("keycloak", realm: "shopflow", options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.TokenValidationParameters.ValidateAudience = false;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    await app.MigrateAndSeedAsync();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();

app.MapDefaultEndpoints();
app.MapCatalogApi();

app.Run();

public partial class Program;