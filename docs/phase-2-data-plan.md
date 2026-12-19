# Phase 2: data-model and migration safety plan

Status: **partial and unverified**. No project database has been created, opened, migrated, backed up or modified during this phase. An isolated Python in-memory SQLite database was used only to check the display-name SQL expression; it contained synthetic strings and ceased to exist when the process ended. The .NET SDK and EF migration tooling are unavailable in this environment. There are no existing migrations or model snapshot in the repository. No schema change has been applied.

## Current baseline

The project uses ASP.NET Core Identity with EF Core and SQLite. `Program.cs` creates a new database only when explicitly invoked with `--init-demo`; it uses `EnsureCreated`, not migrations. The seeder contains fictional institutions, programmes, scholarships and mentors and real country names. No demo accounts are seeded. The current repository has no database file detected by a filename search; this does not establish whether an owner has databases elsewhere.

## Model foundation added in this phase

- `StudentProfile` is keyed by Identity user ID, with a required display name; one profile can exist per user. A SQLite check constrains the trimmed display name to 1–100 characters. Server-side validation must still reject unsuitable Unicode whitespace and enforce any future content rules. No sensitive personal fields have been added.
- `UniversityShortlistEntry` connects an Identity user to a university. A unique `(UserId, UniversityId)` index is intended to prevent duplicate university bookmarks for one user. Its timestamp is populated by server code; future request models must not permit the client to set it.
- Both user relationships and the university relationship specify `Restrict` deletion. This deliberately avoids silently cascading deletion of student data; a documented retention/deletion workflow is still needed.
- Preliminary profile and shortlist controllers and views derive the user ID from the authenticated principal and include ownership filters; they are unbuilt and untested through HTTP. A student-specific role policy has not been implemented. Foreign keys and unique indexes do not provide authorisation.
- All constraints, foreign-key enforcement, SQLite behaviour, schema shape and compilation remain **untested**. EF validation attributes are not a substitute for server validation; SQLite does not enforce every declared maximum length on its own.

## Deferred design decisions

Programme-level shortlist/comparison, applications and statuses, eligibility rules, document metadata/retention, tutor rates and bookings, alumni privacy, administrative actions and payment state all require business rules and security review before their schema is finalised. In particular, do not infer an hourly rate or payment amount from fictional mentor records. Do not add uploaded document contents or real student data to demo records. Agree role provisioning and state transitions before implementing them.

## Migration and data safety

1. Before making schema changes to an existing database, identify its exact path, owner, application/schema version and whether it was produced by `EnsureCreated`. Do not assume that the absence of a file in this checkout means no data exists elsewhere.
2. Explain proposed schema changes and rollback/data-retention effects; obtain separate approval. Create and verify a consistent backup appropriate for SQLite, including safe handling of active connections and WAL state. Never copy only a live main database file and assume it is a complete backup.
3. Obtain approval for a compatible `dotnet-ef` tool and EF Core Design package if needed; neither is currently in the project. Install or use them only after approval. Generate a migration and inspect both its up and down operations, constraints and SQL before use. Do not add unreviewed migration history or run automatic migrations at startup.
4. `EnsureCreated` databases have no EF migration history. Do not simply run an initial migration against such a database: it may try to recreate existing tables. Design and test an explicit, non-destructive baselining or data-copy procedure on an approved disposable **copy**, compare row counts and representative synthetic records, and verify restoration from backup. Existing data, Identity keys and schema may vary; decide the procedure only after inspecting the actual database.
5. First test on an explicitly approved, isolated disposable database/copy. Verify uniqueness, check constraints, foreign keys, non-cascading deletion, upgrade and rollback. SQLite may rebuild tables for some alterations, and a down migration may be destructive: review generated SQL and do not rely on rollback to restore data.
6. Only after evidence and specific approval, apply the reviewed change to an existing database with a verified backup and a recovery plan. Never delete or reset a database to make a migration pass.

For a *new* demo database, the current opt-in `--init-demo` path will use whatever model is present when run. It refuses an existing target file, but the path and potential partial-initialisation behaviour must still be reviewed and tested before use. It is not an EF migrations baseline.

## Isolated test harness

`StudyAbroadSystem.Tests` includes executable checks that create only an in-memory SQLite database, explicitly enable foreign keys, and exercise EF-created tables with synthetic users and fictional catalogue data. They cover seed counts and sample labels, profile checks, owner foreign keys, restricted owner deletion, shortlist uniqueness and owner isolation. These checks have not been built or run because the .NET SDK is unavailable. They use `EnsureCreated` and are **not migration, upgrade, rollback, HTTP authorisation or real SMTP tests**. The production/demo connection string is not used.

## Acceptance checklist

- [x] Proposed minimum profile and university-shortlist model documented; unimplemented roles and business rules identified.
- [x] No database operation or destructive migration performed in this phase.
- [ ] Build and EF model creation verified on the requested .NET SDK.
- [ ] Migration and snapshot created with approved tooling, then reviewed.
- [ ] Existing `EnsureCreated` data migration/baseline strategy tested against an approved disposable copy.
- [ ] Constraints, uniqueness, relationships, deletion and rollback verified with actual SQLite.
- [ ] Ownership, authorisation, privacy, retention and audit behaviour implemented and tested.
- [ ] All in-scope domain entities, validation rules and seeding reviewed against agreed business rules.

## Later schema proposal: fictional tutor rate decisions

The current source also proposes `TutorRateDecisions`, an append-only ledger of administrator decisions for fictional sandbox planning, separate from tutor-entered profile rates. It has a restricted tutor-profile foreign key, an index and a range check; a null rate represents an explicit revocation. This is an unverified source change, not an applied migration or evidence that a real-world price is approved. The current administration page reads this new table, so an existing database without it is incompatible. Do not initialize, reset, migrate, or otherwise alter such a database without the separate reviewed plan, verified backup and approval described above. No migration has been generated or run. Payment initiation, price snapshotting, provider integration and callback validation are not implemented by this ledger.

## Later schema proposal: inert sandbox price snapshots

The current source proposes an additional `SandboxPriceSnapshots` table with restricted booking and rate-decision foreign keys, a unique opaque key, and bounded amount/rate/duration fields. This is only an inert record of server-derived fictional planning values, not a payment, entitlement, reservation or migration. Existing databases will not acquire this table via `EnsureCreated`; do not modify, reset or migrate them without a separately approved reviewed plan and verified backup. Payment lifecycle, staleness, cancellation/refund, snapshot retention and idempotency rules must be designed and tested before this table can support a payment flow.

## Later schema proposal: inert sandbox payment intents

Source now proposes `SandboxPaymentIntents`, with restricted booking/snapshot foreign keys and unique booking and transaction-ID indexes. No migration or existing database operation has been performed. The present conservative one-intent-per-booking rule has no release/retry mechanism and does not handle provider outcomes, callbacks, refunds or reconciliation; it is an unfinished design, not a payment system. Existing databases must not be modified without the separately approved reviewed migration plan and verified backup.

## Later schema proposal: sandbox validation evidence

Source proposes `SandboxValidationEvidence`, with unique intent and validation-ID indexes and a restricted intent foreign key. It is held only for reconciliation and is not a payment status, entitlement or settlement record. No migration or existing database operation has occurred. Existing databases must not be changed without the separately approved reviewed migration plan and verified backup; evidence retention, provider replay, cancellation/refund and reconciliation policies still require design and testing.
