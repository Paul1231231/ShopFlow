# Stage 1: Restore & Publish
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy project files first for Docker layer caching
COPY src/Ordering.API/Ordering.API.csproj src/Ordering.API/
COPY src/Ordering.Domain/Ordering.Domain.csproj src/Ordering.Domain/
COPY src/Ordering.Infrastructure/Ordering.Infrastructure.csproj src/Ordering.Infrastructure/
COPY src/ShopFlow.ServiceDefaults/ShopFlow.ServiceDefaults.csproj src/ShopFlow.ServiceDefaults/
COPY src/ShopFlow.Contracts/ShopFlow.Contracts.csproj src/ShopFlow.Contracts/
RUN dotnet restore src/Ordering.API/Ordering.API.csproj

# Copy source and publish
COPY src/Ordering.API/ src/Ordering.API/
COPY src/Ordering.Domain/ src/Ordering.Domain/
COPY src/Ordering.Infrastructure/ src/Ordering.Infrastructure/
COPY src/ShopFlow.ServiceDefaults/ src/ShopFlow.ServiceDefaults/
COPY src/ShopFlow.Contracts/ src/ShopFlow.Contracts/
RUN dotnet publish src/Ordering.API/Ordering.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Minimal Non-Root Runtime
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "Ordering.API.dll"]
