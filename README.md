# MedicineInventory

A Clean Architecture ASP.NET Core solution for tracking medicine stock and sales: a Web API with an event-driven sales pipeline backed by Kafka, plus an MVC front end that consumes it.

## Architecture

Five projects. The API-side four follow Clean Architecture, dependencies flowing inward; the MVC app is a separate front end that talks to the API purely over HTTP.

```
MedicineInventory            (Web API — controllers, Program.cs, exception handler)
  -> MedicineInventory.Application   (services, DTOs, AutoMapper profile)
  -> MedicineInventory.Infrastructure (repositories, Kafka producer/consumers)
       -> MedicineInventory.Domain    (entities, repository/producer interfaces, exceptions)
  -> MedicineInventory.Infrastructure

MedicineInventory.MVC        (Razor MVC front end — calls the API over HTTP, no direct project reference)
```

| Project | Contents |
|---|---|
| `MedicineInventory.Domain` | `Medicine`, `Sales`, `SaleCreatedEvent` entities; `IMedicineRepository`, `ISaleRepository`, `IKafkaProducer` interfaces; `AppException` and subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) |
| `MedicineInventory.Application` | `IMedicineService`/`MedicineService`, `ISaleService`/`SaleService`, DTOs (`MedicineDto`, `SaleDto`), AutoMapper `MappingProfile` |
| `MedicineInventory.Infrastructure` | `MedicineRepository`/`SaleRepository` (JSON file persistence), `KafkaProducer`, `InventoryConsumer`/`SalesConsumer` (background services) |
| `MedicineInventory` | `MedicinesController`, `SalesController`, `GlobalExceptionHandler`, `Program.cs` |
| `MedicineInventory.MVC` | `MedicinesController`, `SalesController` (both AJAX-aware via `AjaxAwareController`), `ApiService` (typed `HttpClient` wrapper around the API), Razor views |

Targets **.NET 10**.

## Prerequisites

- .NET 10 SDK (only needed if running outside Docker)
- Docker Desktop — runs Kafka, and optionally the API and MVC app too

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
| `mvc` | `medicine-inventory-mvc` | http://localhost:5237 |

`api` waits for Kafka's healthcheck before starting; `mvc` waits for `api`. The API's `App_Data` folder (its JSON data files) is persisted in the `api-data` named volume, so data survives `docker compose down` (but not `docker compose down -v`).

Stop everything with `docker compose down`.

### Option B: run locally with `dotnet run`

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

**3. Run the MVC app:**

```bash
dotnet run --project MedicineInventory.MVC/MedicineInventory.MVC.csproj
```

Listens on `http://localhost:5237` and calls the API at the URL in `ApiSettings:BaseUrl` (defaults to `http://localhost:5296/`).

## Configuration

`MedicineInventory/appsettings.json`:

```json
{
  "Kafka": { "BootstrapServers": "localhost:9092" }
}
```

`MedicineInventory.MVC/appsettings.json`:

```json
{
  "ApiSettings": { "BaseUrl": "http://localhost:5296/" }
}
```

In Docker Compose, both are overridden via environment variables (`Kafka__BootstrapServers=kafka:29092`, `ApiSettings__BaseUrl=http://api:8080/`) to use the containers' internal network names instead of `localhost`.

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

## MVC front end

`MedicineInventory.MVC` is a Razor MVC app, not a single project reference away from the API — it only talks to it over HTTP via `ApiService` (a typed `HttpClient`).

### Pages

- **Medicines** (`/`) — list, with:
  - Red row highlight for medicines expiring within 30 days, yellow for stock below 10 (red takes priority when both apply).
  - A search box (`?searchTerm=`) that calls `GET /api/medicines/search`.
  - Add / Edit / Delete (with a confirmation page).
- **Sales** (`/Sales`) — list (showing the resolved medicine name) and a Record Sale form with a medicine dropdown.

### Navigation model: PJAX, not a true SPA

Clicking links or submitting forms doesn't cause full page reloads — `wwwroot/js/spa.js` intercepts same-origin navigation, fetches the target with an `X-Requested-With: fetch` header, and swaps the response into `#app-content` in `_Layout.cshtml`, using `history.pushState`/`popstate` to keep the URL bar and back/forward buttons working.

This is **PJAX** (pushState + AJAX over server-rendered HTML), not a client-side-framework SPA: `MedicinesController`/`SalesController` (via the shared `AjaxAwareController` base class) still render everything server-side with Razor. When a request carries the AJAX header, the same `.cshtml` view is rendered as a `PartialView` (no layout) instead of a full `View`, with the page title sent back via an `X-Page-Title` header for the client to apply to `document.title`. POST successes signal the client via an `X-Redirect-To` header instead of a real HTTP redirect, so the client can fetch the target itself and manage history. Direct URL navigation and page refreshes still render full pages — no JavaScript is required for the app to function, only for the smoother navigation.

## Error handling

`GlobalExceptionHandler` (registered via `AddExceptionHandler`/`AddProblemDetails`/`UseExceptionHandler` in `Program.cs`) maps unhandled exceptions to RFC 7807 `ProblemDetails` responses:

- `AppException` subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) map to their declared HTTP status.
- `ArgumentException`/`ArgumentNullException` → 400, `UnauthorizedAccessException` → 401, anything else → 500.
- In `Development`, `exception.Message` is included in the response; otherwise only `AppException` messages are exposed.

`GetById` endpoints instead return ASP.NET Core's built-in `NotFound()` (a plainer 404 shape) rather than throwing — a deliberate difference between read paths and mutating paths (`Update`/`Delete` throw `NotFoundException`).

DTO validation (`[Required]`, `[Range]`, `[StringLength]`) is enforced automatically by `[ApiController]`'s model binding — invalid requests get a 400 with per-field messages before reaching the controller action. Note that the MVC-side `MedicineViewModel`/`SaleViewModel` don't mirror these attributes, so invalid input can pass MVC's own validation and only fail once it reaches the API, surfacing as a generic "Failed to add medicine"/"Failed to record sale" error rather than a field-specific one.

## Known limitations

- **AutoMapper licensing**: the app uses AutoMapper 15.x, which prints a "Lucky Penny Software" license warning at startup. Free for development/testing; a paid license is required for production use.
- **Kafka is a hard dependency for sales**: with no broker reachable, `POST /api/sales` hangs (librdkafka's default `message.timeout.ms` is 5 minutes) rather than failing fast.
- **Medicine deletes/updates are not undoable** — the JSON-file repositories have no soft-delete or audit trail.
- **`Views/Home`** (`Index.cshtml`, `Privacy.cshtml`) still exist in the MVC project but there's no `HomeController` — they're unreachable leftovers from the default project template.
- **MVC-side validation is not a mirror of the API's DTO validation** — see the note under Error handling above.
