---
name: testing
description: How tests are written in Marush - NUnit fixtures (Fixture suffix, contextual Should names, AAA, a few lines each, private methods then builders against duplication, UsingPropertiesComparer for objects), Vitest specs and the SSR snapshot check in TypeScript, the API test host and its limits. Apply whenever writing, refactoring or reviewing a test in Site/Gmf.Marush.Care.Api.Tests or a *.spec.ts / tests/ file under Site/Gmf.Marush.Care.App.
---

# Marush testing

`conventions:code-design`, `conventions:dotnet` and `conventions:typescript` apply to test code as to any other code. This skill adds how tests are shaped here.

## Shape of a test

- **Arrange, Act, Assert**, in that order and once each. One behavior per test.
- **Exactly one assertion per test.** Several `Assert.That` / `expect` calls in a test are an antipattern, and a multiple-assert scope doesn't make them one. Gather everything the behavior affects into one outcome object, build the expected outcome, and compare the two once (`UsingPropertiesComparer()` in NUnit, `toEqual` in Vitest).
- **A few to several lines.** A test that needs more is hiding setup. Remove the duplication in this order:
  1. a **private method** in the fixture (or spec file) when only that file needs it;
  2. a **builder** in the test project's shared folder when several fixtures build the same thing. Builders exist for **inputs** (`OnlineBooking`, `CalendarEntryBody`, `CustomerCardBody` in `Hosting/`) and for **expected outcomes**. A builder starts from valid defaults derived from the input and exposes only what a test changes (`StoredBooking.ExpectedFor(booking) with { Language = "en" }`).
- **No logic in a test**: no loops or branches choosing what to assert. Use parameterized rows instead (`[TestCaseSource]`, `it.each`).

## Names

- **Contextual and short**: say what the behavior does, in as few words as stay clear. Prefer the `Should…` form: `ShouldRejectWeekendDays`, `ShouldKeepTheStoredName`, `ShouldThrowIfInvalidData`.
- **Don't repeat the context.** A method in `ReturningClientFixture` doesn't say "ReturningClient", and one in a booking fixture doesn't say "Booking".
- **No ticket or rule ids, and no underscores** in test names. They add no domain meaning. The link from a business rule to its tests lives only in `analysis/marush/BASELINE.md`.
- Vitest: `describe` names the unit, and `it` reads as the rest of the sentence (`it('rejects weekend days')`). No rule ids there either.
- **Vitest rows use `it.each` with named input objects**, never repeated `it` blocks or positional arrays: `it.each([{ time: '13:40', slot: 10 }, { time: '23:00', slot: 44 }])('maps $time to slot $slot', ({ time, slot }) => ...)`. The expectation is one `toEqual` on an object when the behavior has several observable parts.

## NUnit (`Site/Gmf.Marush.Care.Api.Tests`)

- **One fixture per file, named `<Subject>Fixture`** (`ReturningClientFixture.cs`). Public classes are discovered without `[TestFixture]`, so don't add it. Every test method still needs `[Test]` or `[TestCaseSource]`: NUnit has no name-based discovery.
- **Constraint model only**: `Assert.That(actual, Is.EqualTo(expected))`, never the classic asserts.
- **Compare objects as a whole**: the one assertion is `Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer())`.
  - **Outcome records:** the outcome is a named record in `Hosting/` built from what the act produced (status code, stored rows, sent emails, published events), for example `BookingOutcome`, `StoredBooking.From(dto)`.
  - **Expected values:** the expected value is the same record, from its expected-outcome builder.
  - **No anonymous projections**, and no `Assert.EnterMultipleScope` / `Assert.Multiple`.
- **Parameterized tests use a `*Data` record and a `*Source` class**, never inline `[TestCase]` rows:
  - **`<Concept>Data`** is a record holding one row's values (`StartTimeData(TimeOnly Start, HttpStatusCode Expected)`).
  - **`<Concept>Source`** has one `static IEnumerable<TestCaseData> Cases`, filling `[TestCaseSource(typeof(StartTimeSource), nameof(StartTimeSource.Cases))]`.
  - **The test method** takes the `Data` record.
  - **Location:** both live beside the fixture, one type per file.
- **One API host per fixture**: a `private readonly MarushApiFactory _factory = new();` field, disposed in `[OneTimeTearDown]`. Tests in a fixture share its in-memory database, so each test creates its own data (builders give a unique email; calendar tests use dates no other test in the fixture uses).
- `TestContext.CurrentContext.CancellationToken` is passed to every awaited I/O call.

## The API test host

- Environment `Test`: captcha is skipped (it runs only in Production), the Node SSR process is not started, and email is captured by a recording decorator over `EmailClientStub`. Configuration lives in `appsettings.Test.json`, with fake values only.
- **EF Core InMemory, not SQL Server.** It has no collation, no `decimal(10,2)` or max-length enforcement, no SQL cascades for untracked rows, and LINQ runs in memory. A rule that depends on any of these can't be proven here: say so in `BASELINE.md`.
- Swagger loads `<entry assembly>.xml`. Under VSTest that is `testhost`, so the csproj copies the documentation file to `testhost.xml` after each build.
- A test that pins behavior reviewed as Wrong in `analysis/marush/RULE_REVIEWS.json` says so in one comment line. It changes deliberately in the phase that fixes the rule.

## Frontend (`Site/Gmf.Marush.Care.App`)

- **Unit specs**: `*.spec.ts` beside the code, run by Vitest through `@angular/build:unit-test` (`npm run test`). Shared setup is in `tests/unit/` (`test-providers.ts`, `localize-setup.ts`). Use a fixed clock (`vi.useFakeTimers({ toFake: ['Date'] })`) instead of computing expectations from today.
- **SSR snapshot check**: TypeScript in `tests/ssr/`, run by Node's own runner (Node strips types natively; imports use the `.ts` extension, and only erasable syntax is allowed). `npm run test:ssr` verifies the built app against `tests/ssr/baseline.json`. `npm run test:ssr:record` re-records it, and only after an intended change.
- Every test is TypeScript. Never add `.js` or `.mjs` test files: the root `.gitignore` drops `*.js`, and JavaScript has no type check.

## Proving a test can fail

A characterization test that never failed proves nothing. When adding one, break the code it pins once (a single-character change), watch it go red, and revert the change.
