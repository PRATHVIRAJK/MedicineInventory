# MedicineInventory

A Clean Architecture ASP.NET Core Web API for tracking medicine stock and sales, with an event-driven sales pipeline backed by Kafka.

## Architecture

Four projects, dependencies flowing inward:

```
MedicineInventory            (Web API — controllers, Program.cs, exception handler)
  -> MedicineInventory.Application   (services, DTOs, AutoMapper profile)
  -> MedicineInventory.Infrastructure (repositories, Kafka producer/consumers)
       -> MedicineInventory.Domain    (entities, repository/producer interfaces, exceptions)
  -> MedicineInventory.Infrastructure
```

| Project | Contents |
|---|---|
| `MedicineInventory.Domain` | `Medicine`, `Sales`, `SaleCreatedEvent` entities; `IMedicineRepository`, `ISaleRepository`, `IKafkaProducer` interfaces; `AppException` and subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) |
| `MedicineInventory.Application` | `IMedicineService`/`MedicineService`, `ISaleService`/`SaleService`, DTOs (`MedicineDto`, `SaleDto`), AutoMapper `MappingProfile` |
| `MedicineInventory.Infrastructure` | `MedicineRepository`/`SaleRepository` (JSON file persistence), `KafkaProducer`, `InventoryConsumer`/`SalesConsumer` (background services) |
| `MedicineInventory` | `MedicinesController`, `SalesController`, `GlobalExceptionHandler`, `Program.cs` |

Targets **.NET 10**.

## Prerequisites

- .NET 10 SDK
- Docker Desktop (for the Kafka broker the sales flow depends on)

## Running it

**1. Start Kafka** (single-node broker, KRaft mode, no Zookeeper):

```bash
docker compose up -d
```

Waits until healthy:

```bash
docker inspect --format='{{.State.Health.Status}}' medicine-inventory-kafka
```

Stop it later with `docker compose down` (add `-v` to also wipe its data).

**2. Run the API:**

```bash
dotnet run --project MedicineInventory/MedicineInventory.csproj
```

Listens on `http://localhost:5296` (see `MedicineInventory/Properties/launchSettings.json`). Swagger UI is available at `/swagger` in the `Development` environment.

## Configuration

`MedicineInventory/appsettings.json`:

```json
{
  "Kafka": { "BootstrapServers": "localhost:9092" }
}
```

## Persistence

Medicines and sales are stored as JSON files under `MedicineInventory/App_Data/` (`medicines.json`, `sales.json`), resolved at runtime via `IHostEnvironment.ContentRootPath` so the data survives `dotnet clean`/rebuilds. The `App_Data` folder name and file names are centralized in `MedicineInventory.Infrastructure/Persistence/DataFile.cs` and `AppDataPathProvider.cs` — no hardcoded path strings in the repositories themselves.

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
| GET | `/api/sales` | List all recorded sales |
| GET | `/api/sales/{id}` | Get one sale (404 if missing) |
| POST | `/api/sales` | Record a sale (publishes to Kafka — see below) |

`SaleDto`:

```json
{
  "medicineId": "int, >= 1",
  "quantitySold": "int, >= 1",
  "unitPrice": "decimal, 0.01..79228162514264337593543950335",
  "totalAmount": "decimal, server-computed",
  "saleDate": "date, defaults to UTC now if omitted"
}
```

**Sales are event-driven, not written synchronously.** `POST /api/sales` maps the request to a `SaleCreatedEvent` and publishes it to the `sales-created` Kafka topic; it does not write to `sales.json` directly. Two independent consumer groups subscribe to that topic:

- `SalesConsumer` (`sales-group`) — persists the sale to `sales.json`, computing `TotalAmount`.
- `InventoryConsumer` (`inventory-group`) — decrements the matching medicine's `Quantity` in `medicines.json` (no-ops with a logged warning if the medicine is missing or stock is insufficient).

Because of this, a sale is **eventually consistent**: it won't appear in `GET /api/sales`, and stock won't drop, until the consumers process the message — normally milliseconds later, but it depends on a reachable Kafka broker. **A local broker must be running** (`docker compose up -d`) or `POST /api/sales` will hang until the producer's message timeout elapses.

The `201 Created` response from `POST /api/sales` echoes the *submitted* DTO, not the computed values — expect `totalAmount: 0` and a default `saleDate` in that response even though the values persisted by the consumers are correct. Use `GET /api/sales` to see the real record.

## Error handling

`GlobalExceptionHandler` (registered via `AddExceptionHandler`/`AddProblemDetails`/`UseExceptionHandler` in `Program.cs`) maps unhandled exceptions to RFC 7807 `ProblemDetails` responses:

- `AppException` subclasses (`NotFoundException`, `BadRequestException`, `ConflictException`, `ValidationException`) map to their declared HTTP status.
- `ArgumentException`/`ArgumentNullException` → 400, `UnauthorizedAccessException` → 401, anything else → 500.
- In `Development`, `exception.Message` is included in the response; otherwise only `AppException` messages are exposed.

`GetById` endpoints instead return ASP.NET Core's built-in `NotFound()` (a plainer 404 shape) rather than throwing — a deliberate difference between read paths and mutating paths (`Update`/`Delete` throw `NotFoundException`).

DTO validation (`[Required]`, `[Range]`, `[StringLength]`) is enforced automatically by `[ApiController]`'s model binding — invalid requests get a 400 with per-field messages before reaching the controller action.

## Known limitations

- **AutoMapper licensing**: the app uses AutoMapper 15.x, which prints a "Lucky Penny Software" license warning at startup. Free for development/testing; a paid license is required for production use.
- **Kafka is a hard dependency for sales**: with no broker reachable, `POST /api/sales` hangs (librdkafka's default `message.timeout.ms` is 5 minutes) rather than failing fast.
- **Medicine deletes/updates are not undoable** — the JSON-file repositories have no soft-delete or audit trail.
