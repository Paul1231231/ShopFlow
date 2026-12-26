# ShopFlow — Cloud-Native .NET Microservices Backend

![CI](https://github.com/paul1231231/ShopFlow/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet)
![Aspire](https://img.shields.io/badge/.NET-Aspire-512BD4)
![License](https://img.shields.io/badge/Stack-100%25%20Free%20%26%20OSS-brightgreen)

**ShopFlow** is a production-grade, cloud-native .NET backend inspired by and referencing Microsoft's official [**`dotnet/eShop`**](https://github.com/dotnet/eShop) reference architecture.

Built with a **100% free and open-source stack**, it demonstrates how to choose the right architectural pattern per service — from lean Minimal API CRUD (`Catalog.API`) and low-latency Redis caching (`Basket.API`) to full Domain-Driven Design, CQRS, and the Transactional Outbox pattern (`Ordering.API`).

---

## Architecture Overview

```mermaid
flowchart LR
    Client[Client / Scalar OpenAPI] -->|OIDC / JWT| KC[Keycloak]
    Client -->|REST + Rate Limit + Cache| Cat[Catalog.API]
    Client -->|REST + JWT| Bas[Basket.API]
    Client -->|REST + JWT| Ord[Ordering.API]

    Bas -->|Service Discovery + Polly| Cat
    Bas --> Redis[(Redis)]
    Cat --> CatDB[(PostgreSQL: catalogdb)]
    Ord --> OrdDB[(PostgreSQL: orderingdb + Outbox)]

    Ord -->|Outbox Worker| RMQ((RabbitMQ))
    RMQ -->|Idempotent Consumer| Cat
```

---

## Reference Mapping to `dotnet/eShop`

Like [`dotnet/eShop`](https://github.com/dotnet/eShop), ShopFlow intentionally avoids a one-size-fits-all architecture:

| ShopFlow Service | `dotnet/eShop` Reference | Pattern & Responsibilities |
|---|---|---|
| `src/Catalog.API` | `Catalog.API` | **Minimal APIs + Vertical CRUD** — PostgreSQL, EF Core migrations, pagination, Output Caching, Fixed-Window Rate Limiting, and idempotent stock deduction. |
| `src/Basket.API` | `Basket.API` | **Low-Latency State + Resilience** — Redis (`IConnectionMultiplexer`) with 7-day sliding TTL, JWT `sub`-scoped carts, and a resilient typed `HttpClient` (Polly v8 + Service Discovery) to validate prices against `Catalog.API`. |
| `src/Ordering.API` (+ `Domain` & `Infrastructure`) | `Ordering.API` / `Ordering.Domain` / `IntegrationEventLogEF` | **DDD + CQRS + Transactional Outbox** — Encapsulated `Order` Aggregate Root, Value Objects (`Address`), FluentValidation, `AsNoTracking()` read queries, and atomic outbox publishing to RabbitMQ. |
| `src/ShopFlow.AppHost` & `ServiceDefaults` | `eShop.AppHost` & `eShop.ServiceDefaults` | **Cloud-Native Orchestration** — .NET Aspire local container orchestration, OpenTelemetry (traces, metrics, logs), and `/health` + `/alive` probes. |

---

## Tech Stack (100% Free & Open Source)

| Category | Technology |
|---|---|
| **Runtime & Web** | .NET 11, ASP.NET Core Minimal APIs, Scalar OpenAPI |
| **Orchestration & Telemetry** | .NET Aspire, OpenTelemetry Dashboard |
| **Databases & Caching** | PostgreSQL (`Npgsql` + EF Core), Redis (`StackExchange.Redis`) |
| **Messaging & Reliability** | RabbitMQ (`RabbitMQ.Client` v7), Transactional Outbox, Idempotent Consumers, Polly v8 |
| **Identity & Security** | Keycloak (OIDC / JWT Bearer), RFC 7807 `ProblemDetails` |
| **Testing & CI/CD** | xUnit, `WebApplicationFactory`, Testcontainers (PostgreSQL + RabbitMQ), Docker, GitHub Actions |

---

## Getting Started (Local Development)

### Prerequisites
- [.NET 11 SDK](https://dotnet.microsoft.com/)
- Container runtime (**Docker Desktop**, **Colima**, or **Podman**)

### 1. Clone & Run the Full Distributed Stack
```bash
git clone https://github.com/<YOUR_USERNAME>/ShopFlow.git
cd ShopFlow
dotnet run --project src/ShopFlow.AppHost
```
.NET Aspire automatically starts **PostgreSQL**, **pgAdmin**, **Redis**, **RabbitMQ** (with Management UI), **Keycloak**, and all 3 APIs, then prints the **Aspire Dashboard** URL in your terminal.

### 2. Configure Keycloak (First Run Only)
1. Open the **Aspire Dashboard**, copy the auto-generated `KEYCLOAK_ADMIN_PASSWORD` from the `keycloak` resource, and log in at `http://localhost:8080`.
2. Create a realm named `shopflow`.
3. Create a public client `shopflow-client` with **Direct access grants** enabled.
4. Create a test user (e.g., `demo` / `Password123!`).

### 3. Explore the APIs
- **Scalar Interactive Docs:** Visit `/scalar/v1` on any service port shown in the Aspire Dashboard.
- **Health Checks:** Visit `/health` and `/alive` on any service.
- **Distributed Traces:** Open **Aspire Dashboard → Traces** to inspect live end-to-end spans across HTTP, PostgreSQL, Redis, and RabbitMQ.

---

## Running Automated Tests

The test suite includes **16 pure DDD unit tests** (`Ordering.UnitTests`) and **4 real-container integration tests** (`Catalog.FunctionalTests`) powered by **Testcontainers** (PostgreSQL + RabbitMQ).

```bash
dotnet test --verbosity normal
```
*(No manual database or broker setup is required — Testcontainers automatically provisions and tears down ephemeral containers.)*

---

## Docker Builds

All services use multi-stage, non-root (`$APP_UID`) Dockerfiles listening on port `8080`:

```bash
docker build -f src/Catalog.API/Dockerfile -t shopflow-catalog .
docker build -f src/Basket.API/Dockerfile -t shopflow-basket .
docker build -f src/Ordering.API/Dockerfile -t shopflow-ordering .
```

---

## Acknowledgements

Architectural patterns, service boundaries, and reliability practices are modeled after Microsoft's official [**`dotnet/eShop`**](https://github.com/dotnet/eShop) reference application.
