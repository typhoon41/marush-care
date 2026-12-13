# Rule reviews: marush

The person who knows the business reviewed the 22 flagged P0 rules from `BUSINESS_RULES.md` on 2026-11-27. Flagged means a suspected defect, an SME question or below-High confidence. **17 are Right, 5 are Wrong or not wanted, and 0 need discussion.**

The five rules first reviewed as Wrong (RULE-006, 019, 021, 023, 046) were known bugs, fixed in Phase 5 (2026-12-06) as decided in the brief's §7. Their rows now state the new behavior, which the tests pin; `RULE_REVIEWS.json` keeps the first verdict under `previous`.

Seven P1 and P2 rules with a suspected defect were decided on 2026-12-10. RULE-014, 020, 026 and 027 are fixed; RULE-013, 035 and 043 are kept as they are.

**Conflict resolved:** RULE-030 (captcha AND logic) is confirmed. The owner chose to drop SEC-001 from `security_remediation.patch` (2026-11-27).

RULE-037 (the decision link) was changed on 2026-12-12 when the owner chose how to close SEC-005.

Several Right verdicts keep behavior that the extraction flagged as a suspected defect: RULE-003, 033, 054 and 056. They are now the intended legacy behavior and must be preserved exactly.

| Rule | Verdict | When | Title | Note |
|---|---|---|---|---|
| RULE-001 | Right | 2026-11-27T19:01:52+00:00 | Online booking price is the sum of selected treatment prices |  |
| RULE-002 | Right | 2026-11-27T19:01:52+00:00 | Online booking end = start + summed duration, in Belgrade time |  |
| RULE-003 | Right | 2026-11-27T19:01:52+00:00 | Server accepts the browser's price and duration unchecked |  |
| RULE-006 | Right (fixed in Phase 5) | 2026-12-06T09:00:00+00:00 | Every appointment time is the UTC instant of its Belgrade wall-clock time | Fixed in Phase 5: every time is the UTC instant of Belgrade wall-clock time; existing rows migrated reversibly. |
| RULE-012 | Right | 2026-11-27T19:01:52+00:00 | Treatment prices and durations are fixed in the browser |  |
| RULE-013 | Right (kept) | 2026-12-10T09:00:00+00:00 | Home-page discount prices are hardcoded with a fixed end date | Kept: promotions stay display-only and are updated by hand (decided 2026-12-10). |
| RULE-014 | Right (fixed) | 2026-12-10T09:00:00+00:00 | Client-list pagination: defaults, page count, 3-page window, page and size limits | Fixed 2026-12-10: page below 1 or size outside 1-100 is refused with 400. |
| RULE-017 | Right | 2026-11-27T19:01:52+00:00 | Online booking window: today to the same day next month, weekdays only |  |
| RULE-019 | Right (fixed in Phase 5) | 2026-12-06T09:00:00+00:00 | Online start time 12:00–20:00 on quarter hours, as the form offers | Fixed in Phase 5: the last online start is 20:00 on the server, matching the form. |
| RULE-020 | Right (fixed) | 2026-12-10T09:00:00+00:00 | Booking name, surname and email are required and at most 100 characters | Fixed 2026-12-10: a blank name, surname or email is refused with 400 instead of a 500. |
| RULE-021 | Right (fixed in Phase 5) | 2026-12-06T09:00:00+00:00 | Phone must be a whole Serbian mobile or international number, max 16 characters | Fixed in Phase 5: the server regex is anchored like the browser regex. |
| RULE-023 | Right (fixed in Phase 5) | 2026-12-06T09:00:00+00:00 | Admin entry: 11:00–22:00, 15-minute grid, at most 4 hours, never on a closed day | Fixed in Phase 5: new or moved entries are refused on Sundays and NonWorkingDay dates; past dates stay allowed. |
| RULE-026 | Right (fixed) | 2026-12-10T09:00:00+00:00 | Client record field requirements | Fixed 2026-12-10: each client email is capped at 100 characters with a 400. |
| RULE-027 | Right (fixed) | 2026-12-10T09:00:00+00:00 | Client comments and remarks: at most 4,096 characters, in the form and on the server | Fixed 2026-12-10: the owner chose 4,096; the client form now matches the server and the database. |
| RULE-030 | Right | 2026-11-27T19:01:52+00:00 | Captcha verdict: rejected only if the token is invalid AND the score < 0.25 | Confirmed as current behavior. Owner chose to drop SEC-001 from the security patch (2026-11-27). |
| RULE-031 | Right | 2026-11-27T19:01:52+00:00 | Admin login: password-hash check, audit on success and failure |  |
| RULE-033 | Right | 2026-11-27T19:01:52+00:00 | Slot conflict: no overlap, back-to-back allowed (admin entries only) |  |
| RULE-035 | Right (kept) | 2026-12-10T09:00:00+00:00 | One note per date per type (a later save overwrites) | Kept: online booking stays open on a NonWorkingDay (decided 2026-12-10). |
| RULE-036 | Right | 2026-11-27T19:01:52+00:00 | Returning client matched only when both email and phone match |  |
| RULE-037 | Right (changed) | 2026-12-12T09:00:00+00:00 | Decision link: signed, expiring token, decided only on the site's confirmation page | Changed 2026-12-12 by the owner (SEC-005): signed token, confirmation page, date from the database. |
| RULE-038 | Right | 2026-11-27T19:01:52+00:00 | JWT: signed, bound to issuer and audience, expires after configured minutes |  |
| RULE-039 | Right | 2026-11-27T19:01:52+00:00 | Client and calendar APIs accept any logged-in user (no roles) |  |
| RULE-041 | Right | 2026-11-27T19:01:52+00:00 | Admin user creation exists only in DEBUG builds |  |
| RULE-042 | Right | 2026-11-27T19:01:52+00:00 | Database commit condition per request |  |
| RULE-043 | Right (kept) | 2026-12-10T09:00:00+00:00 | Events dispatched after commit, in the background, best effort | Kept: losing queued events on a restart is an accepted risk; no outbox (decided 2026-12-10). |
| RULE-046 | Right (fixed in Phase 5) | 2026-12-06T09:00:00+00:00 | A booking is saved first; both notification emails follow the commit | Fixed in Phase 5: the booking is committed first, then both emails are sent; a failed email is logged and the booking stays. |
| RULE-050 | Right | 2026-11-27T19:01:52+00:00 | Placing an online request on the calendar keeps its status |  |
| RULE-054 | Right | 2026-11-27T19:01:52+00:00 | Deleting a calendar entry hard-deletes its appointment silently |  |
| RULE-056 | Right | 2026-11-27T19:01:52+00:00 | Saving the client card marks history visits Performed and deletes other appointments |  |
