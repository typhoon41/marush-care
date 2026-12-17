# Owner decisions

Behavior that looks like a bug or a gap but is intended. The salon owner decided each one; change it only with a new
decision, never as a drive-by fix. The tests pin most of them.

## Booking and calendar

- **Prices and durations live in the browser.** The treatment catalog is part of the Angular app, and the booking
  endpoint stores the `Sum` and `Duration` it is sent without checking them against the catalog (it only bounds the
  sum). The owner confirms every online request before it counts.
- **Home-page promotions are display-only.** Their prices and end date are hardcoded and updated by hand; they never
  change a booking total.
- **A returning client is matched by email and phone together,** or by phone alone when the stored client has no email
  (one created from the calendar entry dialog), who then keeps the email booked with. Anything else creates a new
  client, and on a match the stored name wins over the submitted one.
- **Back-to-back entries are allowed; overlapping ones are not** (409). The overlap check applies to entries staff
  save in the calendar, not to online requests.
- **A non-working day blocks admin entries, not online booking.** Online requests stay open on a `NonWorkingDay` note
  date. A date holds one note per type, and a later save replaces it.
- **Deleting a calendar entry hard-deletes its appointment,** online requests included, without emailing the client
  and without keeping a cancelled status.
- **Saving the client card rewrites the client's history:** every appointment of that client on a date the card no
  longer lists is deleted, whatever its status. A listed visit keeps its status and takes the card's description; a
  newly added one is created as Performed.
- **Events are best effort.** Reschedule emails and successful-login audits go out after the commit on a background
  worker (a failed login, which commits nothing, publishes its audit itself); an event lost to a restart is an accepted
  risk (no outbox).

## Security

- **Captcha rejects only an invalid token with a score below 0.25** (both conditions), and only in Production.
- **Every signed-in user sees everything.** There are no roles: all staff may read and change every client, health
  fields included.
- **The admin JWT stays in `localStorage`** and lives long, so staff on trusted devices don't sign in again. The CSP
  (inline scripts allowed only by hash) limits the scripts that could read it.
- **Accounts are created only in DEBUG builds;** production has no endpoint for it.
- **The test site keeps the captcha bypass and Swagger.**
- **Failed logins log the username,** and logs are kept 30 days.

## Operations

- **Changing the JWT key invalidates pending decision links,** since they are signed with a key derived from it.
  Rotate it when no online request waits for the owner's answer; a deploy that keeps the key leaves the links working.
- **The CSP allows inline scripts only by hash** (`Site/Gmf.Marush.Care.Api/web.config`). After an Angular update,
  `npm run test:ssr` fails and names the hashes to put there. Inline JavaScript in a Google Tag Manager Custom HTML
  tag or custom JavaScript variable would be blocked.
