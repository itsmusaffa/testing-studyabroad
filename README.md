# StudyAbroadSystem

An **early, unverified prototype** built with ASP.NET Core 8 MVC and SQLite. The catalogue contains fictional sample institutions, programmes, scholarships and mentors. It is not advice and must not be used as a source of real-world information. It is not production-ready. .NET 8 reached end of support on 10 November 2026; use a supported runtime before production.

## Prerequisites

- .NET 8 SDK, including the ASP.NET Core runtime.
- NuGet access to restore the EF Core SQLite and ASP.NET Core Identity EF Core packages.
- A new local SQLite database path. Never run initialisation on a database containing data.

From a terminal in the repository root:

```powershell
dotnet restore .\StudyAbroadSystem\StudyAbroadSystem.csproj
dotnet build .\StudyAbroadSystem\StudyAbroadSystem.csproj
cd StudyAbroadSystem
dotnet run -- --init-demo
dotnet run
```

Follow the local URL printed by the application. `--init-demo` atomically refuses an existing database file and uses EF Core `EnsureCreated` to create a **new** local demo database with eight countries, 24 entirely fictional universities, 48 fictional programmes, 24 fictional scholarships and eight fictional mentors. It creates four role records but no demo user accounts. This is not a migrations-based deployment strategy. Back up existing data and obtain approval before any future migration. If initialisation fails, it may leave a partially created file; inspect it before doing anything further. SQLite files are ignored by Git.

## Email configuration

Authentication and antiforgery cookies are configured to require HTTPS even in development; plain HTTP sign-in and forms are not supported. Dynamic endpoint responses are intended to use `Cache-Control: no-store` because the shared layout can contain account-specific navigation; this does not erase previously stored copies and has not been verified through HTTP. Static files and HTTPS redirects handled earlier in the pipeline are not covered by that policy. Use a properly configured trusted HTTPS endpoint. A TLS-terminating reverse proxy needs a separately reviewed trusted-proxy/forwarded-header configuration; none is enabled automatically, and trusting arbitrary forwarded headers is unsafe. These cookie changes have not yet been exercised through HTTP. Registration is disabled until Gmail SMTP configuration and a canonical HTTPS origin are present. Supply `Smtp__Username`, `Smtp__Password`, `Smtp__From`, and `App__PublicOrigin` (for example, the actual trusted HTTPS origin of your isolated local environment) as environment variables or .NET user-secrets; never commit credentials. Gmail may require an app password. Public origin must be an HTTPS origin without a path or query. Do not supply secrets in chat. The code includes confirmation, resend and password recovery, but has **not** been built or tested with Gmail or HTTP. SMTP failure can leave an unconfirmed account; the resend action is intended to recover it. Do not use real accounts or sensitive data with this prototype.

## What works in the code

The project contains sample catalogue browsing, country filtering, institution details, mentor listing, an initial Identity registration/confirmation/sign-in/sign-out flow, preliminary authenticated profiles, shortlist and comparison, document metadata, a personal planning board, in-app notifications, and an application tracker for self-reported records. These features have **not been built or executed in the current environment**. The source now specifies a Student role for student actions and assigns that role server-side to new registrations. This has not been verified through the HTTP pipeline. Source for opt-in tutor and alumni profiles, admin-controlled alumni verification, alumni experiences, connection requests and participant-scoped messages, session requests, and limited Admin role grants has synthetic harness coverage; end-to-end behavior is not verified. Student, Tutor, Alumni and Admin role enforcement has not been verified over HTTP. The UI labels sample data. Catalogue searches show at most 100 results; tutor and alumni directories have paged search results.

The profile, shortlist, application-tracker, document metadata, planning, practice, fictional SOP draft and review, tutor, booking, alumni, experience, connection, message, notification and audit tables and account recovery fields exist only in the current EF model. The fictional student profile also has optional subject, study-level and preferred-country fields, a per-creation key and a revision column in the current model; it is self-reported and not an admissions assessment. Source for confirmed owner-only profile deletion is present but unverified; it does not delete the account, other records, downloads or backups. **An existing database created before those models were added will not be upgraded by `EnsureCreated`.** Do not reset or overwrite it. A reviewed migration/baseline plan, backup, and separate approval are required before changing existing data.

The current practice model includes a `Revision` column which existing databases do not acquire automatically; do not access older databases without a separately approved migration plan and backup.

The SOP draft source stores **fictional text only**. Do not enter real statements or personal information. It does not submit drafts to institutions or provide verified evaluation. A student may explicitly invite a tutor for in-app fictional feedback and revoke access; this source is unverified and no payment or email is sent. Confirmed draft deletion removes its in-app review history but cannot remove copies, downloaded files or backups. The review table requires a separately reviewed migration for existing databases.

## Security header scope

The source sets a restrictive same-origin Content Security Policy for local scripts, styles and forms, without a framing restriction. This is unverified in browsers and does not replace output encoding or authorization. Preview embedding and deployment framing require separate review. Any future sandbox checkout or external resource may require a reviewed policy change; do not weaken it blindly to make payments work.

## Important gaps

A small executable test harness is provided. The owner reported a successful Windows `net8.0` target build and 85/85 synthetic checks on commit `277e0d7` using SDK 11.0.101; at earlier commit `a0abb2b`, a separate new fictional demo database initializer also reported success. These results do not cover the HTTP pipeline, actual Gmail or SSLCommerz, browsers, production security, concurrent app requests, migration or older databases. No migrations are provided. Demo accounts, comprehensive operational security auditing, external application submission or verification, email/push notifications, meeting links and payments are not implemented. Fictional in-app messages on accepted tutor sessions have synthetic controller checks but remain unverified through HTTP, browsers and concurrent use. Accepted student–alumni connections have unverified participant-scoped messages, sender-confirmed deletion and a text download of at most the latest 200 messages. After disconnection, participants cannot access the full conversation, but any signed-in former participant can review and delete their own retained sent messages. Copies, notifications and backups remain outside the deletion action. The source includes a searchable local FAQ page and site-wide search panel, a theme switch, in-app notices, limited Admin role grants and constrained role removal, opt-in alumni connections and tutor session requests; these remain incompletely tested and require HTTP, browser and security verification. The application tracker stores the student’s own status reports and never contacts institutions. The new verification and recovery code includes per-account cooldowns and attempt limits, but these have not been verified or security-reviewed end to end. The planning board stores user-entered reminders only; it does not verify eligibility, review documents or SOPs, upload files, submit applications, or establish admissions outcomes. Security controls and the SMTP flow require review and end-to-end testing; no production-readiness claim is made. Before any public deployment, use a supported .NET version, establish durable data protection keys, configure host restrictions and HTTPS, perform a security review, and implement/test the missing workflows.

See [PROGRESS.md](PROGRESS.md) for the phase status and limitations, [the sandbox and existing-data safety plan](docs/phase-12-sandbox-and-data-safety.md), and the [legacy SQLite assessment](docs/legacy-sqlite-assessment.md) for outstanding payment, testing and migration decisions.


## Visual-only homepage preview

When the .NET SDK is unavailable, `python tools/visual_preview.py` serves a **local visual-only** rendering of the actual homepage view and local CSS/theme script. It does not start ASP.NET or connect accounts, a database, email or payments; non-home links show a preview-only notice. The preview listens on `0.0.0.0:4173` by default for isolated sandbox preview use and has no authentication: do not expose it publicly or use it for real data. In a regular browser on the same machine the local address is `http://localhost:4173`; this address is not suitable for a remote browser or production. Stop it with Ctrl+C. This preview is not an application, browser-accessibility or security test.

## Local automated checks

A small console test harness is intended to exercise selected controller ownership and planning logic, demo seed data and SQLite constraints using an isolated in-memory SQLite database with synthetic users. It does not exercise the HTTP authentication or antiforgery pipeline, Gmail, payments, accessibility or full user journeys. Run from the repository root:

```powershell
dotnet run --project .\StudyAbroadSystem.Tests\StudyAbroadSystem.Tests.csproj
```

The harness needs a compatible SDK and package restore; it has not been run in the authoring environment. The owner reported 85/85 on Windows at `277e0d7` (SDK 11.0.101, `net8.0` target). An optional, separate Node.js check for the theme logic can be run with `node .\StudyAbroadSystem.Tests\theme.test.js`; it does not test browser rendering or accessibility. It is not evidence that the application compiles or that any security control works end to end.

The optional legacy-backup preflight uses Python's standard library and is described in the [legacy SQLite assessment](docs/legacy-sqlite-assessment.md). Its synthetic-only checks can be run separately with `python StudyAbroadSystem.Tests/legacy_sqlite_preflight_test.py`. It is not a migration or a substitute for a verified backup and restore, and must not be run on owner data without the documented scope and approval.


## Non-production roles and sessions

The new-database demo initializer creates roles but no accounts. A new registrant receives only Student access and must confirm their email. For an **isolated development database only**, an owner can explicitly bootstrap the first Admin after confirming a synthetic account: set `ASPNETCORE_ENVIRONMENT` to `Development`, set `Bootstrap__AllowNonProduction` to `true` and `Bootstrap__AdminEmail` to that confirmed account, then run `dotnet run -- --bootstrap-demo-admin` from the application project directory. The command is disabled outside Development, does not verify an account, refuses if any Admin exists, and writes an audit entry. It is untested. Never point it at your older project or a real-user database. No bootstrap value is stored in the repository.

An Admin may grant Tutor or Alumni to confirmed accounts; self-service registration cannot choose roles. Constrained Tutor/Alumni role removal exists in the prototype; further Admin provisioning and admin deactivation workflows are not implemented. Tutors and alumni must opt into directory visibility. Student session requests use UTC and a user-entered duration; tutors can accept or decline, and the acceptance source attempts to reject overlap with accepted sessions. A student reschedule releases a previously accepted slot and returns it to pending. No session emails, meeting links, real-time availability calendar, payment or push notifications are provided; fictional in-app session messages are limited to accepted bookings and remain unverified; in-app notices are source-only and unverified. A tutor's optional BDT rate is entered by the tutor, not a seed price. Payment is not implemented; do not collect money through the application. All rules, authorization, concurrency, data privacy and UI remain unverified.

### Fictional session-message storage

The current EF model includes `BookingMessages` and a conversation version on bookings and messages. The owner reported a successful Windows build and synthetic harness at `277e0d7`, but HTTP, privacy and concurrency behavior remain unverified: do not use real data or rely on its authorization, concurrency or deletion behavior. Rescheduling is intended to separate earlier messages from a subsequently accepted session; old messages remain stored, and senders can manage their own while signed in, including after role removal. Deletion cannot remove notices, copies or backups. A generic in-app notice is intended for the other participant and does not contain message text; no message email is sent. Message, version and transaction behavior are unverified. Databases created before these model changes lack the required table or columns; **do not initialise, migrate, reset or point this version at an existing database without a separately approved backup and migration plan**.
