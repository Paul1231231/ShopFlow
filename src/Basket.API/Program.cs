using Basket.API.Apis;
using Basket.API.Repositories;
using Scalar.AspNetCore;
using Basket.API.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRedisClient("redis");

builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer("keycloak", realm: "shopflow", options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.TokenValidationParameters.ValidateAudience = false; // Relaxed for local dev; enforce Audience in prod
    });

builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddScoped<IBasketRepository, RedisBasketRepository>();
builder.Services.AddHttpClient<CatalogClient>(client =>
{
    // "https+http://" tells Aspire Service Discovery to prefer HTTPS and fall back to HTTP
    client.BaseAddress = new Uri("https+http://catalog-api");
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapBasketApi();

app.Run();
