# Parking Garage API

ASP.NET Core Web API (.NET 10, EF Core, PostgreSQL) that records cars
entering and leaving a garage and calculates the parking fee.
API and database start with `docker compose up`. GitHub Actions builds
and runs the tests on every push.

## Rules
- A car can't enter if the garage is full or the same plate is already inside.
- A car can't leave if it isn't inside.
- Capacity comes from configuration (Garage:Capacity, default 50).

## API
- POST /entries   body: { "licensePlate": "AB-123" }
                  → 201 with licensePlate, enteredAt
- POST /exits     body: { "licensePlate": "AB-123" }
                  → 200 with licensePlate, enteredAt, exitedAt,
                    duration (TimeSpan format: "02:15:00",
                    "1.01:00:00" for 1 day 1 hour), fee
- GET  /status    → 200 with capacity, freeSpaces,
                    carsInside: [{ licensePlate, enteredAt }]

## Fee (my interpretation: "after that" = hours counted from minute 30)
Duration = exit time − entry time. Entry and exit times are recorded in
whole seconds; fractions of a second are ignored (truncated) when the time
is recorded. So a duration is always a whole number of seconds.

Rates: first 30 minutes free, then €2 per started hour, max €15 per 24 hours.
24h blocks are measured from entry (not calendar days).

The fee is calculated in this order:

0. Negative duration: this is a bug, not a business case.
   FeeCalculator throws ArgumentOutOfRangeException.
1. Free check: a stay of up to and including 30 minutes costs €0. Done.
2. Split into full 24h blocks:
   fullBlocks = floor(duration / 24 h)
   remainder  = duration − fullBlocks × 24 h
3. Charge the remainder, capped at €15:
   - First block (fullBlocks = 0): the free 30 minutes come off, and hours
     are counted from minute 30, not from entry.
     chargeable = remainder − 30 min
   - Later blocks (fullBlocks ≥ 1): hours are counted from the start of the
     remainder (24:00, 25:00, ...). The free 30 minutes don't apply again.
     chargeable = remainder
   - remainderFee = min(€15, €2 × ceil(chargeable / 60 min))
4. Add up: fee = fullBlocks × €15 + remainderFee

Alternative reading considered and rejected: counting hours from entry
(1h25 = €4). Rejected because the text says the first 30 minutes are free
and charging starts "after that".

Known limitation: fees are calculated per stay. Leaving and re-entering
starts a new stay with a new free period and a new cap (out of scope).

Examples (these are the test cases):
| Duration  | Calculation                         | Fee |
|-----------|-------------------------------------|-----|
| 0:00:00   | free                                | €0  |
| 0:30:00   | free (exactly 30 min)               | €0  |
| 0:30:01   | 1 s after free → 1 started hour     | €2  |
| 1:25:00   | 55 min after free → 1 started hour  | €2  |
| 1:30:00   | 60 min after free → 1 hour          | €2  |
| 1:30:01   | 1 h 1 s after free → 2 hours        | €4  |
| 7:30:00   | 7 hours → €14                       | €14 |
| 7:30:01   | 8 hours → €16, capped               | €15 |
| 24:00:00  | 1 full block                        | €15 |
| 24:00:01  | €15 + 1 started hour                | €17 |
| 25:00:00  | €15 + 1 hour                        | €17 |
| 31:00:00  | €15 + 7 hours (€14)                 | €29 |
| 31:00:01  | €15 + 8 hours (€16 → capped €15)    | €30 |
| 48:00:00  | 2 full blocks                       | €30 |
| 49:00:00  | 2 full blocks (€30) + 1 hour        | €32 |
| 72:00:00  | 3 full blocks                       | €45 |

## Decisions
- Plates: trim, uppercase, remove spaces and hyphens. After that, only
  letters (including Ä, Ö, Ü) and digits, 1–10 characters. Otherwise → 400.
- Status codes: 201 entry, 200 exit, 409 full / already inside,
  404 exit when not inside, 400 invalid plate. Errors as ProblemDetails.
- Money is decimal. Time is UTC through an injected TimeProvider.
  Never DateTime.Now or DateTime.UtcNow.
- Fee amounts (free minutes, hourly rate, daily cap) are named constants
  in one place.
- Rule failures are returned as outcomes, not thrown as exceptions.
- Concurrency: a filtered unique index (plate where ExitedAt is null)
  prevents duplicate active plates. The capacity check and insert run in
  one transaction with a Postgres advisory lock, only when the database
  provider is Npgsql (tests use SQLite).
- EF migrations are applied on startup (simple for docker compose).

## Structure
- src/ParkingGarage.Api
  - Domain/     pure logic: FeeCalculator, plate normalization. No DB, no HTTP.
  - Data/       ParkingSession entity, ParkingDbContext, migrations.
  - Services/   GarageService: entry/exit/status rules. Uses DbContext directly.
  - Endpoints/  minimal API endpoints + request/response records.
                Map outcomes to HTTP status codes.
- tests/ParkingGarage.Tests: one test file per class with rules.
- Request flow: Endpoint → GarageService → DbContext / FeeCalculator.
- Create files and folders only when they get real code.

## Testing
- xUnit with plain Assert. No FluentAssertions, no mocking libraries.
- Expected values in tests come from the examples table above,
  never from what the code currently returns.
  Don't change or delete my tests unless I ask.
- FeeCalculator: one [Theory] with [InlineData] rows, one row per example
  in the fee table above.
- GarageService: tests against a fresh SQLite in-memory database per test
  (helper: TestDb). Use FakeTimeProvider to control time, never real time.
- One behaviour per test. Name tests after the behaviour,
  e.g. Car_cannot_enter_when_garage_is_full.
- Arrange / Act / Assert structure.
- Every commit must pass dotnet build and dotnet test.

## How to work in this repo
- Keep it simple. No repository pattern, no MediatR, no extra abstractions.
- Work in small steps. Only change what I ask for.
- Don't change existing tests unless I ask.
- Don't add NuGet packages without telling me why.
- Don't commit. I review and commit myself.

## Commands
- Build: dotnet build
- Test: dotnet test