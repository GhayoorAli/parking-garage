# Parking Garage

[![CI](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml/badge.svg)](https://github.com/GhayoorAli/parking-garage/actions/workflows/ci.yml)

A parking garage API with a web UI. It does three things:

- **Records a car entering**, unless the garage is full or the same plate is
  already inside.
- **Records a car leaving** and returns how long it was parked and what it
  costs: 30 minutes free, then €2 per started hour, at most €15 per 24 hours.
- **Shows the status:** capacity, free spaces and the cars inside.

It is built with C# on .NET 10 (ASP.NET Core), PostgreSQL with EF Core, and
a React web UI. One command, `docker compose up --build`, starts everything.

![The web UI: occupancy, the check-in form and the list of cars inside](docs/screenshot.png)

The design decisions, what I would improve with more time, and how AI was
used are in [DECISIONS.md](DECISIONS.md).

## Contents

- [Prerequisites](#prerequisites)
- [Quick start](#quick-start)
- [What is inside](#what-is-inside)
- [How it works](#how-it-works)
- [The rules](#the-rules)
- [API](#api)
- [Running the tests](#running-the-tests)
- [Continuous integration](#continuous-integration)
- [Local development](#local-development)
- [Configuration](#configuration)
- [Project structure](#project-structure)
- [Known limitations](#known-limitations)
- [Troubleshooting](#troubleshooting)

## Prerequisites

What you need depends on what you want to do. To run the app, Docker and Git
are enough; .NET and Node.js are not needed on your machine, because the app
is built inside Docker.

| Tool | Version | Run the app | Run the tests | Local development |
|------|---------|:-----------:|:-------------:|:-----------------:|
| [Git](https://git-scm.com/downloads) | any recent | yes | yes | yes |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/), or Docker Engine with the Compose plugin | Compose v2 (the `docker compose` command) | yes | yes | yes |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0 (any 10.0 version) | no | yes | yes |
| [Node.js](https://nodejs.org/) with npm | 24 recommended; at least 20.19 or 22.12 | no | no | yes |

Also needed:

- Docker must be running before you start, with Linux containers (the
  default in Docker Desktop).
- Ports 8080 (app) and 54320 (database) must be free. See
  [Troubleshooting](#troubleshooting) if one is taken.
- An internet connection for the first build, to download the Docker images
  and packages.

Check what is installed:

```bash
docker --version
```

```bash
docker compose version
```

```bash
dotnet --version
```

```bash
node --version
```

Developed and tested with Docker 29.8, Docker Compose 5.5, .NET SDK 10.0.405
and Node.js 24.21 on macOS.

## Quick start

You need Docker and Git from the [prerequisites](#prerequisites). Make sure
Docker is running.

**1. Get the code**

```bash
git clone https://github.com/GhayoorAli/parking-garage.git
```

```bash
cd parking-garage
```

**2. Start everything**

```bash
docker compose up --build
```

The first run downloads images and builds the app, which takes a few
minutes. The terminal stays busy and shows the logs; the app is ready when
you see:

```
Now listening on: http://[::]:8080
Application started. Press Ctrl+C to shut down.
```

`http://[::]:8080` is a log line from inside the container, not the address
to open; use the `localhost` addresses below.

**3. Open it in the browser**

- UI: http://localhost:8080 (shows "50 / 50 spaces free" on a new database)
- Swagger (try the API in the browser): http://localhost:8080/swagger

What the command does:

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

## How it works

### The parts

```
Browser (React UI)
      |  HTTP + JSON
      v
API (ASP.NET Core)
  Endpoints       translate HTTP to and from the service
  GarageService   the entry, exit and status rules
  Domain          FeeCalculator and LicensePlate: pure logic, no database
      |  EF Core
      v
PostgreSQL        one table: ParkingSessions
```

With Docker there are two containers: `db` (PostgreSQL) and `api`. The `api`
container serves both the API and the built web UI on port 8080, so there is
no separate frontend container.

### What happens when a car enters (`POST /entries`)

1. The plate is checked and brought into one form (`m-ab123` becomes
   `M AB 123`). An invalid plate is answered with `400`.
2. A database transaction starts and takes the garage lock, so only one
   entry or exit runs at a time.
3. If the plate is already inside: `409` "Already inside".
4. If the number of cars inside has reached the capacity: `409` "Garage full".
5. Otherwise a new row is saved with the plate and the entry time: `201`.

### What happens when a car leaves (`POST /exits`)

1. The plate is checked and normalized in the same way.
2. A transaction starts and takes the garage lock.
3. If no car with this plate is inside: `404` "Car not found".
4. Otherwise the exit time is recorded, the fee is calculated from the
   duration and both are saved on the row: `200` with duration and fee.

### What the status shows (`GET /status`)

It reads the cars that have no exit time, oldest entry first, and returns the
capacity, the free spaces (capacity minus cars inside, never below zero) and
the list of cars. It takes no lock.

### The database

One table, `ParkingSessions`, with one row per stay:

| Column      | Meaning                                              |
|-------------|------------------------------------------------------|
| `Id`        | Row number                                           |
| `Plate`     | The normalized plate, for example `M AB 123`         |
| `EnteredAt` | Entry time (UTC, whole seconds)                      |
| `ExitedAt`  | Exit time; empty while the car is inside             |
| `Fee`       | Fee in euros; empty while the car is inside          |

A car is "inside" when its row has no exit time. Rows are never deleted, so
the table is also the history of all stays. The tables are created by EF Core
migrations, which the API applies on startup.

### Requests at the same moment

Two protections keep the rules true when many requests arrive together:

- **A garage-wide lock.** Each entry and exit runs in a transaction that
  takes a PostgreSQL advisory lock. The check ("is there space?") and the
  save cannot interleave with another request, so the garage cannot be
  overfilled. The lock lives in the database, so it also works with more
  than one API instance.
- **A unique index** on the plate for rows without an exit time. The database
  itself refuses a second active stay for the same plate.

### Time and money

- Times are UTC and are cut to whole seconds when they are recorded.
- The code never reads the clock directly; it uses an injected
  `TimeProvider`, which lets the tests control time.
- Money is `decimal`. The fee amounts (30 minutes, €2, €15) are three named
  constants in `FeeCalculator.cs`.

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
- A change from letters to digits (or back) also starts a new group, so
  `AB123` and `AB 123` are the same plate.
- Allowed: Latin letters (including Ä, Ö, Ü and other accented letters) and
  digits, 1 to 10 characters in total. Anything else is rejected with `400`.
- Cyrillic and Greek letters that look like Latin ones (used on Bulgarian
  and Greek plates, for example) count as the Latin letter.

The reasoning behind these rules and the other design decisions is in
[DECISIONS.md](DECISIONS.md).

## API

| Endpoint        | What it does                               | Status codes                                                                  |
|-----------------|--------------------------------------------|-------------------------------------------------------------------------------|
| `POST /entries` | Records a car entering.                    | `201` entered, `400` invalid plate, `409` garage full or plate already inside |
| `POST /exits`   | Records a car leaving and returns the fee. | `200` exited, `400` invalid plate, `404` car is not inside                    |
| `GET /status`   | Capacity, free spaces and the cars inside. | `200`                                                                         |

The easiest way to try the API is Swagger at http://localhost:8080/swagger.
The `curl` examples below are written for macOS, Linux and Git Bash; in
Windows PowerShell or cmd the quoting differs, so use Swagger there.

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

Requirements: the .NET 10 SDK and Docker running (see
[Prerequisites](#prerequisites)). Run this in the repository root:

```bash
dotnet test
```

Expected result: a line starting with `Passed!` and `Failed: 0`. The first
run takes longer because it downloads the PostgreSQL image.

Docker is needed because the service tests run against real PostgreSQL,
started automatically by Testcontainers. Nothing has to be set up by hand.

| Test file                | What it covers                                        |
|--------------------------|-------------------------------------------------------|
| `FeeCalculatorTests.cs`  | The fee for each example duration, including the boundaries (30:00 and 30:01, the cap, 24 hours, several days) |
| `LicensePlateTests.cs`   | Which plates are valid, how they are normalized, and which spellings count as the same plate |
| `GarageServiceTests.cs`  | The entry, exit and status rules against PostgreSQL, including many entries at the same moment (the garage is not overfilled; the same plate gets in only once) |

How the tests are set up:

- The service tests use a real PostgreSQL container, one per test run, and a
  fresh database per test created with the real migrations. This way the
  lock and the unique index are really exercised.
- Time is controlled with a fake clock, so no test waits or depends on the
  current time.
- The fee and plate tests are pure unit tests and need no database.

## Continuous integration

GitHub Actions runs on every push and pull request
(`.github/workflows/ci.yml`):

1. Restores and builds the .NET solution.
2. Runs all tests (the runner provides Docker for the PostgreSQL container).
3. Installs the frontend packages and builds the frontend, which also
   type-checks it.

The badge at the top of this page shows the result of the latest run.

## Local development

Use this to work on the code with fast reloads. Requirements: the .NET 10
SDK, Node.js and Docker for the database (see
[Prerequisites](#prerequisites)). You need
two terminals, both starting in the repository root.

**1. Start only the database**

```bash
docker compose up -d db
```

It is exposed on port 54320, to avoid clashing with a local Postgres.

**2. Run the API**

```bash
dotnet run --project src/ParkingGarage.Api
```

It is ready when it prints `Now listening on: http://localhost:5258`. It
creates the database tables on startup. Swagger is at
http://localhost:5258/swagger.

**3. Run the frontend** (in a second terminal)

```bash
cd web
npm install
npm run dev
```

Open the URL that Vite prints, normally http://localhost:5173. Vite forwards
`/entries`, `/exits` and `/status` to the API, so both must be running.

Note: with `dotnet run` the API does not serve the UI. That only happens in
the Docker image, where the built frontend is copied into the API.

Other frontend commands, run in `web/`:

| Command         | What it does                          |
|-----------------|---------------------------------------|
| `npm run build` | Type-checks and builds the frontend   |
| `npm run lint`  | Runs the linter                       |

**Look into the database**

While the database container is running, this lists all stays:

```bash
docker compose exec db psql -U postgres -d parking -c 'SELECT * FROM "ParkingSessions" ORDER BY "Id";'
```

A database tool can connect with host `localhost`, port `54320`, database
`parking`, user `postgres`, password `postgres`. These are local demo
credentials only.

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
  Domain/                    Pure logic, no database and no HTTP
    FeeCalculator.cs           The fee for a duration
    LicensePlate.cs            Plate validation and normalization
  Data/                      ParkingSession entity, ParkingDbContext, migrations
  Services/                  GarageService: entry, exit and status rules
  Endpoints/                 HTTP endpoints, request and response records
  Program.cs                 Startup: configuration, database, Swagger, static files
  appsettings.json           Settings, including the garage capacity
  Dockerfile                 Builds the frontend and the API into one image
tests/ParkingGarage.Tests/   xUnit tests, one file per class with rules
web/                         Frontend
  src/App.tsx                The page: loads the status, handles enter and exit
  src/api.ts                 All calls to the API
  src/components/            Occupancy, check-in form, result, cars inside
  src/format.ts              Date, duration and euro formatting
docs/screenshot.png          The picture at the top of this page
.github/workflows/ci.yml     CI pipeline
docker-compose.yml           API and PostgreSQL
global.json                  Selects the .NET 10 SDK
DECISIONS.md                 Design decisions and how AI was used
```

A request flows like this: endpoint → `GarageService` → database and
`FeeCalculator`. The endpoints only translate between HTTP and the service;
the rules live in `Services` and `Domain`.

## Known limitations

These are deliberate limits of the current scope:

- **Fees are per stay.** A car that leaves and enters again gets a new free
  period and a new daily cap.
- **Gaps in a plate must be typed as printed.** `MAB 123` does not match
  `M AB 123`; the system never guesses where a gap belongs.
- **Reading errors are not corrected.** `O` and `0`, or `I` and `1`, are
  different characters.
- **The country is not part of a plate.** The same text from two countries
  counts as the same car.
- **One garage.** Entries and exits run one at a time, which is fine for one
  garage and the first thing to revisit at a larger scale.
- **No login.** Anyone who can reach the API can enter and exit cars.
- **The capacity is read at startup.** Changing it needs a restart.

## Troubleshooting

- **"port is already allocated" on `docker compose up`:** another program
  uses port 8080 or 54320. Change the left number of the port mapping in
  `docker-compose.yml` (for example `"8081:8080"`) and use that port in the
  browser. If you change 54320, change the port in
  `src/ParkingGarage.Api/appsettings.Development.json` as well.
- **"Cannot connect to the Docker daemon":** Docker is not running. Start
  Docker Desktop and run the command again.
- **A `fail: ... Failed executing DbCommand` line on the very first start:**
  this is expected. The API asks for the migrations table before it exists,
  then creates the tables. The app is fine if `Application started` follows.
- **`dotnet test` fails immediately with a Docker error:** Docker is not
  running. Start it and run the tests again.
- **`dotnet test` or `dotnet run` says a compatible .NET SDK was not found:**
  install the .NET 10 SDK.
- **`dotnet run` fails with "address already in use":** another copy of the
  API is still running on port 5258. Stop it with `Ctrl+C` first.
- **`dotnet run` fails with a database connection error:** the database is
  not running. Start it with `docker compose up -d db`.
