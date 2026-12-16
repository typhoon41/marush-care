# Sending email: Exchange Online with OAuth2

Test and Production send through the salon's Microsoft 365 mailbox (bought through GoDaddy). Exchange Online refuses
SMTP passwords, so the API signs in with an **Entra ID app registration** (client credentials). It asks for a fresh
access token on its own (MSAL renews tokens about every hour), so only the **client secret** expires.

The settings live in the Azure DevOps Library groups **Test** and **Production** and are written into
`appsettings.json` (`Smtp` section) at deploy time:

| Variable | Value |
|---|---|
| `mailServer` | `smtp.office365.com` |
| `mailPort` | `587` |
| `mailUsername` | the mailbox that sends (and must hold the permission below) |
| `mailTenantId` | Entra → Overview → Directory (tenant) ID |
| `mailClientId` | Entra → App registrations → the app → Application (client) ID |
| `mailClientSecret` | the app's client secret (**secret** variable) |

A Library change reaches the server only with a deploy: rerun the environment's deploy stage after editing a group.

## Renew the client secret (before it expires)

Entra shows the expiry date under App registrations → the app → **Certificates & secrets**. A secret lasts at most
24 months. Put a reminder in your calendar a month before. Renewing with an overlap means mail never stops:

1. https://entra.microsoft.com → **App registrations** → the app → **Certificates & secrets** → **New client secret**.
   Pick the longest expiry, then copy the **Value** right away. Entra shows it only once, and you need the Value, not the Secret ID.
2. Azure DevOps → Pipelines → Library → **Test**: set `mailClientSecret` to the new value (keep it marked secret).
   Do the same in **Production**.
3. Rerun the latest pipeline run's **Deploy to Test** stage, book an appointment on test.marushcare.com and confirm
   the emails arrive. Then approve or rerun **Deploy to Production** and check there too.
4. Back in Entra, delete the old secret.

If the secret already expired, mail fails with `AADSTS7000222` (expired secret) in the API log. Follow the same steps.

## One-time setup (a new tenant, app or mailbox)

The secret is the only thing that expires. Repeat these steps only for a new app registration or a different sending mailbox.

1. **App registration** (entra.microsoft.com → App registrations → New registration, single tenant).
   API permissions → Add a permission → **APIs my organization uses** → *Office 365 Exchange Online* →
   **Application permissions** → `SMTP.SendAsApp` → **Grant admin consent**. Microsoft Graph's `Mail.Send` and
   delegated permissions do not work for this.
2. **Exchange Online PowerShell** runs on your own PC (the Exchange admin center has no console). Sign in as a Microsoft 365
   admin. On GoDaddy, the admin rights are granted in the Email & Office dashboard.

   ```powershell
   Install-Module ExchangeOnlineManagement -Scope CurrentUser   # once per PC
   Connect-ExchangeOnline -UserPrincipalName <admin address>

   # ObjectId: entra.microsoft.com → Enterprise applications (not App registrations) → the app → Object ID
   New-ServicePrincipal -AppId <client id> -ObjectId <enterprise app object id> -DisplayName "Marush SMTP"
   $servicePrincipal = Get-ServicePrincipal | Where-Object AppId -eq '<client id>'
   Add-MailboxPermission -Identity <mailUsername> -User $servicePrincipal.Identity -AccessRights FullAccess

   Disconnect-ExchangeOnline
   ```
3. **Authenticated SMTP** must be on for the mailbox: admin.microsoft.com → Users → Active users → the user → Mail →
   Manage email apps → **Authenticated SMTP**.
4. Allow 30–60 minutes for Exchange to pick up a new service principal or permission.

## When mail fails

The API logs `Appointment "<id>" is saved, but its owner/customer email failed` with the SMTP reply:

| Reply | Cause |
|---|---|
| `535 5.7.3 Authentication unsuccessful` | Exchange knows no service principal for the app, its ObjectId is the App registration's instead of the Enterprise application's, the app has no permission on `mailUsername`, or the change is under an hour old. See One-time setup, step 2. |
| `535 5.7.139 ... SmtpClientAuthentication is disabled` | Authenticated SMTP is off for the mailbox (step 3). |
| `535 5.7.139 ... basic authentication is disabled` | A password login was attempted; the deployed build predates OAuth. |
| `AADSTS7000222` / `AADSTS7000215` | The client secret expired / is wrong: renew it as above. |
| `555 5.5.2 ... gsmtp` | `mailServer` points to Gmail: set `smtp.office365.com` and redeploy. |
