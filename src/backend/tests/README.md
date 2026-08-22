# Backend tests

The backend uses the official `MSTest.Sdk` with Microsoft Testing Platform. The backend `global.json` pins both the SDK version and the .NET 10 test runner so `dotnet test` discovers and executes the projects through Microsoft Testing Platform. Test projects mirror production ownership and keep fast business tests separate from tests that require SQL Server Express, the filesystem, HTTP hosting, or Hangfire.

## Projects

- `PersonalFinance.Domain.Tests`: value objects, entities, invariants, and calculations with no external resources.
- `PersonalFinance.Application.Tests`: use cases exercised with hand-written test doubles for application ports.
- `PersonalFinance.Infrastructure.IntegrationTests`: EF Core mappings, migrations, constraints, repositories, SQL queries, CSV adapters, file storage, and outbox persistence.
- `PersonalFinance.Api.IntegrationTests`: the real ASP.NET Core HTTP pipeline with test configuration and SQL Server Express.
- `PersonalFinance.Engine.IntegrationTests`: Hangfire job adapters, outbox dispatch, retry exhaustion, and idempotency against SQL Server Express.
- `PersonalFinance.EndToEndTests`: a small set of critical upload-to-report workflows spanning the API, Engine, filesystem, and SQL Server Express.

Each project initially contains a project-boundary test so the test structure itself is executable. Replace or extend these tests as production behavior is implemented; do not leave placeholder tests as the only coverage for a changed component.

## Execution

Run all tests from `src/backend`:

```powershell
dotnet test PersonalFinance.slnx
```

Run a single layer while developing:

```powershell
dotnet test tests/PersonalFinance.Domain.Tests/PersonalFinance.Domain.Tests.csproj
```

Every repository code change must run its owning test project. Run all affected downstream integration projects when a public contract, persistence mapping, host composition, or asynchronous workflow changes. Run the full solution before completing a Cash Flow delivery milestone.

## SQL Server Express isolation

- Integration and end-to-end tests use SQL Server Express, matching the selected production provider. They do not substitute EF InMemory or SQLite for provider behavior.
- The test connection supplies only a server-level connection. Test infrastructure generates a database name prefixed with `PersonalFinance_Test_` plus a run-scoped random identifier.
- A safety guard must reject database creation or deletion unless the resolved database name begins with the exact test prefix.
- The test harness creates databases by applying real migrations and deletes only its own verified test databases during teardown.
- Ordinary repository tests may use a transaction that is rolled back after the test when product behavior does not commit or manage its own transaction.
- Import, outbox, Hangfire, API, migration, and other transaction-owning tests use isolated databases because an outer rollback transaction would not represent their behavior correctly.
- Tests sharing a database or Hangfire storage run without parallelization. Independent unit tests may run in parallel.
- A failed test performs best-effort cleanup. Any retained database name is printed without credentials so it can be diagnosed and removed deliberately.
- Test connection strings must never be able to target the family database. Secrets and machine-specific connection strings remain outside source control.

The developer machine currently uses the named instance `SQLEXP2022`. Test infrastructure must read its server connection from configuration rather than embed that machine-specific name in test code.

## Filesystem isolation

- Every filesystem test creates a unique directory beneath the operating system's temporary directory.
- The test verifies the resolved path remains inside that unique directory before cleanup.
- Tests use sanitized CSV fixtures only. Real household statements and financial identifiers must never enter source control, logs, snapshots, or test results.
- On failure, tests may retain sanitized diagnostics but must not print raw CSV content that could contain financial information.

## API integration

- API tests host the real application pipeline in-process through Microsoft's ASP.NET Core testing support once the API composition root exists.
- Tests override only external configuration such as the test database and temporary import root.
- Authentication is not introduced in V1 test hosting because it is outside product scope.
- API assertions cover status codes, headers, serialized contracts, validation responses, conflicts, pagination metadata, and persisted effects.

## Hangfire and asynchronous workflows

- Application tests invoke import orchestration directly with hand-written ports to cover state transitions and failure branches quickly.
- Engine integration tests use a dedicated test queue and isolated SQL Server Hangfire schema.
- Tests use bounded polling with cancellation and a short test-only schedule. They do not rely on fixed sleeps or production retry delays.
- Three total executions means one initial execution plus no more than two retries. Both application attempt history and final batch state are asserted.
- Repeated delivery, crashes around outbox dispatch, and idempotency are tested by deliberately invoking the same stable batch ID more than once.
- Hangfire's internal job state is diagnostic; durable application batch and attempt records are the source of truth asserted by tests.

## Provider CSV fixtures

- Each bank adapter requires sanitized examples derived from real ABN AMRO, Bunq, or Revolut exports before its implementation can be accepted.
- Fixtures live under `PersonalFinance.Infrastructure.IntegrationTests/Fixtures`. When a bank changes its layout, replace the affected fixture with a fully synthetic equivalent, update only that adapter's explicit mapping, and retain malformed, zero-value, quoting, balance, ID, and foreign-currency coverage.
- Fixtures cover headers, encoding, delimiter and quoting, dates, decimal formatting, direction, IDs, counterparties, references, IBANs, currencies, foreign amounts, balances, malformed rows, and layout changes known at implementation time.
- Expected normalized values are asserted field by field. Duplicate and conflict behavior is tested separately through the import workflow.

## CI requirements

- CI must use a Windows worker with a reachable SQL Server Express instance, or another explicitly approved SQL Server environment with equivalent provider behavior.
- CI provides the server-level test connection through protected configuration.
- Unit tests run first. SQL Server, API, Engine, and end-to-end suites run after restore and build.
- Test runs use bounded timeouts and publish standard Microsoft test results plus sanitized diagnostic logs.
- CI must fail if migrations cannot create a clean database, any test fails, or cleanup attempts to target a database outside the protected test prefix.
