# GoTrade

A trade marketplace for Pokémon GO trainers in Poznań. Trainers list the Pokémon they **have** and the ones they **want**. GoTrade finds **mutual matches**: someone who has what you want and wants what you have. Then you arrange the trade in person.

[![CI](https://github.com/MateuszBandura/GoTrade/actions/workflows/ci.yml/badge.svg)](https://github.com/MateuszBandura/GoTrade/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Angular 21](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Tailwind + DaisyUI](https://img.shields.io/badge/Tailwind_4-DaisyUI_5-06B6D4?logo=tailwindcss&logoColor=white)

> **Status: work in progress.** I'm building this as a learning and portfolio project. Accounts, the Pokémon catalog and listings work. Trainer profiles and matching are next.

## Status

- [x] Accounts: register, log in, stay logged in across reloads (JWT plus a rotating refresh token)
- [x] Pokémon catalog: every released form, with costumes, shiny and Dynamax/Gigantamax availability
- [x] Data importer: merges three community data sources and self-hosts about 2,700 sprites
- [x] API documentation: OpenAPI and Scalar
- [x] Tests: xUnit v3 (backend) and Vitest (frontend)
- [x] Listings: Have and Want, with shiny, costume, background and Max attributes; a public list with filters; pause and remove your own
- [x] CI: GitHub Actions builds and tests both apps on every push; Dependabot keeps dependencies current
- [ ] Public trainer profiles
- [ ] Mutual matching
- [ ] Trades and chat
- [ ] Docker and deployment

## How it works

1. **List what you have**: a specific caught Pokémon, such as a shiny Galarian Ponyta in a costume.
2. **List what you want**, as precisely as you care about. Any attribute you leave empty means "I don't mind".
3. **Get matches**: trainers whose Haves satisfy your Wants *and* whose Wants your Haves satisfy.
4. **Arrange the trade** in chat and meet up. Pokémon GO trades happen in person, which is why v1 covers a single city.

## Tech stack

| | |
|---|---|
| **Backend** | ASP.NET Core (.NET 10), EF Core 10, ASP.NET Identity, JWT bearer auth |
| **Database** | PostgreSQL (Npgsql) |
| **Frontend** | Angular 21 (standalone, zoneless, signals, OnPush everywhere), Signal Forms |
| **UI** | Tailwind CSS 4, DaisyUI 5, Heroicons (inline SVG), ngx-toastr |
| **API docs** | `Microsoft.AspNetCore.OpenApi` with Scalar |
| **Tests** | xUnit v3 on Microsoft.Testing.Platform, and Vitest. Integration tests with Testcontainers are planned |
| **CI** | GitHub Actions (build with warnings as errors, tests, Prettier check), Dependabot |

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        C[Angular client]
    end
    subgraph Server
        A[ASP.NET Core API]
        S[(Sprites folder)]
        I[Importer<br/><code>dotnet run -- import</code>]
    end
    DB[(PostgreSQL)]
    GM[PokeMiners game master]
    PA[pogoapi.net]
    PS[PokeMiners pogo_assets]

    C -- "JSON over HTTPS<br/>Bearer token + refresh cookie" --> A
    C -- "/sprites/*.png" --> S
    A --> DB
    I --> DB
    I --> S
    GM --> I
    PA --> I
    PS --> I
```

The API keeps two kinds of data apart:

- **Reference data** (`Pokemon`, `Costume`, `PokemonCostume`) describes what exists in the game. Only the importer writes it.
- **User data** (`Trainer`, `TradeListing`, `Trade`, `TradeMessage`) describes what trainers have and do. It is never hard-deleted; status enums mark the lifecycle instead.

## Design decisions worth a look

**Auth with a short-lived token in memory and a rotating refresh cookie.**
The access token (15 min) lives only in a signal in memory, never in `localStorage`, where any injected script could read it. The refresh token (14 days) is an `HttpOnly`, `SameSite=Strict` cookie scoped to `/api/account`, and it is rotated on every use. On a 401, the HTTP interceptor refreshes once, sharing one request between all callers, and retries. Account endpoints are never retried, so refresh loops are impossible.

**Have and Want share one table.**
Matching is a self-join, so both kinds of listing live in `TradeListing`, split by `Kind`. Attributes are nullable: a Have must set them all (a `CHECK` constraint enforces this), and on a Want `null` means "don't care". A Have satisfies a Want when the Pokémon matches and every attribute satisfies `want IS NULL OR want = have`. A match is mutual when this holds in both directions.

**Rules live in the database where possible.**
`CHECK` constraints, unique natural keys and a composite foreign key `(PokemonId, CostumeId)` make the database itself reject invalid listings, such as a costume that form never had. This is also why the tests never use EF's InMemory provider, which ignores all of these.

**An importer that distrusts its sources.**
No single source is complete. The game master describes what is *possible*, not what is *released*. pogoapi.net has been stale since early 2026. Costumes exist only as sprite file names. The importer merges all three, corrects them with small hand-maintained override lists, and upserts by natural key, so re-running it is safe and reports no changes. Sprite file names are too irregular to derive (`pm201.fUNOWN_A`, `pm646.fNORMAL`), so they are resolved against the real file list, with fallbacks to the species sprite.

**Response compression, except where it leaks.**
Brotli and gzip cut the full catalog response from about 170 KB to about 27 KB. Account endpoints are excluded because of [BREACH](https://en.wikipedia.org/wiki/BREACH): compressing a response that contains a secret can leak that secret through the response size.

## Patterns in the code

Each pattern is here because a concrete problem asked for it.

| Pattern | Where | Why |
|---|---|---|
| **Service layer + dependency injection** | `api/Services`, `api/Interfaces`, registered in `Program.cs` | Controllers only translate HTTP: they call a service and map its answer to a status code. Business rules live in one place and can be tested without HTTP. |
| **Result object** | `ServiceResult<T>` | A broken business rule (a costume this form doesn't have) is an expected outcome, not an exception. The service returns either a value or field errors. The controller copies the errors into `ModelState`, so they reach the client in the same `400` shape as `[Required]` errors. |
| **DTOs at the boundary** | `api/DTOs` | Entities never leave the API. Queries project straight into DTOs (`Select`), so only the needed columns are read, and the response never exposes something like a trainer's friend code by accident. |
| **Middleware** | `ExceptionMiddleware` | One place turns any unhandled exception into a consistent JSON `500`, with the stack trace only in Development. |
| **Chain of interceptors** (chain of responsibility) | `errorInterceptor`, `jwtInterceptor` | The order matters: responses travel back through the chain in reverse, so the error handler only sees a `401` after the JWT interceptor has failed to refresh the session. |
| **Single-flight request** | `AccountService.refresh()` (`shareReplay`) | When several requests get a `401` at once, they all wait for one shared refresh instead of each rotating the refresh token and invalidating the others. |
| **ETL pipeline with idempotent upserts** | `api/Data/Import` | FETCH → TRANSLATE → SAVE, keyed by natural keys (`DexNumber`, `FormCode`), never by database ids. Re-running it is safe and reports no changes. |
| **Soft delete with status enums** | `ListingStatus` | User data is never deleted: a removed listing becomes `Removed`, so future trades and chat keep their history. |
| **Container and presentational components** | `listings-page` vs `listing-card`, `listing-filters` | The page owns the state (it calls the API and keeps the filters in the URL). The card and the filter bar only take inputs and emit outputs, so they are reused and easy to reason about. |
| **State in signals** | `AccountService`, `PokemonService` | Shared state is exposed as read-only signals. With zoneless change detection and `OnPush` everywhere, the template re-renders exactly when a signal it reads changes. |

**What is deliberately missing.** There is no generic repository over EF Core. `DbContext` already is a unit of work, and `DbSet` already is a repository. Another layer on top would hide the parts that matter here: projections, `ExecuteUpdate`, and the PostgreSQL-specific query translation.

The patterns that will come with the next features are a state machine for trades (Proposed → Accepted → Completed / Cancelled) and publish/subscribe for chat.

## Running locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) and the EF Core tools: `dotnet tool install -g dotnet-ef`
- [Node.js](https://nodejs.org/) 20.19+, 22.12+ or 24+
- PostgreSQL 16 or newer, running locally

### 1. Database

Create a database and a user with any password you like:

```bash
sudo -u postgres psql -c "CREATE USER gotrade WITH PASSWORD 'change-me' CREATEDB;"
sudo -u postgres createdb -O gotrade gotrade
```

### 2. API configuration

`appsettings.json` is not committed, so create `api/appsettings.json` with:

```json
{
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*"
}
```

Secrets go into [.NET user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which are stored outside the repository and loaded in Development only:

```bash
cd api
dotnet user-secrets set "TokenKey" "$(openssl rand -base64 64 | tr -d '\n')"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=gotrade;Username=gotrade;Password=change-me"
```

`TokenKey` signs the JWTs and must be at least 64 characters long. In production, both values come from environment variables (`TokenKey`, `ConnectionStrings__DefaultConnection`).

### 3. Schema and data

```bash
cd api
dotnet ef database update      # create the schema
dotnet run -- import           # fetch Pokémon data and sprites (~50 MB), then exit
dotnet run                     # API on https://localhost:5001
```

### 4. Client

The dev server runs on HTTPS with the .NET development certificate. This is required: the refresh cookie is `SameSite=Strict`, and browsers treat `http://localhost:4200` and `https://localhost:5001` as different sites, so over plain HTTP every reload would log you out.

```bash
dotnet dev-certs https --trust     # once per machine
cd client
mkdir -p ssl && chmod 700 ssl
dotnet dev-certs https --export-path ./ssl/localhost.pem --format Pem --no-password
npm install
npm start                          # https://localhost:4200
```

### API documentation

In Development, the API serves an OpenAPI document at `/openapi/v1.json` and an interactive reference at **https://localhost:5001/scalar**.

## Tests

```bash
dotnet test                 # backend, from the repo root (xUnit v3)
cd client && npm test       # frontend (Vitest)
```

`global.json` selects the Microsoft.Testing.Platform runner. Without it, `dotnet test` fails on the .NET 10 SDK.

[GitHub Actions](.github/workflows/ci.yml) runs the same steps on every push and pull request: the backend build (warnings count as errors) and tests, and the client's Prettier check, build and tests.

## Repository layout

```
.github/            CI workflow and Dependabot config
api/                ASP.NET Core API
  Controllers/      thin controllers; logic lives in Services/
  Data/             DbContext, migrations, and Import/ (the data importer)
  Entities/  DTOs/  EF entities and API contracts (entities are never returned)
  OpenApi/          document transformers (title, JWT scheme, padlocks)
  Sprites/manual/   hand-made sprites that override downloaded ones
api.Tests/          xUnit tests, folders mirror api/
client/             Angular app
  src/core/         services, guards, interceptors
  src/features/     pages
  src/shared/       reusable UI, icons, error pages
```

## Data sources and credits

- [PokeMiners/game_masters](https://github.com/PokeMiners/game_masters): forms, tradability, Dynamax and Gigantamax
- [pogoapi.net](https://pogoapi.net/): names, release status, shiny availability
- [PokeMiners/pogo_assets](https://github.com/PokeMiners/pogo_assets): sprites and costume list

Sprites are downloaded at import time and are **not** stored in this repository.

GoTrade is an unofficial, non-commercial fan project. It is not affiliated with, endorsed by or sponsored by Niantic, Nintendo, Game Freak, Creatures or The Pokémon Company. Pokémon and Pokémon GO are trademarks of their respective owners.

## License

Copyright (c) 2026 Mateusz Bandura. All rights reserved.

The code is public so you can read it and run it locally to evaluate it. It is **not** open source: hosting it, reusing it in other projects or redistributing it requires written permission. See [LICENSE](LICENSE) for the full terms and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for third-party material.
