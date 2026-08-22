# Backend

The backend centralizes household financial data and the business processes needed to import, organize, and interpret it. It supports cash flow, investments, mortgages, and additional financial areas as the application evolves.

## Architecture overview

The backend is a modular monolith with two independently runnable entry points:

- **Web API:** exposes financial data and accepts user-driven operations.
- **Engine:** uses Hangfire to execute imports, synchronization, calculations, and scheduled work asynchronously.

Both entry points use the same business capabilities and relational database. The database is the source of truth for financial information and processing state; Hangfire coordinates background execution.

The backend is the `PersonalFinance.slnx` .NET 10 solution. It contains `PersonalFinance.Api`, `PersonalFinance.Engine`, `PersonalFinance.Domain`, `PersonalFinance.Application`, and `PersonalFinance.Infrastructure`. SQL Server Express is the selected relational provider, using EF Core 10; Hangfire provides durable background execution. Package usage belongs in the consuming project, while package versions are managed centrally in `Directory.Packages.props`. `Directory.Build.props` enables the complete current .NET analyzer rule set and promotes every unsuppressed warning to an error for all production and test projects; narrowly scoped, documented exceptions live in `.editorconfig`. Six executable MSTest projects under [`tests`](tests/README.md) establish the Domain, Application, Infrastructure integration, API integration, Engine integration, and critical end-to-end test boundaries. Cash Flow implementation decisions are recorded in the [`technical design`](documents/cashflow-technical-design.md).

Cash Flow persistence uses `CashflowDbContext`, registered through `PersonalFinance.Infrastructure.DI`. Financial aggregates and normalized ownership/review records map to the `cashflow` schema; import batches, attempts, balance checkpoints, and transactional job intent map to `imports`. Database creation and upgrades remain explicit migration operations and are not performed by either host at startup.

Infrastructure registration also provides the Cash Flow repository and unit-of-work adapters. Transaction browsing uses bounded pagination with a stable ID tie-breaker, while balance, cash-flow, and category reports aggregate in SQL Server. Reports keep currencies separate, roll child assignments into their parent category, include valid uncategorized movements, and exclude transfers and review items from income and expense totals. SQL duplicate-key and row-version failures are translated into application conflict and concurrency outcomes.

Local import storage is registered separately with `AddLocalImportFileStorage(configuration)`. Infrastructure owns its strongly typed storage options, binding, and startup validation. The configured root must be outside the API web root in deployment. Uploaded bytes are first written to a non-readable temporary name and then atomically renamed to a generated GUID-based `.csv` reference; original filenames remain database metadata only. References containing paths or non-generated names are rejected, and deletion is idempotent. Completed imports and intentionally deleted failed batches trigger cleanup through their application workflows, while queued, processing, and failed imports retain their files.

Infrastructure registration includes built-in CSV strategies for ABN AMRO semicolon exports, Bunq comma-separated exports, and Revolut account-statement exports. Parsing is UTF-8/BOM-aware and quote-aware, normalizes dates, decimal signs, currencies, IDs, counterparties, references, IBANs, optional balances, and Revolut original-currency amounts, and returns row-local errors without constructing domain entities. Structurally unrecognized headers fail the batch with a readable error; malformed and zero-value rows continue into review handling.

`PersonalFinance.Engine` is an independently runnable generic host. It requires `ConnectionStrings:PersonalFinance`, uses the committed `Imports:StorageRoot` default unless overridden, configures Hangfire SQL Server tables in the `jobs` schema, and runs only the `imports` queue. A minutely Engine-owned recurring job claims up to 50 pending outbox rows; five-minute claim expiry recovers crashed dispatchers. Submission passes only the batch GUID. Import jobs have two automatic retries after the initial execution, and each retry re-queues the durable failed batch before invoking `ProcessImportService` again.

Both hosts commit portable, non-sensitive import defaults in their own `appsettings.json`. Supply sensitive and environment-specific configuration through environment variables, user secrets, or a deployment secret store; the required connection string is intentionally absent from committed settings and can be supplied as `ConnectionStrings__PersonalFinance`. Each consuming layer binds and validates its own strongly typed options during registration, and `ValidateOnStart()` prevents either host from starting with missing or invalid required configuration. Apply business migrations explicitly before starting the worker; Hangfire manages its own `jobs` schema.

`PersonalFinance.Api` is an executable minimal API rooted at `/api/v1/cashflow`. It exposes family-member, bank-account, category, transaction/transfer, import-status, and reporting resources. Queued uploads return `202 Accepted` and their status URI; manual transaction creation/deletion returns `405`. Errors use problem details with a stable `code` extension. OpenAPI JSON is available at `/openapi/v1.json`.

Transaction reads expose an opaque base64 concurrency token. Correction and review-promotion requests must return that token; stale row versions map to HTTP 409. Review validation messages are stored in normalized SQL rows, rehydrated by transaction queries, and removed durably when a successful correction promotes the transaction to valid.

The API requires `ConnectionStrings:PersonalFinance`. Its committed settings use the portable `data/imports` storage root and a 10 MiB `Imports:MaxUploadBytes` limit; deployments may override either non-sensitive value, and the upload limit must remain between 1 byte and 100 MiB. The API layer owns upload transport and dashboard-storage options while Infrastructure owns database and file-storage options. In Development, the API exposes the Hangfire monitoring dashboard at `/hangfire` using Hangfire's built-in local-request restriction. It registers read-only access to existing Hangfire storage, does not prepare the `jobs` schema, and never starts a Hangfire server, so schema preparation and execution remain Engine-owned. Start the Engine at least once before opening the dashboard for a new database. The dashboard is deliberately unmapped outside Development until operator authentication and authorization are implemented. Authentication and authorization are intentionally absent in V1, so both hosts must remain on a trusted internal network and must not be exposed directly to an untrusted network.

Failed imports retain their opaque file beneath `Imports:StorageRoot`; status responses expose sanitized attempt errors, never the storage path. `POST /api/v1/cashflow/imports/{id}/retry` re-queues a failed batch while attempts remain. `DELETE /api/v1/cashflow/imports/{id}` intentionally removes a failed batch and its retained file. Operators should use these routes instead of manipulating opaque files directly.

### SQL Server Express migrations

Local development currently targets the named SQL Server Express instance `.\\SQLEXP2022` with Windows authentication. Supply the actual connection string through host configuration when the hosts are implemented; do not commit credentials or machine-specific database names.

Run explicit migrations from `src/backend`:

```powershell
dotnet ef database update --project PersonalFinance.Infrastructure/PersonalFinance.Infrastructure.csproj --connection "<SQL Server connection string>"
```

Generate a reviewed migration only after changing the persistence model:

```powershell
dotnet ef migrations add <MigrationName> --project PersonalFinance.Infrastructure/PersonalFinance.Infrastructure.csproj --output-dir Persistence/Migrations
```

Neither the API nor Engine applies migrations at startup. Provider-backed tests generate databases whose names begin with the exact `PersonalFinance_Test_` prefix and refuse destructive cleanup for any other name.

Create a local database by applying migrations to a new database name. Back up and restore with SQL Server tooling while both hosts are stopped:

```sql
BACKUP DATABASE [PersonalFinance] TO DISK = N'D:\Backups\PersonalFinance.bak' WITH INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = N'D:\Backups\PersonalFinance.bak' WITH CHECKSUM;
RESTORE DATABASE [PersonalFinance] FROM DISK = N'D:\Backups\PersonalFinance.bak' WITH REPLACE, RECOVERY;
```

Use operator-controlled paths and database names, never committed configuration. Test restoration to a separate database before relying on a backup.

```text
Frontend
   |
   v
Web API ------> Business capabilities ------> Relational database
   |                    ^
   +----> Hangfire ----> Engine
```

The application starts as one cohesive backend so that financial changes and relationships remain consistent. Its internal module boundaries allow individual capabilities or workloads to evolve independently if future scale or operational needs justify it.

## Business capabilities

- **Households:** ownership and sharing boundaries for all financial information.
- **Cash Flow:** accounts, statement-imported transactions, categories, transfers, balances, and income and expense analysis. Its V1 product requirements are defined in the [`Cash Flow PRD`](documents/cashflow-prd.md), with delivery work tracked in the [`Cash Flow implementation checklist`](documents/cashflow-implementation-checklist.md).
- **Investments:** investment accounts, instruments, positions, valuations, and portfolio insights.
- **Mortgages:** loans, interest-rate periods, payments, amortization, and repayment progress.
- **Imports:** durable ingestion of files or provider data, including validation, normalization, duplicate detection, processing status, and traceability.

## Key business concepts

### Household ownership

Every financial record belongs to a household. Access is evaluated in that household context so the model supports shared finances without treating knowledge of a record identifier as authorization.

### Canonical financial data

Imported formats are translated into a stable internal representation. Provider-specific fields do not define the core transaction, investment, or mortgage models. Monetary values retain their currency, and financially meaningful dates retain their original meaning.

### Traceable imports

Imports are represented by durable batches rather than direct writes into financial records. Source context, validation outcomes, duplicates, and failures remain traceable so an import can be explained, reconciled, corrected, or safely retried.

### Reliable asynchronous processing

Long-running operations are recorded before they are executed. Clients receive a processing status resource while the Engine completes the work. Retried or repeated execution must not create duplicate financial results.

### Financial provenance

Canonical records retain enough source and correction history to explain where information came from and how it changed. This supports reconciliation and confidence in the household's financial view.

## Technical contract

Detailed project structure, dependency rules, persistence constraints, Hangfire conventions, import mechanics, code conventions, and testing requirements are defined in [`AGENTS.md`](AGENTS.md).
