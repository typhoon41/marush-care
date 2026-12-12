---
name: marush-testing
description: Marush-only test facts on top of conventions:testing, conventions:nunit and conventions:vitest - where the API test project keeps its host, actors, readers, requests, outcomes and code books, the in-memory API host and what EF InMemory cannot prove, testhost.xml, the SSR snapshot check, rule-to-test links in BASELINE.md and pins of rules reviewed as wrong. Apply whenever writing, refactoring or reviewing a test in Site/Gmf.Marush.Care.Api.Tests or a *.spec.ts / tests/ file under Site/Gmf.Marush.Care.App.
---

# Marush testing

The rules are in the `conventions:testing`, `conventions:nunit` and `conventions:vitest` skills. This skill adds only what is specific to this repository.

## API tests (`Site/Gmf.Marush.Care.Api.Tests`)

Integration tests through an in-memory API host. Fixtures sit in feature folders (`Booking`, `Calendar`, `Customers`, `Security`), each with a `Sources/` folder for its `*Data` / `*Source` rows. Shared test code:

| Folder | Holds |
|---|---|
| `Hosting/Host` | `MarushApiFactory`, the API client, recording decorators for email and events, `EmailOutbox`, `PublishedEventLog`, `BackgroundEvents`, polling, the `ShouldEqual` / `ShouldDiffer` extensions |
| `Hosting/Actors` | who uses the API: `PublicSite` (visitors booking online), `SalonDesk` (signed-in staff, `ScheduleNewClient`), `SalonOwner` and `OwnerDecisionLinks` (the emailed decision links), `StaffAccount` and `LoginForm`, `ClientCards` |
| `Hosting/Readers` | reading state back: `StoredAppointments`, the calendar week, the client record |
| `Hosting/Requests` | request-body builders (`OnlineBooking`, `CalendarEntryBody`, `CustomerCardBody`, `Credentials`) and wire-format helpers |
| `Hosting/Outcomes/<Feature>` | the outcome records tests compare, with their expected-outcome builders |
| `CodeBooks` | named domain values: pages, routes, email subjects, languages, salon hours, money limits, JWT settings |

`GlobalUsings.cs` imports these namespaces, so fixtures don't list them.

### The host

- **One `MarushApiFactory` per fixture**, fixtures in parallel. Each factory has its own InMemory database, email pickup folder and log file.
- Environment `Test`: captcha is skipped (it runs only in Production), the Node SSR process is not started, and email is captured by a recording decorator over `EmailClientStub`. Configuration lives in the test project's `appsettings.Test.json`, with fake values only.
- **EF Core InMemory, not SQL Server.** It has no collation, no `decimal(10,2)` or max-length enforcement, no SQL cascades for untracked rows, and LINQ runs in memory. A rule that depends on any of these can't be proven here: say so in `analysis/marush/BASELINE.md`.
- Swagger loads `<entry assembly>.xml`. Under VSTest that is `testhost`, so the csproj copies the documentation file to `testhost.xml` after each build.
- The booking window is relative to the server clock (`BookingWindow`), so booking dates are weekdays counted from today; calendar tests use fixed 2031 dates no other test in the fixture uses.

## Front end (`Site/Gmf.Marush.Care.App`)

- **Unit specs** sit beside the code and run through `@angular/build:unit-test` (`npm run test`). Shared setup is `tests/unit/test-providers.ts`; `$localize` comes from the test target's `polyfills` in `angular.json`. Long row lists are in `sources/` beside the spec.
- **SSR snapshot check**: TypeScript in `tests/ssr/`, run by Node's own runner (Node strips types natively; imports use the `.ts` extension, and only erasable syntax is allowed). `npm run test:ssr` verifies the built app against `tests/ssr/baseline.json`; `npm run test:ssr:record` re-records it, and only after an intended change.

## Rules and baseline

- The only link from a business rule to its tests is the coverage table in `analysis/marush/BASELINE.md`. Rename a test there in the same change.
- A test pinning behavior reviewed as Wrong in `analysis/marush/RULE_REVIEWS.json` says so in a `/// <remarks>` on the test. It changes deliberately in the phase that fixes the rule.
