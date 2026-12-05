# PriceHunt

Live shipping price search across seven (simulated) suppliers, with search history.

- `backend/` – .NET 8 Web API, SignalR, EF Core + SQLite
- `frontend/` – Angular 19 app

## Running it

You need the .NET 8 SDK and Node.js 20+. No database server is needed; the API uses SQLite.

Backend (http://localhost:5080). On startup it applies any pending EF migrations:

```
cd backend
dotnet run --project src/PriceHunt.Api
```

Frontend (http://localhost:4200):

```
cd frontend
npm start
```

`npm start` installs packages on the first run and then starts the dev server. The SQLite file (`pricehunt.db`) is created next to the API project on first start; delete it to start fresh.

To add a schema change: `dotnet ef migrations add <Name> --project src/PriceHunt.Data --startup-project src/PriceHunt.Api` (install the CLI with `dotnet tool install --global dotnet-ef --version 8.0.11`).

## Backend structure

Onion-style layering with CQRS through MediatR:

| Project | What's in it |
|---|---|
| `PriceHunt.Dto` | Request/response models shared by everything else |
| `PriceHunt.Abstractions` | Interfaces (`ISupplier`, `ISupplierProvider`, `ISearchRepository`, `IHistoryRepository`, `ISearchRequestValidator`), `SupplierBase`, and the MediatR query contracts |
| `PriceHunt.Business` | Supplier simulation, validation, and the query handlers |
| `PriceHunt.Data` | EF Core `DbContext`, entities, configurations and repositories |
| `PriceHunt.Api` | SignalR hub, controllers, DI wiring |

Business and Data only know about Abstractions and Dto; the Api project is the only place where they get wired together.

Queries:
- `SearchPricesQuery` – stream request (`IStreamRequest<SearchUpdateDto>`), runs the live search
- `GetHistoryQuery` – filtered, sorted, paged history
- `GetSuppliersQuery` – supplier list for the UI

## Streaming: why SignalR

The client calls `Search` on `/hubs/search` and gets back a server-to-client stream (`IAsyncEnumerable<SearchUpdateDto>`). Each supplier answer is pushed as soon as it arrives.

Reasons for SignalR over SSE / chunked HTTP:
- Streaming with cancellation is built in. When the client disposes the stream (new search, Stop button) or the connection drops, SignalR cancels the `CancellationToken` passed to the hub method. That token is linked into the search and every supplier call, so nothing keeps running in the background.
- One connection is reused for all searches instead of opening a new request each time.
- It falls back to SSE / long polling on its own if WebSockets aren't available.

The downside is an extra dependency on both sides and a protocol that's a bit harder to poke at with curl than plain SSE.

### How a search runs

1. The search row is saved with status `Running`.
2. All selected suppliers are started in parallel. Each one writes its result (price or failure) into a `Channel`. A supplier exception is caught inside its own task, so it can't affect the others.
3. The handler reads from the channel, saves each response and yields it to the client.
4. A 6 second timeout and the client's token are linked together. When either fires, the remaining supplier calls are cancelled, the loop stops, and the suppliers that didn't answer are saved as `NoResponse`.
5. The final status is saved (`Completed`, `TimedOut` or `Cancelled`) and a `Finished` event is sent. If the client went away the cleanup runs in a `finally` block, so a cancelled search is still recorded.

Messages in the stream: `Started`, `Price`, `SupplierFailed`, `Finished`. Each one carries the search id and a responded/total counter.

### Suppliers

Seven suppliers, all behind `ISupplier`:
- five normal ones (random 0.5–5 s delay, random price around their own base price)
- `TransGlobal` – fails ~30% of the time
- `NorthStar Logistics` – never answers, only exits when cancelled

Delays, failure rate and the search timeout are in `appsettings.json`.

## Frontend

- **Search page** – form, supplier chips (all selected by default), results that come in live. Rows are absolutely positioned and moved with `transform: translateY(...)`, keyed by supplier, so when a cheaper price arrives the rows slide into place instead of jumping. Shows "N of M suppliers responded" and a final Completed / Timed out / Cancelled state.
- Starting a new search unsubscribes from the previous stream (which cancels it on the server). On top of that each search gets a local token, and any event from an older token is dropped, so a late result can never show up in a newer search.
- **History page** – start/end date, from/to, supplier multi-select, and an option to include failed/unanswered rows. The table sorts by any column and pages on the server.

## Database

SQLite through EF Core. The schema is managed with EF migrations (`backend/src/PriceHunt.Data/Migrations`) and applied on startup with `Database.MigrateAsync()`.

**Searches**

| Column | Type | Notes |
|---|---|---|
| Id | GUID | PK |
| FromLocation, ToLocation | text | |
| FromDate, ToDate | date | requested shipping dates |
| Suppliers | text | comma-separated codes that were queried |
| CreatedAt | datetime (UTC) | indexed |
| FinishedAt | datetime (UTC) | null while running |
| Status | text | Running / Completed / TimedOut / Cancelled |

**SupplierResponses**

| Column | Type | Notes |
|---|---|---|
| Id | GUID | PK |
| SearchId | GUID | FK → Searches, cascade delete |
| SupplierCode, SupplierName | text | code indexed |
| Outcome | text | Success / Failed / NoResponse |
| Price | real | null unless Success |
| ResponseTimeMs | int | null for NoResponse |
| Error | text | failure reason |
| Timestamp | datetime (UTC) | indexed |

History is a query over `SupplierResponses` joined to `Searches`. The date filter applies to the response timestamp (when the price was received).

## Decisions and trade-offs

- **Repositories use `IDbContextFactory`** and create a short-lived context per call. The search handler outlives a normal request scope (it's a long-running stream), and results arrive from several tasks, so a single scoped `DbContext` would be a problem.
- **Each response is saved as it arrives**, not in one batch at the end. It costs a few more small writes, but nothing is lost if the process dies halfway through a search.
- **Price is stored as `REAL`** because SQLite can't sort a `decimal` column in EF Core. Fine for display prices; for real money I'd use a database with a proper decimal type.
- **EF migrations** are applied on startup, so schema changes go through versioned migration files instead of `EnsureCreated()`.
- **Unanswered suppliers are saved as `NoResponse` rows** so the history shows the full picture of each search, not only the successes.
- **Validation** is a small hand-written validator. FluentValidation would be fine too but felt like overkill for five rules.

## What I'd do differently with more time

- Unit tests for the search handler (timeout, cancellation, failing supplier) with a fake clock and fake suppliers, plus a couple of API integration tests.
- A rate limit / max concurrent searches per connection.
- Proper time zone handling for the history date filter (now it's UTC dates).
- Docker compose so both projects start with one command.

## AI usage

- Claude (Claude Code): scaffolded the solution, wrote most of the code in both projects, and drafted this README, working from a plan I gave it.
- My part: I chose the architecture (layered class libraries, SignalR streaming, SQLite with EF Core migrations), reviewed every change, and steered fixes where the AI got it wrong.
- Verification: ran both apps, tested timeout, cancellation and history by hand, and added unit tests for the search handler, suppliers and validator.
