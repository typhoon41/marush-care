# Gmf.Marush.Care.Api.Tests

Characterization and contract tests for the backend. They pin what the API does **today**, known quirks included, so later
modernization phases can prove nothing changed. A test that fails after a change means behavior changed. Either the change is
a regression, or it is an intended difference that is listed and accepted in `analysis/marush/`. Never edit a test just to make it green.

## Run

```bash
dotnet test Site/Gmf.Marush.Care.Api.Tests                 # Debug: LoginFixture expects api/user/create to exist
dotnet test Site/Gmf.Marush.Care.Api.Tests -c Release      # Release: LoginFixture expects it to be gone (404)
dotnet test Site/Gmf.Marush.Care.Api.Tests --logger "trx;LogFileName=api-baseline.trx" --results-directory <folder>
```

No database, SMTP server, Node.js or network access is needed.

## How the API is hosted

`Hosting/MarushApiFactory` is a `WebApplicationFactory<Program>`. It runs the real `Program.cs`, `ApiRunner`, Autofac modules,
filters and validators, and changes only the edges:

| Edge | Under test |
|---|---|
| Environment | `Test`, the name the test deployment uses. Captcha is skipped (it runs only in Production); Swagger is on. |
| Configuration | `appsettings.Test.json`. Every value is a fake placeholder, never a real secret. |
| SQL Server | EF Core InMemory, one database per fixture (`EnsureCreated` seeds the four `AppointmentStatus` rows). |
| SMTP | `Smtp:UsePickupDirectory=true`, so `EmailClientStub` writes `.eml` files to a temporary folder. `RecordingEmailClient` decorates it and records each email in `EmailOutbox`, which can also simulate an unreachable recipient. |
| Node.js SSR | `NodeJsRunnerService` is removed (Program.cs registers it outside Development). |
| Domain events | `RecordingDomainEventsHandler` decorates the real handler and records what was published after a commit. |

Two hosting traps, both worked around in the factory:

- `ConfigureTestContainer` is ignored under minimal hosting. Autofac changes go through `builder.ConfigureContainer` in `CreateHost`, which runs after Program's own `ConfigureContainer`.
- `SwaggerExtensions` loads `<entry assembly>.xml`. Under VSTest the entry assembly is `testhost`, so this project generates its XML documentation file and copies it to `testhost.xml` after each build (`CopyDocumentationForTestHost` in the csproj).

Clients use `https://localhost`, as production is served over HTTPS. The pipeline ends with `UseHttpsRedirection`, so an HTTP request that matches no endpoint could get a redirect instead of a 404.

### Known limits of EF Core InMemory

The real database is SQL Server. InMemory differs in ways these tests cannot see:

- There is no SQL collation, so string comparison is ordinal and case-sensitive (client search, returning-client email matching).
- `decimal(10,2)` precision and `HasMaxLength` limits are not enforced.
- LINQ is evaluated in memory, so a query that SQL Server could not translate would still pass here.
- Database-level cascade deletes do not happen for rows that are not tracked.

Whatever depends on these needs a SQL Server run.

## Add a case

How a test is shaped and named is in the project skill `.claude/skills/testing/SKILL.md`. In short:

1. Find the rule in `analysis/marush/BUSINESS_RULES.md` and check its verdict in `RULE_REVIEWS.json`. For a rule marked `wrong`, pin today's behavior and say so in one comment line.
2. Put the test in the `<Subject>Fixture` of the module that owns the behavior (`Booking/`, `Calendar/`, `Customers/`, `Security/`). Each fixture owns one `MarushApiFactory` field (created once per fixture, disposed in `[OneTimeTearDown]`), so its tests share one database. Give each test its own data: a fresh `OnlineBooking` or `CustomerCardBody` comes with a unique email, and calendar tests use dates no other test in the fixture uses.
3. Name the test for the behavior, contextual and short: `ShouldIgnoreASecondDecision` in `AppointmentDecisionFixture`. No rule ids and no underscores. The rule → test map lives in `analysis/marush/BASELINE.md`.
4. Keep it AAA and a few lines long. Repeated setup moves into a private method first, then into a builder in `Hosting/` when several fixtures share it (`PublicSite` posts bookings, `SalonDesk` is a signed-in staff member placing entries and creating client cards).
5. Compare an object in one assert with `Is.EqualTo(expected).UsingPropertiesComparer()` (an anonymous projection on both sides works), and group independent checks in `Assert.EnterMultipleScope()`.
6. Use literal inputs and literal expected values. Booking dates come from `BookingWindow`, relative to the server clock, so they never go stale.
7. Write the expected value from what the code does. If that differs from `BUSINESS_RULES.md`, keep the observed value and report the difference.
