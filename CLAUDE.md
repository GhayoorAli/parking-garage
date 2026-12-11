# Parking Garage API

ASP.NET Core Web API (.NET 10, EF Core, PostgreSQL) that records cars
entering and leaving a garage and calculates the parking fee.

## Rules
- A car can't enter if the garage is full or the same plate is already inside.
- A car can't leave if it isn't inside.
- Capacity comes from configuration (Garage:Capacity).

## Fee (my interpretation: "after that" = hours counted from minute 30)
Duration = exit time − entry time, exact (seconds count).

1. Free period: a stay of up to and including 30 minutes costs €0.
2. Hourly rate: after the first 30 minutes, €2 per started hour.
   Hours are counted from minute 30, not from entry:
   fee = €2 × ceil((duration − 30 min) / 60 min)
3. Daily cap: max €15 per 24 hours, in 24h blocks measured from entry
   (not calendar days).
   - Each full 24h block costs €15.
   - The remainder after the full blocks is charged at €2 per started hour,
     capped at €15.
   - The free 30 minutes apply only once, at the start of the stay,
     not again in later blocks.

Alternative reading considered and rejected: counting hours from entry
(1h25 = €4). Rejected because the text says the first 30 minutes are free
and charging starts "after that".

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

## Decisions
- Plates: trim, uppercase, remove spaces and hyphens. After that, only
  letters (including Ä, Ö, Ü) and digits, 1–10 characters. Otherwise → 400.
- Status codes: 201 entry, 200 exit, 409 full / already inside,
  404 exit when not inside, 400 invalid plate. Errors as ProblemDetails.
- Exit response: plate, enteredAt, exitedAt, duration (hh:mm:ss), fee.
- Money is decimal. Time is UTC through an injected TimeProvider.
  Never DateTime.Now or DateTime.UtcNow.
- Fee amounts (free minutes, hourly rate, daily cap) are named constants
  in one place.
- Rule failures are returned as outcomes, not thrown as exceptions.
- Concurrency: a filtered unique index (plate where ExitedAt is null)
  prevents duplicate active plates. The capacity check and insert run in
  one transaction with a Postgres advisory lock.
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
- I write the test cases first; the code is written to make them pass.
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