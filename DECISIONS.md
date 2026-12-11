# Decisions

## Decisions I made
- **Fee counted from minute 30** (1h25 = €2, not €4). The brief says the
  first 30 minutes are free and charging starts "after that". The €15 cap
  applies per 24-hour block from entry; the free period applies once per stay.
- **Plates normalized, group boundaries kept** ("m-ab123" → "M AB 123").
  The same car matches regardless of case or separator, but the gaps must
  be typed as printed: M-AB 123 (Munich) and MA-B 123 (Mannheim) are
  different cars, and the system never guesses where a missing gap belongs.
  Common European formats work too.
- **Concurrency:** a filtered unique index and a Postgres advisory lock.
  "Check, then save" isn't safe when two cars arrive at once. The cost:
  entries and exits run one at a time, which is fine for one garage and the
  first thing to revisit at scale.
- **Rule failures are outcomes, not exceptions** (409, 404, 400 as
  ProblemDetails). A full garage is expected, not a program error.
- **Tests against real PostgreSQL** (Testcontainers), so the migration,
  the index and the lock are tested too, as the EF Core team recommends.
- Smaller choices: `decimal` for money, times in whole seconds, injected
  `TimeProvider`, no repository layer, .NET 10 (current LTS), migrations at
  startup so one `docker compose up` starts everything.
- **Scope beyond the minimum:** the UI is the brief's nice-to-have, and the
  plate handling is broader because a wrong match blocks a real driver.

## With more time
- Store the plate's country; the same text can exist in two countries.
- Treat a quick re-entry as the same stay (it currently resets the free period).
- Run migrations as a deployment step; add endpoint and UI tests.

## How I used AI
I planned in Claude chat (reading the brief critically, comparing
interpretations, researching plate formats) and implemented with Claude
Code. I wrote my rules and fee examples into CLAUDE.md first, gave one small
prompt per commit, reviewed every diff and committed myself. A review of my
fee rules found gaps I then fixed, such as multi-day stays.

**Rejected suggestion:** the first plate normalization removed all spaces
and hyphens. I rejected it because, in Germany, it would treat Munich's
M-AB 123 and Mannheim's MA-B 123 as the same car and block a real driver,
and changed it to keep the group boundaries. I also chose real PostgreSQL
over the suggested SQLite for tests, because SQLite can't test the lock.