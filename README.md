# Welcome to "Marush: Space of Care" project!

Purpose of this project is to hold source code for Marush: Space of Care beauty salon (https://marushcare.com).

# Running Marush locally

Everything runs from the .NET Aspire host (`Gmf.Marush.Care.Host`): a SQL Server container, the API and the Angular app. No local SQL Server and no user secrets are needed.

## Prerequisites

* .NET 10 SDK, with Visual Studio or VS Code
* Node.js 26 LTS (with npm)
* Docker Desktop, running before you start the host
* Aspire CLI 17 (PowerShell): `irm https://aspire.dev/install.ps1 | iex`. Aspire 17 runs its orchestrator and dashboard from the CLI's bundle, so the host doesn't build without it. Restart Visual Studio and terminals afterwards so they pick up the new `PATH` (`aspire --version` should print 17.x). A CLI installed as a .NET tool isn't detected, because the build looks for `aspire.exe` on `PATH`.
* `dotnet tool install --global dotnet-ef`, only if you author migrations

## First run

1. Start the host: set `Gmf.Marush.Care.Host` as the startup project and press F5, or run `dotnet run --project Gmf.Marush.Care.Host`. The first run downloads the SQL Server image, which takes a few minutes. If Visual Studio reports build errors, don't accept "run the last successful build": that runs stale binaries.
2. The Aspire dashboard opens at https://localhost:17001. It starts the resources in order, each one waiting for the previous to be healthy:
   * `sql`: SQL Server container with the `MarushCare` database
   * `marush-care-api`: the API at https://localhost:7251 (Swagger at `/swagger`). In Development it applies all pending migrations and seeds the database if it has no users yet, before it reports healthy.
   * `marush-care-app`: installs the npm packages, then serves the Angular dev server at http://localhost:4200

## Seeded data

| What | Details |
|---|---|
| Admin login | `admin@marushcare.local` / `Marush!2026` |
| Clients | 8 clients with phones, emails, diagnoses, allergies and notes |
| Calendar | Visits performed in the last three weeks, approved entries this week and next week |
| Online requests | Pending and rejected bookings, shown in the calendar as public appointments |
| Notes | A weekly note, a daily note and a non-working day |

Visits are placed relative to the week you first seed in. To reseed with current dates, reset the database (see below).

## Development configuration

* **Database**: the `sql` container is persistent and keeps its data in a Docker volume, so it survives host restarts. The sa password is generated on the first run and stored in the host's user secrets as `Parameters:sql-password`.
* **SSMS / Azure Data Studio**: connect to `127.0.0.1,14330` as `sa` with that password, or copy the connection string from the `sql` resource in the dashboard.
* **JWT key**: generated on the first run and stored in the host's user secrets as `Parameters:jwt-key`. Issuer, audience and token lifetime come from `Site/Gmf.Marush.Care.Api/appsettings.Development.json`.
* **Emails**: no mail is sent. Every email is written as an `.eml` file to `C:/Temp/Marush/Emails`.
* **API logs**: `C:/Temp/Marush/Api/`, and in the dashboard.
* **Captcha**: skipped outside Production.

Need a real mailbox or other settings? API user secrets still override `appsettings.Development.json` (e.g. `Smtp:UsePickupDirectory=false` plus `Smtp:Server`, `Smtp:Port`, `Smtp:Username` and the Entra ID app in `Smtp:Application:TenantId`, `ClientId`, `ClientSecret`; mail is sent with OAuth, not a password). How the deployed environments send mail, how to renew the Entra client secret before it expires, and what the SMTP errors mean: [Deployment/EMAIL.md](Deployment/EMAIL.md).

## Reset the database

Stop the host, delete the `sql` container and its volume from Docker Desktop (the container's name starts with `sql-`, the volume's name ends with `-sql-data`), then start the host again. It recreates the database, migrates it and seeds it.

## Troubleshooting

**The host fails after 2 minutes with `TimeoutRejectedException` in `KubernetesService.EnsureKubernetesAsync`.** Visual Studio or the terminal is running as Administrator. Aspire's orchestrator (DCP) refuses to write its files from an elevated process and exits, and the host then times out waiting for it. Start Visual Studio (or the terminal) without "Run as administrator", and check that its shortcut or `devenv.exe` has no "Run this program as an administrator" compatibility setting.

## Code analysis

`Deployment/code-analysis.yml` runs the shared [toolkit analysis](https://github.com/typhoon41/toolkit/blob/main/analysis/README.md) on a schedule. Findings are in [GitHub code scanning](https://github.com/typhoon41/marush-care/security/code-scanning), and each Azure DevOps run has a summary, the test coverage and the other reports. The one-time setup is in [ADOPTING](https://github.com/typhoon41/toolkit/blob/main/analysis/docs/ADOPTING.md).

## Migrations

See [MigrationCommands](Site/Gmf.Marush.Care.Infrastructure/MigrationCommands.md).
