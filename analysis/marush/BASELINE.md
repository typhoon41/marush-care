# Baseline: marush (Phase 1)

- **Date:** 2026-11-28
- **Branch:** `modernize/phase-1-harness`, cut from `main` at `538453c` (Angular 20.3.35, `@angular/ssr` 20.3.43, Express 5.3.0, .NET 10).
- **Machine:** Node 26.13.1, .NET SDK 11.0.100 targeting net10.0.
- **The oracle:** this is today's behavior. Every later phase must reproduce these results, except the differences the brief lists and the approver accepts.

Recorded: `baseline/api-baseline.trx` (87 tests, VSTest TRX), `baseline/frontend-unit.junit.xml` (136 tests, Vitest JUnit), `baseline/ssr-baseline.json` (216 route × locale × Host cases, identical to `Site/Gmf.Marush.Care.App/tests/ssr/baseline.json`).

## Results

| Suite | Runner | Executed | Passed | Failed | Skipped |
|---|---|---|---|---|---|
| API contract (`Site/Gmf.Marush.Care.Api.Tests`) | NUnit 5.0.0 (NUnit3TestAdapter 6.3.1, VSTest), Release | 87 | 87 | 0 | 0 |
| Front-end unit (13 specs) | Vitest 3.2.7 via `@angular/build:unit-test`, jsdom | 136 | 136 | 0 | 0 |
| SSR snapshot (`tests/ssr`, TypeScript) | `node --test` on `server-rendering.spec.ts`, built `dist/server/server.mjs` | 216 | 216 | 0 | 0 |

**The suite can fail:**
- **API:** changing `< 21` to `< 20` in `AppointmentRequestValidator.cs:34` turns AcceptQuarterHoursFromNoonTo2045 red (1 of 5 rows fails); the change was reverted.
- **Front end:** the agent changed `total > 0` → `>= 0` and the 16-slot cap → 17, and the matching specs went red; both were reverted.
- **SSR:** tampering with the baseline file produces a readable diff.

## SSR matrix (216 cases)

There are 54 paths: the root with 3 Accept-Language values, plus 3 locales × 17 paths (locale root, every `lazyRoute`, 3 error pages and 1 unknown path). Each is requested with 4 Host headers.

| Answer | Count | Where |
|---|---|---|
| 200, server-rendered (`ng-server-context="ssr"`) | 54 | home, services, contact, appointment, request-sent, client-notified × 3 locales × 3 allowed hosts |
| 200, client-rendered | 81 | gallery, login, admin pages, error pages |
| 302 | 27 | `/` → `/sr` (or `/en`, `/ru` by Accept-Language); `/sr/` → `/sr/početna`; unknown → `/<locale>/greška/stranica-nije-pronađena` |
| 400 `text/plain` | 54 | every path with `Host: evil.example` (`allowedHosts`) |

`localhost`, `marushcare.com` and `test.marushcare.com` give identical answers.

## Behavior Contract coverage

This table is the only place that links a business rule to its tests. Test names describe behavior and carry no rule id (`conventions:testing` and the project `marush-testing` skill). The rules are the §5 contract of `MODERNIZATION_BRIEF.md`, plus the Wrong-reviewed and extra rules pinned ahead of Phase 5. Fixtures are in `Site/Gmf.Marush.Care.Api.Tests`; specs are beside the code in `Site/Gmf.Marush.Care.App/src`. Brackets give the `TestCaseSource` row count.

| Rule | Tests |
|---|---|
| RULE-001 | `appointment-page.spec.ts` |
| RULE-002 | OnlineBookingFixture: StoreRequestEndingAfterDuration. EntryLifecycleFixture: StoreRequestAndEntryAsBelgradeInstants (Europe/Belgrade, whatever the host zone). |
| RULE-003 | OnlineBookingFixture: StoreSumAndDurationUnchecked [3], RejectSumOutsideMoneyRange [2], EmailDeveloperOnNegativeDuration |
| RULE-004 | CalendarEntryValidationFixture: RejectMoneyAboveMaximumInSerbian, FormatMoneyMessageInRequestCulture, StoreMoneyWithinLimitsAsSent [4] |
| RULE-005 | SlotConflictFixture: CountEntryWithoutEndAsHour, ShowEntryWithoutEndAsHour, ShowRequestWithoutEndAsHour |
| RULE-006 (fixed in Phase 5) | EntryLifecycleFixture: StoreSalonTimeAsUtcInstant [2] (written-out winter and summer instants), StoreRequestAndEntryAsBelgradeInstants, CreateApprovedSerbianAppointment, KeepRequestRequestedForChosenClient. CustomerCardFixture: AddPerformedKeepListedDeleteRest (whole Belgrade day). The migration's SQL Server round trip is checked by hand (Phase 5 notes below), not by InMemory. |
| RULE-012 | `appointment-page.spec.ts`, `treatment-selection.spec.ts` |
| RULE-014 (fixed 2026-12-10) | ClientInputFixture: AcceptPagesWithinLimits [6] |
| RULE-017 | BookingWindowFixture: AcceptWeekdaysUntilSameDayNextMonth [7]; SalonDateFixture: CountWindowInSalonDays [4] (fixed clock at 23:30 UTC). Also `date-picker.spec.ts`. |
| RULE-019 (fixed in Phase 5) | BookingWindowFixture: AcceptQuarterHoursFromNoonToEight [7] |
| RULE-020 (fixed 2026-12-10) | BookingWindowFixture: RequireNonBlankNameAndSurname [4]. ClientInputFixture: RefuseInvalidCardBeforeSaving (blank name, blank surname) |
| RULE-021 (fixed in Phase 5) | BookingWindowFixture: AcceptOnlyWholeMobileOrInternationalPhone [6]. Also `request.spec.ts` (browser regex). |
| RULE-023 (fixed in Phase 5) | CalendarEntryValidationFixture: AcceptFourHoursEndingAtTen, RejectTimesOffGrid [5]. ClosedDayFixture: RejectSunday, RejectDayMarkedNonWorking, AcceptPastWorkingDay, KeepUnmovedEntryEditable, RejectMoveToSunday. Also `time-interval.spec.ts`. |
| RULE-026 (fixed 2026-12-10) | ClientInputFixture: RefuseInvalidCardBeforeSaving (email of 100 and 101 characters; EF InMemory has no column lengths, so only the validator is proven) |
| RULE-027 (fixed 2026-12-10) | `clients/edit/request.spec.ts` [4] |
| RULE-030 | BookingWindowFixture: SkipCaptchaOutsideProduction. LoginFixture: NeedNoCaptchaOutsideProduction. The Production path calls Google and is not tested. |
| RULE-031 | LoginFixture: IssueConfiguredTokenAndAudit, TreatUnknownUserAsWrongPassword, RefuseWrongPasswordAndAudit |
| RULE-033 | SlotConflictFixture: RejectOverlapAcceptBackToBack, BlockOnRequestedNotRejectedRequest, NeverCheckPublicBooking |
| RULE-036 | ReturningClientFixture: KeepStoredNameOnMatch, CreateSecondOnEmailOnlyMatch, CreateSecondOnPhoneOnlyMatch, MatchEmailIgnoringCase |
| RULE-037 (changed 2026-12-12) | AppointmentDecisionFixture: LinkToSiteConfirmationPage, PreviewWithoutDeciding, ApproveOnConfirmation, RejectInStoredLanguageWithStoredStart, RefuseInvalidToken [4], RefuseEmptyToken. Also `decision-page.spec.ts`. |
| RULE-038 | TokenValidationFixture: RequireToken [5], AcceptOnlyConfiguredSettings [5] |
| RULE-039 | CustomerCardFixture: ShowMedicalFieldsToAnyStaff |
| RULE-041 | LoginFixture: CreateUsersAnonymouslyInDebug (Debug), HideUserCreationInRelease (Release). Both configurations are run. |
| RULE-042 | LoginFixture: RefuseWrongPasswordAndAudit (a 400 commits). No NotFound path leaves pending changes. |
| RULE-044 | CustomerCardFixture: ListApprovedAndPerformedVisitsOnly, SeedFourStatusesWithFixedIds. OnlineBookingFixture: StoreRequestEndingAfterDuration, StoreRequestInVisitorLanguage [3]. |
| RULE-045 | OnlineBookingFixture: StoreRequestInVisitorLanguage [3] (en, ru, and de stored as sr) |
| RULE-046 (fixed in Phase 5) | BookingNotificationFixture: EmailOwnerBeforeCustomer, KeepBookingWhenCustomerEmailFails |
| RULE-047 | AppointmentDecisionFixture: IgnoreSecondAnswer, KeepRequestPendingWhenEmailFails |
| RULE-048 (extra) | AppointmentDecisionFixture: KeepRequestPendingWhenEmailFails |
| RULE-049 | EntryLifecycleFixture: CreateApprovedSerbianAppointment, CreateNothingForUnknownClient |
| RULE-049 (extended 2026-12-16: new client from the calendar) | EntryLifecycleFixture: CreateNewClientWithEntry, MoveEntryToNewClient, FindNewClientWithoutEmailInSearch. CalendarEntryValidationFixture: RejectIncompleteNewClient [4]. Also `client-selection.spec.ts`. |
| RULE-050 | EntryLifecycleFixture: KeepRequestRequestedForChosenClient |
| RULE-052/053 (extra) | RescheduleFixture: EmailOldAndNewTimeInSerbian, PublishNoEventForNotesOnlyEdit |
| RULE-054 | EntryLifecycleFixture: DeleteAppointmentWithoutEmailingClient, NotFindUnknownEntryToDelete |
| RULE-056 | CustomerCardFixture: AddPerformedKeepListedDeleteRest. The calendar-entry cascade is SQL-only and not asserted. |
| RULE-007, 009, 010, 011, 015 (extra, browser) | `calendar-date.spec.ts`, `working-week.spec.ts`, `money-synchronization.spec.ts`, `treatment-selection.spec.ts`, `calendar-time-slots.spec.ts`, `time-interval.spec.ts`, `money-formatter.spec.ts`, `money.spec.ts` |

**DELTA-007 pins:** `type-selector.spec.ts` and `hamburger/button.spec.ts`. One event per action reaches the parent today, plus the hamburger's initial `false` on creation.

## Differences after Angular 22 (Phase 4, to be accepted by the approver)

- **Unit specs 136 → 132.** Four specs pinned the duplicate `xChange` output of `TypeSelector` and `HamburgerButton` ("exposes one … output", "fires both the model and the explicit output"). The cleanup binds both through `model()` alone, so that output no longer exists. The parent-facing specs stay and pass.
- **The hamburger no longer sends its initial `false`.** `received` after 0 clicks is `[]` instead of `[false]`. `menu.ts` already starts `showMobileMenu` at `false`, so the visitor sees no change (checked in a browser at 390 px).
- **SSR: `description` on the 9 request-sent pages is `""` instead of `null`.** Angular 22 writes the empty meta description as `content=""`, Angular 20 as a bare `content` (production, 2026-12-05); both are the empty string. The snapshot now reads a bare attribute as `""`, so the old output would record the same value.

## Differences after the known-bug fixes (Phase 5, intended)

Every change below was decided in the brief's §7 and is pinned by a test written before the code changed. API tests: 87 → 94.

- **RULE-019:** a 20:15 or 20:45 online start is now 400 (two new rows: 20:00 accepted, 20:15 rejected).
- **RULE-021:** "0641234567abc" and "abc+38164123456" are now 400 on bookings and client cards.
- **RULE-023:** a new or moved entry on a Sunday or a NonWorkingDay date is now 409 (`AcceptSunday` removed, `ClosedDayFixture` added). The entry dialog's 409 message now reads "Termin se preklapa sa postojećim terminom ili je dan neradan. Izaberite drugo vreme."
- **RULE-046:** a failed customer email no longer undoes the booking: the visitor gets 200 and the booking is stored. Emails go out after the commit, from the event queue, so test helpers that read emails right after booking (`PublicSite.Attempt`, `RequestStored`) now drain the queue first.
- **RULE-006:** stored entry and client-card times are UTC instants of Belgrade time, not wall-clock time at a zero offset (`PlacedAppointment.OnCalendar`, `StoredVisit` expectations). Online requests store the same values as before on a Belgrade host. Migration `20261205234034_StoreAppointmentTimesAsUtcInstants` was run Up and Down on a scratch SQL Server 2022 database (2026-12-06) with a winter entry, a summer entry made from a request, a request without an entry, a whole-day card visit and an entry without an end on the 29 March change-over day. Up moved them to 13:00Z, 12:00Z, unchanged, 2026-10-31T23:00Z–2026-11-01T22:59:59.9999999Z and 09:00Z; Down restored every row exactly.

## Differences after the security hardening (2026-12-12, intended)

The owner chose these on 2026-12-12 (`SECURITY_FINDINGS.md`, "Hardening after the uplift"):
- **SEC-005 / RULE-037:** the owner's links open `sr/odluka-o-terminu` with a signed token in the fragment. `POST api/appointment/decision/preview` previews it and `POST api/appointment/decision` decides, both with the token in the body (204, or 404 for an expired, forged, altered or malformed token, 409 when already decided or the client's email failed). The 302 redirects are gone, and the date in the client's email is the stored start in the client's language (`TakeConfirmationDateFromQuery`, `RefuseLinkWithoutDate` and `ShowErrorPageForUnknownRequest` removed).
- **SEC-006 / SEC-007:** a Host outside `AllowedHosts` gets 400, and CORS answers only the `Site:Url` origin (`SiteBoundaryFixture`).
- **SEC-008:** login, booking and the decision link answer 429 beyond their per-address limit (`RateLimitFixture`), and the site shows the new "previše zahteva" error page for it (`error.spec.ts`). The test host raises the limits so no other fixture is throttled; an unusable limit stops the host at startup (`RateLimitConfigurationFixture`).
- **SSR matrix:** the client-rendered `odluka-o-terminu` route and the `previše-zahteva` error page add 12 cases each (240 in all), recorded with `npm run test:ssr:record`; no existing case changed.

## Differences after the Low findings (2026-12-13, intended)

- **SEC-017:** every SSR case also records `inlineScriptHashes`, the hashes of the scripts the page runs inline (three distinct ones, on the 54 server-rendered pages and the 99 other HTML answers). No other field changed in the re-record. A second SSR test holds `script-src` in `Site/Gmf.Marush.Care.Api/web.config` to exactly their union.

## Known limits of this baseline

- **EF Core InMemory, not SQL Server** (owner's choice; SQLite cannot translate the `DateTimeOffset` comparisons). There is no collation, no `decimal(10,2)` or max-length enforcement, LINQ runs in memory, and there are no SQL cascades for rows not being tracked. Matching and search that depend on collation (RULE-032, RULE-036 case) are pinned only for exact-case input.
- **Captcha Production path** and real SMTP are not exercised. Email is captured from `EmailClientStub` by a recording decorator.
- **ICU:** the working-week labels and admin money formatting come from Node's ICU (78.3), so a Node change could move those specs (watch in Phase 2).
- **SSR baseline uses an unreplaced build:** pages carry the `_-_-applicationUrl-_-_` canonical token, as the CI build does before deploy-time token replacement.

## Findings the harness surfaced (not yet in BUSINESS_RULES.md)

1. **RULE-004:** the money message is formatted in the request culture (English digits inside a Serbian sentence for `Accept-Language: en`).
2. **RULE-045:** an unsupported `Accept-Language` (for example `de`) is stored as `sr`.
3. **RULE-036:** booking emails are lower-cased before matching, but client-card emails are stored as typed. Mixed-case card emails match only because of the SQL collation.
4. **RULE-023 (browser):** `TimeInterval` checks only order and duration; the closed-day rule (Phase 5) is enforced by the API only. 18:00–22:15 and 14:10–15:10 pass it; only the combobox options keep them out.
5. **RULE-009:** clearing the money field resumes following the total only on the next change to the treatment total.
6. **RULE-015:** the money pipe has no decimal handling (`1234.5` → `"1.234.5"`); the admin formatter rounds instead.
7. **SSR metadata:**
   - `request-sent` renders an empty title and description.
   - `klijent-obavešten` keeps the default metadata, and its slug is untranslated in every locale.
   - The public gallery is client-rendered.
8. **`EmailClientStub`** names pickup files by `DateTime.UtcNow.Ticks`, so two emails in one tick overwrite each other (dev/test only).
9. **DELTA-007 premise corrected:** one event per action, not two. See the correction in `DELTA_CATALOG.md`.
