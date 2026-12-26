var builder = DistributedApplication.CreateBuilder(args);

// Spins up a free PostgreSQL container with persistent volume + pgAdmin UI
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var catalogDb = postgres.AddDatabase("catalogdb");

var redis = builder.AddRedis("redis")
    .WithDataVolume();

var keycloak = builder.AddKeycloak("keycloak", 8080)
    .WithDataVolume();

var rabbitmq = builder.AddRabbitMQ("messaging")
    .WithDataVolume()
    .WithManagementPlugin();

var catalogApi = builder.AddDotnetProject("catalog-api", "../Catalog.API/Catalog.API.csproj")
    .WithReference(catalogDb)
    .WithReference(keycloak)
    .WaitFor(catalogDb)
    .WaitFor(keycloak)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

var orderingDb = postgres.AddDatabase("orderingdb");



builder.AddDotnetProject("ordering-api", "../Ordering.API/Ordering.API.csproj")
    .WithReference(orderingDb)
    .WithReference(keycloak)
    .WithReference(rabbitmq)
    .WaitFor(orderingDb)
    .WaitFor(keycloak)
    .WaitFor(rabbitmq);

builder.AddDotnetProject("basket-api", "../Basket.API/Basket.API.csproj")
    .WithReference(redis)
    .WithReference(keycloak)
    .WithReference(catalogApi)
    .WaitFor(redis)
    .WaitFor(keycloak);

builder.Build().Run();
