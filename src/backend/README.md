# Backend

The backend centralizes household financial data and the business processes needed to import, organize, and interpret it. It supports cash flow, investments, mortgages, and additional financial areas as the application evolves.

## Architecture overview

The backend is a modular monolith with two independently runnable entry points:

- **Web API:** exposes financial data and accepts user-driven operations.
- **Engine:** uses Hangfire to execute imports, synchronization, calculations, and scheduled work asynchronously.

Both entry points use the same business capabilities and relational database. The database is the source of truth for financial information and processing state; Hangfire coordinates background execution.

The backend is the `PersonalFinance.slnx` .NET 10 solution. It contains `PersonalFinance.Api`, `PersonalFinance.Engine`, `PersonalFinance.Domain`, `PersonalFinance.Application`, and `PersonalFinance.Infrastructure`. SQL Server Express is the selected relational provider, using EF Core 10; Hangfire provides durable background execution. Package usage belongs in the consuming project, while package versions are managed centrally in `Directory.Packages.props`. Six executable MSTest projects under [`tests`](tests/README.md) establish the Domain, Application, Infrastructure integration, API integration, Engine integration, and critical end-to-end test boundaries. Cash Flow implementation decisions are recorded in the [`technical design`](documents/cashflow-technical-design.md).

Cash Flow persistence uses `CashflowDbContext`, registered through `PersonalFinance.Infrastructure.DI`. Financial aggregates and normalized ownership/review records map to the `cashflow` schema; import batches, attempts, balance checkpoints, and transactional job intent map to `imports`. Database creation and upgrades remain explicit migration operations and are not performed by either host at startup.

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
