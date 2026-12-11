# Parking Garage

A parking garage API with a web UI. It records cars entering and leaving the
garage and calculates the parking fee. Built with ASP.NET Core (.NET 10),
EF Core and PostgreSQL; the UI is React + TypeScript.

[![CI](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml/badge.svg)](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml)

## Quick start

Only Docker is required.

```bash
docker compose up --build
```

- UI: http://localhost:8080
- Swagger: http://localhost:8080/swagger

This starts PostgreSQL and the API. The API image also contains the built
frontend, and the database schema is created on startup.

## Running the tests

```bash
dotnet test
```

Requires the .NET 10 SDK (version pinned in `global.json`). Docker must be
running, because the service tests use real PostgreSQL via Testcontainers.

## Local development

Requires the .NET 10 SDK, Node.js (CI uses 24) and Docker for the database.

1. Start only the database. It is exposed on port 54320, to avoid clashing
   with a local Postgres:

   ```bash
   docker compose up -d db
   ```

2. Run the API. It listens on http://localhost:5258 (Swagger at `/swagger`)
   and connects to the database on port 54320:

   ```bash
   dotnet run --project src/ParkingGarage.Api
   ```

3. Run the frontend. Open the URL that Vite prints; Vite proxies `/entries`,
   `/exits` and `/status` to the API:

   ```bash
   cd web
   npm install
   npm run dev
   ```

With `dotnet run` the API does not serve the UI; that only happens in the
Docker image.

## Configuration

Settings can be set as environment variables (as `docker-compose.yml` does)
or in `appsettings.json`.

| Environment variable         | Setting                     | Default                              |
|------------------------------|-----------------------------|--------------------------------------|
| `Garage__Capacity`           | `Garage:Capacity`           | `50`. Must be at least 1.            |
| `ConnectionStrings__Default` | `ConnectionStrings:Default` | Set in `docker-compose.yml` (Docker) and `appsettings.Development.json` (local). |

## API

| Endpoint        | What it does                              | Status codes                                                                 |
|-----------------|-------------------------------------------|------------------------------------------------------------------------------|
| `POST /entries` | Records a car entering.                   | `201` entered, `400` invalid plate, `409` garage full or plate already inside |
| `POST /exits`   | Records a car leaving and returns the fee. | `200` exited, `400` invalid plate, `404` car is not inside                   |
| `GET /status`   | Capacity, free spaces and the cars inside. | `200`                                                                        |

Errors are returned as ProblemDetails (`application/problem+json`).
Plates are normalized: `m-ab 123` is stored and returned as `M AB 123`.

Enter:

```bash
curl -X POST http://localhost:8080/entries -H "Content-Type: application/json" -d '{"licensePlate":"M-AB 123"}'
```

```json
{ "licensePlate": "M AB 123", "enteredAt": "2026-12-11T08:00:00+00:00" }
```

Exit:

```bash
curl -X POST http://localhost:8080/exits -H "Content-Type: application/json" -d '{"licensePlate":"M-AB 123"}'
```

```json
{
  "licensePlate": "M AB 123",
  "enteredAt": "2026-12-11T08:00:00+00:00",
  "exitedAt": "2026-12-11T09:25:00+00:00",
  "duration": "01:25:00",
  "fee": 2
}
```

Status:

```bash
curl http://localhost:8080/status
```

```json
{
  "capacity": 50,
  "freeSpaces": 49,
  "carsInside": [
    { "licensePlate": "M AB 123", "enteredAt": "2026-12-11T08:00:00+00:00" }
  ]
}
```

An error, here a second exit of the same car (`404`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "The car with plate 'M AB 123' is not inside.",
  "traceId": "00-..."
}
```

## Fee rules

- The first 30 minutes are free.
- After that, €2 per started hour. Hours are counted from minute 30.
- At most €15 per 24 hours. The 24-hour blocks are measured from entry.

| Duration | Fee |
|----------|-----|
| 0:30:00  | €0  |
| 1:30:01  | €4  |
| 25:00:00 | €17 |

The reasoning behind these rules and the other design decisions is in
[DECISIONS.md](DECISIONS.md).

## Project structure

```
src/ParkingGarage.Api/     The API
  Domain/                  Fee calculation, license plate and country code rules
  Data/                    EF Core entity, DbContext and migrations
  Services/                Entry, exit and status rules
  Endpoints/               HTTP endpoints and request/response records
tests/ParkingGarage.Tests/ xUnit tests; service tests run against PostgreSQL
web/                       React + TypeScript + Vite frontend (Tailwind CSS)
.github/workflows/ci.yml   Builds and tests the API, builds the frontend
docker-compose.yml         API and PostgreSQL
```
