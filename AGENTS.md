# AGENTS.md

Guidance for coding agents and contributors working in this repository.

## Project Overview

**Marush: Space of Care** is a beauty salon management web app at [marushcare.com](https://marushcare.com). It is full-stack: an ASP.NET Core 11 API backend and an Angular 22 frontend, orchestrated locally with .NET Aspire.

## Commands

### Frontend (`Site/Gmf.Marush.Care.App/`)

```bash
npm start            # Dev server (Aspire-integrated)
npm run start-en     # Dev server, English locale
npm run start-ru     # Dev server, Russian locale
npm run build        # Production build
npm run lint         # ESLint + Stylelint (auto-fix)
npm run test         # Vitest unit tests (@angular/build:unit-test); watches only in an interactive terminal
npm run test:ssr     # SSR snapshot check of the built app against tests/ssr/baseline.json
npm run test:ssr:record  # re-record the SSR baseline after an intended change
npm run translate    # Extract i18n strings, then sort locale files
```

### Backend (.NET)

```bash
dotnet build         # Compile solution
dotnet test          # NUnit API contract tests (Site/Gmf.Marush.Care.Api.Tests, EF InMemory)
```

### Database Migrations

```bash
dotnet ef migrations add <Name> \
  --project Site/Gmf.Marush.Care.Infrastructure \
  --startup-project Gmf.Marush.Care.Host
```

EF Core 11 names the class `_<timestamp>_<Name>` and adds `using System;`, and the build refuses both (CA1707, IDE0005). Rename the class to `<Name>` in the migration and its `.Designer.cs`, and remove the unused using. The migration id in the `[Migration]` attribute stays.

The local database is migrated by the API on startup. A manual `dotnet ef database update` needs `--connection` (see `Site/Gmf.Marush.Care.Infrastructure/MigrationCommands.md`).

## Architecture

### Solution Layout

```
Gmf.Marush.Care.Host/           # .NET Aspire host — wires SQL Server, API, and Angular app
Site/
  Gmf.Marush.Care.Api/          # ASP.NET Core REST API (controllers, validators, models, email templates)
  Gmf.Marush.Care.Api.Tests/    # NUnit API contract tests (WebApplicationFactory, EF InMemory)
  Gmf.Marush.Care.App/          # Angular 22 frontend (src/app/, unit specs beside the code, tests/ssr/)
  Gmf.Marush.Care.Domain/       # Entities, value objects, enumerations, repository/service contracts
  Gmf.Marush.Care.Infrastructure/  # EF Core DbContext, repositories, notification service, Autofac modules
  Gmf.Marush.Care.Services/     # Business logic (UserService, appointment and calendar services)
Deployment/                     # Azure Pipelines CI/CD
```

### Backend Data Flow

HTTP request → `TransactionFilter` wraps the call → `Controller` (FluentValidation on the model) → `Services/` → `Domain/` → `Infrastructure/` (EF Core).

Shared building blocks come from the GMForce NuGet packages: `GMForce.NDDD` (Entity<T>, ValueObject, Enumeration<T>, EntityDto, Period, DomainConflictException), `GMForce.Bricks` (BaseDbContext, ApiRunner, transaction and domain-conflict filters, Autofac helpers, FluentValidation filter, OpenAPI) and `GMForce.Emails` (MailKit email, OAuth2 SMTP, pickup-directory stub). Their sources live in github.com/typhoon41/nddd, nbricks and nmails.

`TransactionFilter` calls `SaveChangesAsync()` unless an exception escaped, the model is invalid or the result carries a status of 300 or more (`BadRequest()`, `NotFound()`). The owner's confirmed decision answers `204` and commits; a refused one (`404`, `409`) saves nothing. A refused login publishes its audit event itself for that reason (`UserService.Validate`). A `DomainConflictException` from an action becomes a `409 Conflict`.

A client that disconnects cancels its queries through the request's `CancellationToken`, and `AbandonedRequestFilter` ends the request with `499` instead of an error email. The owner's decision takes no token: it emails the client before the commit, so it must finish once started.

Email goes out through Exchange Online with OAuth2 (`OAuthEmailModule`, `MicrosoftEntraTokenProvider`): an Entra ID app registration with `SMTP.SendAsApp`, configured in `Smtp:Application`. Exchange Online refuses SMTP basic auth (`535 5.7.139`).

Key controllers: `AppointmentController`, `CalendarController`, `CustomerController`, `UserController`.

DI uses **Autofac**; JWT auth and OpenAPI (Swagger UI at `/api`, outside Production) are configured in `Site/Gmf.Marush.Care.Api/Program.cs`.

Behavior that looks wrong but is the owner's decision (unchecked booking prices, no roles, hard deletes, the captcha verdict) is listed in `DECISIONS.md`. Don't "fix" it without a new decision.

### Global Build Settings

- `Directory.Build.props`, `Directory.Build.targets`, `.editorconfig` and `BannedSymbols*.txt` come from toolkit's `/conventions:dotnet-build`, which also updates them. Only the first `PropertyGroup` of `Directory.Build.props` and the end of `.editorconfig` belong to this repository.
- CI restores in locked mode: commit every changed `packages.lock.json`.
- `Directory.Packages.props`: central NuGet version pinning. All versions live here; individual `.csproj` files must not specify versions.

---

## Conventions

Coding conventions come from [typhoon41/toolkit](https://github.com/typhoon41/toolkit), installed for Claude Code as the `conventions` plugin. The project skills in `.claude/skills/` add only Marush-specific facts on top of them:
- `csharp`, `angular`, `html-scss`: code style;
- `marush-testing`: the API test host, test folders, SSR check and rule-to-test links.

---

## Local Development Setup

1. .NET 11.0 SDK
2. Node.js 26 (LTS)
3. Docker Desktop, running
4. Aspire CLI 17 on `PATH` (`irm https://aspire.dev/install.ps1 | iex`). The host builds against the CLI's bundle (ASPIRE013), and CI builds `MarushCare.Ci.slnf`, which leaves the host out.
5. `dotnet tool install --global dotnet-ef` (only to author migrations)

Run the Aspire host (`Gmf.Marush.Care.Host`) to start everything, in this order, each waiting for the previous to be healthy: a persistent SQL Server container (`127.0.0.1,14330`, data volume), the API (added with `AddDotnetProject`, https profile, `/health` check), and the Angular app (http://localhost:4200, `npm install` first). No user secrets are needed. Aspire generates the sa password and JWT key into the host's user secrets, and the other dev settings live in the API's `appsettings.Development.json` (emails go to `.eml` files in `C:/Temp/Marush/Emails`).

In Development the API migrates on startup (`DevelopmentDatabaseMigrator`), and EF Core seeding (`Infrastructure/Data/Seeding/`) fills an empty database. Log in with `admin@marushcare.local` / `Marush!2026`. See `README.md` for the seeded data and how to reset it.

## CI/CD

Azure Pipelines (`Deployment/azure-pipelines.yml`): build (lint, unit, SSR and API contract tests) → test environment deploy → **manual approval gate** → production deploy. The build uses `MarushCare.Ci.slnf`, which holds every .NET project but the Aspire host, the API tests included. The frontend `.esproj` stays out too: npm steps build the app, and `dotnet list package` fails on it.

Code analysis (`Deployment/code-analysis.yml`) only configures the shared template in [toolkit `analysis/`](https://github.com/typhoon41/toolkit/blob/main/analysis/README.md), which documents the tools, the parameters and where results show. It runs daily when `main` changed and weekly when code changed in the last 7 days; change a tool or its version in toolkit, not here. Mutation testing there covers only API code changed in the last 7 days; `dotnet stryker` in `Site/Gmf.Marush.Care.Api.Tests` runs it on the whole API project. `stryker-config.json` there leaves out texts and startup code.
