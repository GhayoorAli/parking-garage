# Parking Garage

A parking garage API with a web UI. It records cars entering and leaving a
garage, enforces the garage rules (capacity, no duplicate plates) and
calculates the parking fee when a car leaves.

[![CI](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml/badge.svg)](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml)

## Contents

- [Quick start](#quick-start)
- [What is inside](#what-is-inside)
- [The rules](#the-rules)
- [API](#api)
- [Running the tests](#running-the-tests)
- [Local development](#local-development)
- [Configuration](#configuration)
- [Project structure](#project-structure)
- [Troubleshooting](#troubleshooting)

## Quick start

Only Docker is required.

```bash
docker compose up --build
```

Then open:

- UI: http://localhost:8080
- Swagger (try the API in the browser): http://localhost:8080/swagger

What this command does:

1. Builds the frontend and the API into one Docker image.
2. Starts PostgreSQL and waits until it is ready.
3. Starts the API, which creates the database tables on startup and serves
   the UI.

To stop: press `Ctrl+C`, then

```bash
docker compose down
```

The parked cars are kept in a Docker volume. To delete them as well:

```bash
docker compose down -v
```

## What is inside

| Part     | Technology                                             | Where                         |
|----------|--------------------------------------------------------|-------------------------------|
| API      | ASP.NET Core minimal API on .NET 10                    | `src/ParkingGarage.Api`       |
| Database | PostgreSQL 17, accessed with EF Core (Npgsql)          | `docker-compose.yml`          |
| Web UI   | React, TypeScript, Vite, Tailwind CSS                  | `web`                         |
| Tests    | xUnit; service tests on real PostgreSQL (Testcontainers) | `tests/ParkingGarage.Tests` |
| CI       | GitHub Actions: build, test, frontend build            | `.github/workflows/ci.yml`    |

The web UI is one page:

- **Occupancy:** free spaces and capacity, with a bar that turns from green
  to amber to red as the garage fills up.
- **Check a car in:** a number-plate style input and an Enter button.
- **Cars inside:** every car with its entry time and a live "parked for"
  timer, a search box, and an Exit button per car.
- **Result:** a confirmation after entering, a receipt with duration and fee
  after leaving, or the error message from the API.
- The status refreshes after every action and every 15 seconds. Light and
  dark mode follow the system setting.

## The rules

### Entering and leaving

- A car cannot enter when the garage is full.
- A car cannot enter when the same plate is already inside.
- A car cannot leave when it is not inside.
- The capacity comes from configuration (default 50).
- These rules also hold when many requests arrive at the same moment: each
  entry and exit runs in a database transaction that takes a garage-wide
  lock, and a unique index prevents two active stays with the same plate.

### Fee

- The first 30 minutes are free.
- After that, €2 per started hour. Hours are counted from minute 30, not
  from entry.
- At most €15 per 24 hours. The 24-hour blocks are measured from entry, not
  by calendar day.
- Times are recorded in whole seconds, in UTC.

How the fee is calculated:

1. A stay of up to and including 30 minutes costs €0.
2. The stay is split into full 24-hour blocks and a remainder. Every full
   block costs €15.
3. The remainder costs €2 per started hour, at most €15. In the first
   24 hours the free 30 minutes are taken off first; in later blocks they
   do not apply again.
4. Fee = full blocks × €15 + remainder fee.

| Duration | Calculation                           | Fee |
|----------|---------------------------------------|-----|
| 0:30:00  | exactly 30 minutes, free              | €0  |
| 0:30:01  | 1 second after the free time, 1 started hour | €2 |
| 1:30:00  | 60 minutes after the free time, 1 hour | €2 |
| 1:30:01  | 2 started hours                       | €4  |
| 7:30:00  | 7 hours                               | €14 |
| 7:30:01  | 8 hours = €16, capped                 | €15 |
| 24:00:00 | 1 full block                          | €15 |
| 25:00:00 | €15 + 1 hour                          | €17 |
| 48:00:00 | 2 full blocks                         | €30 |

Fees are calculated per stay. A car that leaves and enters again starts a
new stay with a new free period.

### License plates

- A plate is taken as written. Upper or lower case and the kind of separator
  (space, dash, dot, slash) do not matter: `m-ab123` and `M AB 123` are the
  same plate.
- Plates are stored and returned in one form: uppercase groups joined by a
  single space (`M AB 123`).
- The gaps are part of the plate: `M AB 123`, `MA B 123` and `MAB 123` are
  three different plates. A plate must be sent with its gaps as printed.
- Allowed: Latin letters (including Ä, Ö, Ü and other accented letters) and
  digits, 1 to 10 characters in total. Anything else is rejected with `400`.

The reasoning behind these rules and the other design decisions is in
[DECISIONS.md](DECISIONS.md).

## API

| Endpoint        | What it does                               | Status codes                                                                  |
|-----------------|--------------------------------------------|-------------------------------------------------------------------------------|
| `POST /entries` | Records a car entering.                    | `201` entered, `400` invalid plate, `409` garage full or plate already inside |
| `POST /exits`   | Records a car leaving and returns the fee. | `200` exited, `400` invalid plate, `404` car is not inside                    |
| `GET /status`   | Capacity, free spaces and the cars inside. | `200`                                                                         |

Both `POST` endpoints take the same body: `{ "licensePlate": "M-AB 123" }`.
Errors are returned as ProblemDetails (`application/problem+json`): `title`
names the rule that failed (`Invalid license plate`, `Garage full`,
`Already inside`, `Car not found`) and `detail` is the full sentence.

**Enter a car**

```bash
curl -X POST http://localhost:8080/entries -H "Content-Type: application/json" -d '{"licensePlate":"M-AB 123"}'
```

```json
{ "licensePlate": "M AB 123", "enteredAt": "2026-12-11T08:00:00+00:00" }
```

**Exit a car**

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

`duration` is `hh:mm:ss`; stays of a day or longer are `d.hh:mm:ss`
(`1.01:00:00` is 1 day 1 hour). `fee` is in euros.

**Get the status**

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

**An error**, here an exit of a car that is not inside (`404`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Car not found",
  "status": 404,
  "detail": "The car with plate 'M AB 123' is not inside.",
  "traceId": "00-..."
}
```

## Running the tests

Requirements: the .NET 10 SDK (version pinned in `global.json`) and Docker
running.

```bash
dotnet test
```

Docker is needed because the service tests run against real PostgreSQL,
started automatically by Testcontainers. Nothing has to be set up by hand.

| Test file                | What it covers                                        |
|--------------------------|-------------------------------------------------------|
| `FeeCalculatorTests.cs`  | The fee for every row of the fee examples             |
| `LicensePlateTests.cs`   | Which plates are valid and how they are normalized    |
| `GarageServiceTests.cs`  | Entry, exit and status rules against PostgreSQL       |

## Local development

Use this to work on the code with fast reloads. Requirements: the .NET 10
SDK, Node.js (CI uses version 24) and Docker for the database.

**1. Start only the database**

```bash
docker compose up -d db
```

It is exposed on port 54320, to avoid clashing with a local Postgres.

**2. Run the API**

```bash
dotnet run --project src/ParkingGarage.Api
```

It listens on http://localhost:5258 and creates the database tables on
startup. Swagger is at http://localhost:5258/swagger.

**3. Run the frontend** (in a second terminal)

```bash
cd web
npm install
npm run dev
```

Open the URL that Vite prints. Vite forwards `/entries`, `/exits` and
`/status` to the API, so both must be running.

Note: with `dotnet run` the API does not serve the UI. That only happens in
the Docker image, where the built frontend is copied into the API.

Other frontend commands, run in `web/`:

| Command         | What it does                          |
|-----------------|---------------------------------------|
| `npm run build` | Type-checks and builds the frontend   |
| `npm run lint`  | Runs the linter                       |

## Configuration

| Setting                     | Where it is set                              | Value |
|-----------------------------|----------------------------------------------|-------|
| `Garage:Capacity`           | `src/ParkingGarage.Api/appsettings.json`     | Number of parking spaces, `50`. Must be at least 1, otherwise the app does not start. |
| `ConnectionStrings:Default` | `docker-compose.yml` for Docker, `appsettings.Development.json` for local development | PostgreSQL connection string. |

The capacity is set in one place only. To change it, edit `Garage:Capacity`
in `appsettings.json`; it then applies to `dotnet run` and to Docker alike.
For Docker, rebuild the image so it picks up the file:

```bash
docker compose up --build
```

Any setting can still be overridden without editing files by an environment
variable, for example `Garage__Capacity=100`.

## Project structure

```
src/ParkingGarage.Api/       The API
  Domain/                    Pure logic: fee calculation and license plate rules
  Data/                      EF Core entity, DbContext and migrations
  Services/                  GarageService: entry, exit and status rules
  Endpoints/                 HTTP endpoints, request and response records
  Program.cs                 Startup: configuration, database, Swagger, static files
  Dockerfile                 Builds the frontend and the API into one image
tests/ParkingGarage.Tests/   xUnit tests
web/                         Frontend
  src/api.ts                 All calls to the API
  src/components/            The UI components
  src/format.ts              Date, duration and euro formatting
.github/workflows/ci.yml     CI pipeline
docker-compose.yml           API and PostgreSQL
```

A request flows like this: endpoint → `GarageService` → database and
`FeeCalculator`. The endpoints only translate between HTTP and the service;
the rules live in `Services` and `Domain`.

## Troubleshooting

- **"port is already allocated" on `docker compose up`:** another program
  uses port 8080 or 54320. Change the left number of the port mapping in
  `docker-compose.yml` (for example `"8081:8080"`) and use that port in the
  browser. If you change 54320, change the port in
  `src/ParkingGarage.Api/appsettings.Development.json` as well.
- **`dotnet test` fails immediately with a Docker error:** Docker is not
  running. Start it and run the tests again.
- **`dotnet run` fails with a database connection error:** the database is
  not running. Start it with `docker compose up -d db`.
