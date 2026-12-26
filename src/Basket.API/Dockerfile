# Stage 1: Restore & Publish
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy project files first for Docker layer caching
COPY src/Basket.API/Basket.API.csproj src/Basket.API/
COPY src/ShopFlow.ServiceDefaults/ShopFlow.ServiceDefaults.csproj src/ShopFlow.ServiceDefaults/
RUN dotnet restore src/Basket.API/Basket.API.csproj

# Copy source and publish
COPY src/Basket.API/ src/Basket.API/
COPY src/ShopFlow.ServiceDefaults/ src/ShopFlow.ServiceDefaults/
RUN dotnet publish src/Basket.API/Basket.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Minimal Non-Root Runtime
FROM mcr.microsoft.com/dotnet/asp
 