# MedicineInventory

A Clean Architecture ASP.NET Core solution for tracking medicine stock and sales: a Web API with an event-driven sales pipeline backed by Kafka, plus a React single-page front end that consumes it.

## Architecture

```
MedicineInventory            (Web API — controllers, Program.cs, exception handler)
  -> MedicineInventory.Application   (services, DTOs, AutoMapper profile)
  -> MedicineInventory.Infrastructure (repositories, Kafka producer/consumers)
       -> MedicineInventory.Domain    (entities, repository/producer interfaces, exceptions)
  -> MedicineInventory.Infrastructure

MedicineInventory.Tests      (xUnit + Moq — services and controllers)

MedicineInventory.Web        (React + Vite SPA — calls the API over HTTP, no direct project reference)
```

| Project | Contents |
|---|---|
| `MedicineInventory.Domain` | `Medicine`, `Sales`, `SaleCreatedEvent` entities; `IMedicineRepository`, `ISaleRepository`, `IKafkaProducer` interfaces; `AppException` and subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) |
| `MedicineInventory.Application` | `IMedicineService`/`MedicineService`, `ISaleService`/`SaleService`, DTOs (`MedicineDto`, `SaleDto`), AutoMapper `MappingProfile` |
| `MedicineInventory.Infrastructure` | `MedicineRepository`/`SaleRepository` (JSON file persistence), `KafkaProducer`, `InventoryConsumer`/`SalesConsumer` (background services) |
| `MedicineInventory` | `MedicinesController`, `SalesController`, `GlobalExceptionHandler`, `Program.cs` |
| `MedicineInventory.Tests` | xUnit tests for `MedicineService`/`SaleService` and `MedicinesController`/`SalesController` |
| `MedicineInventory.Web` | React (Vite, JS) SPA — routed pages for Medicines and Sales, calling the API via `fetch` |

Targets **.NET 10**.

## Prerequisites

- .NET 10 SDK (only needed if running outside Docker)
- Node.js 20+ / npm (only needed if running the front end outside Docker)
- Docker Desktop — runs Kafka, and optionally the API and web app too

## Running it

### Option A: full stack in Docker (recommended)

```bash
docker compose up -d --build
```

Brings up three containers:

| Service | Container | URL |
|---|---|---|
| `kafka` | `medicine-inventory-kafka` | `localhost:9092` (broker) |
| `api` | `medicine-inventory-api` | http://localhost:5296 (Swagger at `/swagger`) |
| `web` | `medicine-inventory-web` | http://localhost:5237 |

`api` waits for Kafka's healthcheck before starting; `web` waits for `api`. The API's `App_Data` folder (its JSON data files) is persisted in the `api-data` named volume, so data survives `docker compose down` (but not `docker compose down -v`).

`web` is a two-stage build: the React app is compiled with Vite, then served as static files by nginx (see `MedicineInventory.Web/Dockerfile`). nginx also reverse-proxies `/api/*` to the `api` container (`MedicineInventory.Web/nginx.conf`), so the browser only ever talks to one origin.

Stop everything with `docker compose down`.

### Option B: run locally with `dotnet run` / `npm run dev`

**1. Start Kafka only:**

```bash
docker compose up -d kafka
```

Wait until healthy:

```bash
docker inspect --format='{{.State.Health.Status}}' medicine-inventory-kafka
```

**2. Run the API:**

```bash
dotnet run --project MedicineInventory/MedicineInventory.csproj
```

Listens on `http://localhost:5296` (see `MedicineInventory/Properties/launchSettings.json`). Swagger UI is available at `/swagger` in the `Development` environment.

**3. Run the web app:**

```bash
cd MedicineInventory.Web
npm install
npm run dev
```

Listens on `http://localhost:5173`. Vite's dev server proxies `/api/*` to `http://localhost:5296` (see `server.proxy` in `vite.config.js`), so no CORS setup or extra configuration is needed — just make sure the API is running first.

## Configuration

`MedicineInventory/appsettings.json`:

```json
{
  "Kafka": { "BootstrapServers": "localhost:9092" }
}
```

In Docker Compose this is overridden via `Kafka__BootstrapServers=kafka:29092` to use the container's internal network name instead of `localhost`.

The web app has no equivalent runtime config: it always calls the relative path `/api/...`, and the *environment* it runs in resolves where that goes — Vite's dev proxy locally, nginx's reverse proxy in Docker.

## Persistence

Medicines and sales are stored as JSON files under `MedicineInventory/App_Data/` (`medicines.json`, `sales.json`), resolved at runtime via `IHostEnvironment.ContentRootPath` so the data survives `dotnet clean`/rebuilds. The `App_Data` folder name and file names are centralized in `MedicineInventory.Infrastructure/Persistence/DataFile.cs` and `AppDataPathProvider.cs` — no hardcoded path strings in the repositories themselves. In Docker, this folder is the `api-data` named volume.

## API Reference

### Medicines — `/api/medicines`

| Method | Route | Description |
|---|---|---|
| GET | `/api/medicines` | List all medicines |
| GET | `/api/medicines/{id}` | Get one medicine (404 if missing) |
| GET | `/api/medicines/search?name={text}` | Case-insensitive name search |
| POST | `/api/medicines` | Create a medicine |
| PUT | `/api/medicines/{id}` | Update a medicine (404 if missing) |
| DELETE | `/api/medicines/{id}` | Delete a medicine (404 if missing) |

`MedicineDto`:

```json
{
  "id": "int, server-assigned, ignored on create",
  "fullName": "string, required, max 200",
  "notes": "string, max 500",
  "expiryDate": "date",
  "quantity": "int, 0..2147483647",
  "price": "decimal, 0.01..79228162514264337593543950335",
  "brand": "string, required, max 100"
}
```

### Sales — `/api/sales`

| Method | Route | Description |
|---|---|---|
| GET | `/api/sales` | List all recorded sales (each includes the resolved `medicineName`) |
| GET | `/api/sales/{id}` | Get one sale (404 if missing) |
| POST | `/api/sales` | Record a sale (publishes to Kafka — see below) |

`SaleDto`:

```json
{
  "medicineId": "int, >= 1",
  "medicineName": "string, server-resolved from medicineId, read-only in practice",
  "quantitySold": "int, >= 1",
  "unitPrice": "decimal, 0.01..79228162514264337593543950335",
  "totalAmount": "decimal, server-computed",
  "saleDate": "date, defaults to UTC now if omitted"
}
```

**Sales are event-driven, not written synchronously.** `POST /api/sales` maps the request to a `SaleCreatedEvent` and publishes it to the `sales-created` Kafka topic; it does not write to `sales.json` directly. Two independent consumer groups subscribe to that topic:

- `SalesConsumer` (`sales-group`) — persists the sale to `sales.json`, computing `TotalAmount`.
- `InventoryConsumer` (`inventory-group`) — decrements the matching medicine's `Quantity` in `medicines.json` (no-ops with a logged warning if the medicine is missing or stock is insufficient).

Because of this, a sale is **eventually consistent**: it won't appear in `GET /api/sales`, and stock won't drop, until the consumers process the message — normally milliseconds later, but it depends on a reachable Kafka broker. **A local broker must be running** (`docker compose up -d kafka`, or the full stack) or `POST /api/sales` will hang until the producer's message timeout elapses.

The `201 Created` response from `POST /api/sales` echoes the *submitted* DTO, not the computed values — expect `totalAmount: 0` and a default `saleDate` in that response even though the values persisted by the consumers are correct. Use `GET /api/sales` to see the real record.

`MedicineService` and `SaleService` each cache their list/by-id reads in memory for 5 minutes. Both Kafka consumers invalidate the relevant cache entries after they write, so sales and stock changes show up on the next request rather than waiting out the TTL.

## Web front end

`MedicineInventory.Web` is a React SPA built with Vite (plain JS, no TypeScript). It has no project reference to the API — it only talks to it over HTTP, via `fetch` wrappers in `src/api/`.

### Pages

Client-side routed with `react-router-dom` — no full page reloads between them:

- **Medicines** (`/medicines`) — list, with:
  - Red row highlight for medicines expiring within 30 days, yellow for stock below 10 (red takes priority when both apply).
  - A search box that calls `GET /api/medicines/search`.
  - Add / Edit / Delete (with a confirmation page).
- **Sales** (`/sales`) — list (showing the resolved medicine name) and a Record Sale form with a medicine dropdown.

Prices are displayed in Indian Rupees (`toLocaleString('en-IN', { style: 'currency', currency: 'INR' })`).

### How it talks to the API

Every request goes to the relative path `/api/...`:

- In dev (`npm run dev`), Vite's `server.proxy` forwards `/api/*` to `http://localhost:5296`.
- In Docker, nginx's `location /api/` block reverse-proxies to the `api` container.

Server-side validation errors (ASP.NET Core's automatic `ValidationProblemDetails` for invalid `[Required]`/`[Range]`/`[StringLength]` DTOs) are parsed out of the response body and shown per-field on the form; client-side validation runs first so most of these never reach the server.

## Error handling

`GlobalExceptionHandler` (registered via `AddExceptionHandler`/`AddProblemDetails`/`UseExceptionHandler` in `Program.cs`) maps unhandled exceptions to RFC 7807 `ProblemDetails` responses:

- `AppException` subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) map to their declared HTTP status.
- `ArgumentException`/`ArgumentNullException` → 400, `UnauthorizedAccessException` → 401, anything else → 500.
- In `Development`, `exception.Message` is included in the response; otherwise only `AppException` messages are exposed.

`GetById` endpoints instead return ASP.NET Core's built-in `NotFound()` (a plainer 404 shape) rather than throwing — a deliberate difference between read paths and mutating paths (`Update`/`Delete` throw `NotFoundException`).

DTO validation (`[Required]`, `[Range]`, `[StringLength]`) is enforced automatically by `[ApiController]`'s model binding — invalid requests get a 400 with per-field messages before reaching the controller action.

## Testing

**.NET** (`MedicineInventory.Tests`, xUnit + Moq):

```bash
dotnet test MedicineInventory.Tests/MedicineInventory.Tests.csproj
```

Covers `MedicineService`/`SaleService` (caching, cache invalidation, not-found handling, Kafka event publishing, medicine-name enrichment) and `MedicinesController`/`SalesController` (model-state validation, status codes, search filtering).

**React** (`MedicineInventory.Web`, Vitest + Testing Library):

```bash
cd MedicineInventory.Web
npm test          # single run
npm run test:watch
```

Covers the `api/` fetch wrappers and the Medicines/Sales pages (loading/empty/error states, client-side validation, success-banner navigation, server-error surfacing).

## Known limitations

- **AutoMapper licensing**: the app uses AutoMapper 15.x, which prints a "Lucky Penny Software" license warning at startup. Free for development/testing; a paid license is required for production use.
- **Kafka is a hard dependency for sales**: with no broker reachable, `POST /api/sales` hangs (librdkafka's default `message.timeout.ms` is 5 minutes) rather than failing fast.
- **Medicine deletes/updates are not undoable** — the JSON-file repositories have no soft-delete or audit trail.
- **No end-to-end/CI test wiring yet** — `MedicineInventory.Tests` and the Vitest suite both run locally but aren't hooked into a CI pipeline in this repo.
