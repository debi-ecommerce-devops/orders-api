# Orders Microservice — `orders-api`

Order orchestration microservice for the **eCommerce Microservices** platform. Persists orders in **MongoDB**, enriches responses with user and product data from peer microservices via **Polly**-wrapped HTTP clients, caches peer lookups in **Redis** (with graceful fallback), and consumes catalog change events from **RabbitMQ** via a `BackgroundService`.

Part of the [eCommerce Microservices](https://github.com/debi-ecommerce-devops) backend platform alongside [`users-api`](https://github.com/debi-ecommerce-devops/users-api), [`products-api`](https://github.com/debi-ecommerce-devops/products-api), and [`api-gateway`](https://github.com/debi-ecommerce-devops/api-gateway).

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet) ![MongoDB](https://img.shields.io/badge/MongoDB-Driver-47A248?logo=mongodb) ![Redis](https://img.shields.io/badge/Redis-Cache-DC382D?logo=redis) ![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Consumer-FF6600?logo=rabbitmq) ![Polly](https://img.shields.io/badge/Polly-Resilience-6C4EE3)

## Architecture & Role

```mermaid
flowchart LR
    GW[API Gateway] -->|HTTP| O[Orders API]
    O -->|HTTP + Polly| U[Users API]
    O -->|HTTP + Polly| P[Products API]
    O <-->|Read-through cache| R[(Redis)]
    O --> DB[(MongoDB<br/>eCommerceOrders)]
    P -->|Update / delete events| MQ[(RabbitMQ)]
    MQ -->|BackgroundService consumer| O

    style O fill:#4c8bf5,color:#fff
```

### Project Layout

```text
orders-api/
├── database/
│   └── init-orders-db.js                # Idempotent MongoDB seed script (mongosh compatible)
├── eCommerce.BLL/                       # DTOs, Typed HttpClients, Polly Policies, Redis Cache, RabbitMQ Consumer
├── eCommerce.DAL/                       # MongoDbContext, MongoDatabaseInitializer, OrderRepository
├── eCommerce.API/                       # OrdersController, GlobalValidationFilter, GlobalExceptionHandlingMiddleware, HealthChecks
├── eCommerce.BLL.Tests/                 # 51 unit tests (OrderService, Polly policies, HttpClients, Redis, RabbitMQ)
└── eCommerceSolution.OrdersService.sln
```

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | ASP.NET Core Web API (`.NET 10`) |
| Data Access | `MongoDB.Driver` |
| Database | MongoDB |
| Distributed Cache | Redis (`Microsoft.Extensions.Caching.StackExchangeRedis`) with graceful outage fallback |
| Resilience | Polly (Retry with exponential backoff, Circuit Breaker, Timeout, Bulkhead, Fallback) |
| Messaging | `RabbitMQ.Client` consumer hosted in `RabbitMQBackgroundService` |
| Validation | FluentValidation via `GlobalValidationFilter` |
| Observability | ASP.NET Core Health Checks (`/health`, `/health/live`, `/health/ready`), Swagger / OpenAPI |
| Testing | xUnit, Moq, AutoFixture (`AutoMoq`), FluentAssertions |

## API Endpoints

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/orders` | Retrieve all orders (enriched with User & Product details) |
| `GET` | `/api/orders/search/orderid/{orderID}` | Retrieve a single order by UUID |
| `GET` | `/api/orders/search/productid/{productID}` | Retrieve orders containing a given product UUID |
| `GET` | `/api/orders/search/orderDate/{orderDate}` | Retrieve orders placed on a specific date |
| `GET` | `/api/orders/search/userid/{userID}` | Retrieve orders belonging to a given user UUID |
| `POST` | `/api/orders` | Create an order (validates user + products and calculates totals) |
| `PUT` | `/api/orders/{orderID}` | Update an existing order |
| `DELETE` | `/api/orders/{orderID}` | Delete an order |
| `GET` | `/health` | Aggregated service + MongoDB health report |
| `GET` | `/health/live` | Liveness probe (process health) |
| `GET` | `/health/ready` | Readiness probe (verifies MongoDB connectivity via `{ ping: 1 }`) |

## Configuration & Environment Variables

| Variable | Description | Default |
|---|---|---|
| `ASPNETCORE_URLS` | Listening address(es) (e.g., `http://+:8080` in containers) | `http://localhost:7000` (local profile) |
| `ASPNETCORE_ENVIRONMENT` | Runtime environment (`Development` / `Production`) | `Production` |
| `DB_HOST` | MongoDB hostname or IP | `localhost` |
| `DB_PORT` | MongoDB port | `27017` |
| `DB_NAME` | MongoDB database name | `eCommerceOrders` |
| `DB_USERNAME` / `DB_PASSWORD` | Optional MongoDB authentication credentials | *(unauthenticated)* |
| `USERS_MICROSERVICE_NAME` | Downstream Users API hostname | `localhost` |
| `USERS_MICROSERVICE_PORT` | Downstream Users API HTTP port | `8000` |
| `PRODUCTS_MICROSERVICE_NAME` | Downstream Products API hostname | `localhost` |
| `PRODUCTS_MICROSERVICE_PORT` | Downstream Products API HTTP port | `9000` |
| `REDIS_HOST` | Redis hostname | `localhost` |
| `REDIS_PORT` | Redis port | `6379` |
| `REDIS_PASSWORD` | Optional Redis password | *(none)* |
| `RABBITMQ_HOST` | RabbitMQ broker hostname | `localhost` |
| `RABBITMQ_PORT` | RabbitMQ AMQP port | `5672` |
| `RABBITMQ_USERNAME` | RabbitMQ username | `guest` |
| `RABBITMQ_PASSWORD` | RabbitMQ password | `guest` |
| `RABBITMQ_PRODUCT_EXCHANGE` | Direct exchange for catalog events | `product.exchange` |
| `RABBITMQ_PRODUCT_UPDATE_NAME_ROUTING_KEY` | Routing key for product rename events | `product.update.name` |
| `RABBITMQ_PRODUCT_UPDATE_QUEUE` | Queue name for product rename events | `product.update.queue` |
| `RABBITMQ_PRODUCT_DELETE_ROUTING_KEY` | Routing key for product delete events | `product.delete` |
| `RABBITMQ_PRODUCT_DELETE_QUEUE` | Queue name for product delete events | `product.delete.queue` |
| `Database__SeedSampleData` | Seed initial sample orders if `Orders` collection is empty | `true` |
| `SWAGGER_ENABLED` | Enable Swagger UI outside `Development` (`true` / `false`) | `false` |

Polly thresholds (`RetryCount`, `RetryBackoffBase`, `BreakingThreshold`, `BreakDuration`, `Timeout`, `MaxParallelization`, `MaxQueuingActions`) can also be tuned via `UsersMicroservice__*` and `ProductsMicroservice__*` environment variables.

## Database Setup

On startup, `MongoDatabaseInitializer` seeds sample orders when `Orders` is empty. You can also seed MongoDB explicitly with `mongosh`:

```bash
mongosh mongodb://localhost:27017/eCommerceOrders database/init-orders-db.js
```

## Build, Test & Run Locally

```bash
# Restore & build
dotnet restore eCommerceSolution.OrdersService.sln
dotnet build eCommerceSolution.OrdersService.sln --no-restore

# Run unit tests (51 tests)
dotnet test eCommerceSolution.OrdersService.sln --no-build

# Run locally on http://localhost:7000
dotnet run --project eCommerce.API --launch-profile http
```
