# Cash Flow Implementation Checklist

## Purpose

This checklist translates the [Cash Flow PRD](cashflow-prd.md) into technical work items for the existing backend architecture. It is an implementation guide, not a replacement for the PRD or the architectural rules in [`../AGENTS.md`](../AGENTS.md).

Complete tasks in dependency order unless a task explicitly has no dependency. Every implementation change must include regression tests and synchronized documentation. Check an item only after its acceptance checks pass.

## Resume status

- Saved on 2026-08-22 before restarting Codex from the repository parent folder.
- Latest completed slice: executable V1 Cash Flow API with management, transaction/transfer, import, and reporting routes plus in-process SQL Server integration coverage.
- Next implementation slice: close remaining application/reporting concurrency coverage, expand API scenario coverage, then complete end-to-end verification.
- Verification at save point: the API integration suite has 5 passing tests; full-solution verification follows this checklist update.
- Local `.codex`, `.vs`, and `PersonalFinance.Api/Properties` artifacts are intentionally excluded from commits.

## Architectural boundaries

- `PersonalFinance.Domain` owns Cashflow entities, value objects, invariants, and financial calculations.
- `PersonalFinance.Application` owns Cashflow use cases, DTO-independent contracts, orchestration, and ports.
- `PersonalFinance.Infrastructure` owns EF Core, SQL Server mappings and migrations, local-file storage, Hangfire submission, and bank-specific CSV adapters.
- `PersonalFinance.Api` owns HTTP contracts, transport validation, endpoints, status codes, and composition.
- `PersonalFinance.Engine` owns the Hangfire server and thin job adapters that invoke application use cases by stable ID.
- `tests` mirrors the responsibility being tested and uses the real SQL Server provider for database-dependent behavior.
- Cashflow code uses capability-first folders and namespaces. Do not add empty folders or placeholder types.
- Cross-module behavior uses explicit application contracts. Cashflow must not query another module's tables directly.

## 0. Delivery foundations

### 0.1 Record implementation decisions

- [x] Add a short backend design record for decisions that the PRD intentionally leaves technical:
  - aggregate boundaries;
  - identifier type and generation;
  - decimal precision and scale;
  - optimistic-concurrency strategy;
  - whether enums are stored as readable strings or stable numeric values;
  - normalization rules for IBANs, bank transaction IDs, counterparties, and references;
  - duplicate fingerprint versioning;
  - transient file-storage location and cleanup policy;
  - API versioning and error-envelope conventions.
- [x] Confirm that the design retains a single database with module-owned `cashflow` and `imports` schemas and Hangfire-owned `jobs` schema.
- [x] Update the backend README and agent contract if an approved decision changes project ownership, dependencies, schemas, or host responsibilities. No boundary change was required by the initial design record.

### 0.2 Add approved platform dependencies

- [x] Select mutually compatible, supported .NET 10 versions for EF Core SQL Server, EF Core design-time tooling, and Hangfire SQL Server.
- [x] Declare all package versions in `src/backend/Directory.Packages.props`.
- [x] Add versionless package references only to the projects that consume them.
- [x] Keep EF Core and provider packages in `PersonalFinance.Infrastructure`.
- [x] Keep Hangfire server packages in `PersonalFinance.Engine` and submission/storage packages in the owning infrastructure or host project.
- [x] Add no third-party package without explicit user approval. Hangfire was explicitly included in the user-approved implementation checklist.
- [x] Verify restore and build with warnings treated as actionable.

### 0.3 Establish test projects

- [x] Add executable test projects under `src/backend/tests` for Domain, Application, Infrastructure integration, API integration, Engine integration, and critical end-to-end responsibilities.
- [x] Use the official `MSTest.Sdk` with Microsoft Testing Platform and pin its SDK version in `global.json`.
- [x] Add test projects to `PersonalFinance.slnx` using the existing `.slnx` format.
- [x] Mirror production ownership and reference only the production responsibilities each test project exercises.
- [x] Give every initial structure test a human-readable scenario comment describing input, context, assumptions, and expected outcome.
- [x] Provide a test-only SQL Server Express database configuration that cannot target a non-test database accidentally.
- [x] Create and dispose isolated test databases safely for provider-backed integration tests.

Testing conventions, isolation rules, commands, and CI requirements are defined in [`../tests/README.md`](../tests/README.md). The remaining database harness tasks are completed alongside the first persisted behavior rather than creating unused infrastructure.

### 0.4 Close test-execution gaps

- [x] Define six test projects with clear responsibility and dependency boundaries.
- [x] Define local and full-solution `dotnet test` commands.
- [x] Require hand-written application test doubles so no mocking package is needed.
- [x] Define unique, prefix-guarded SQL Server Express test databases and distinguish rollback-safe tests from transaction-owning workflows.
- [x] Define parallelization rules for unit, shared-database, and Hangfire tests.
- [x] Define isolated temporary directories and destructive-cleanup path guards for filesystem tests.
- [x] Define in-process API hosting and real-persistence expectations.
- [x] Define deterministic Hangfire testing with bounded polling, a dedicated queue, short test schedules, and three total executions.
- [x] Define sanitized real-provider CSV fixture requirements.
- [x] Define safe diagnostic output and prohibit raw financial data or credentials in test results.
- [x] Define a SQL Server-capable CI execution environment and suite order.
- [x] Make the API an executable composition root and expose the entry point required by Microsoft's in-process API test host when the first endpoint is implemented.
- [x] Obtain and sanitize representative CSV fixtures before accepting each bank adapter.
- [x] Implement the reusable SQL Server Express database lifecycle harness with the exact `PersonalFinance_Test_` safety prefix before the first database integration test.
- [ ] Implement bounded asynchronous polling helpers before the first Engine or end-to-end workflow test.

## 1. Domain foundations

### 1.1 Shared financial value objects

- [x] Implement a `Currency` representation supporting EUR and USD without relying on enum ordinal values for persistence compatibility.
- [x] Implement an absolute monetary amount value object that rejects negative values and applies the selected precision rules.
- [x] Implement transaction direction with `Incoming` and `Outgoing` values.
- [x] Implement transaction type with `Income`, `Expense`, and `Transfer` values.
- [x] Implement transaction status with `Valid` and `NeedsReview` values.
- [x] Model the effective transaction date as a date without time-of-day semantics.
- [x] Add domain unit tests for all value-object validation and equality behavior.

### 1.2 Family members and account ownership

- [x] Implement the family-member model with stable ID and required display name.
- [x] Implement the supported bank/provider values: ABN AMRO, Bunq, and Revolut.
- [x] Implement normalized IBAN semantics and validation appropriate to supported accounts.
- [x] Implement the bank-account model with bank, IBAN, balance currency, and explicit owners.
- [x] Require at least one owner for an active account.
- [x] Prevent duplicate owners on an account.
- [x] Express the rule that members with account ownership cannot be deleted.
- [ ] Express the rule that accounts with transactions or import history cannot be deleted through application-level policies backed by database constraints where applicable.
- [x] Add domain unit tests for personal ownership, joint ownership, duplicate owners, missing owners, and identity normalization.

### 1.3 Categories

- [x] Implement categories with stable ID, name, active/system flags, and optional parent.
- [x] Enforce a maximum of two levels total: parent and child.
- [ ] Prevent self-parenting, cycles, and assigning a child beneath another child.
- [x] Allow transactions to use either a parent or child category.
- [x] Model `Not Categorized` as a protected system category.
- [x] Prevent renaming, moving, deactivating, or deleting the protected category.
- [x] Prevent deactivation or deletion of a category while transactions reference it.
- [ ] Define category-name uniqueness and normalization rules within the appropriate hierarchy scope.
- [x] Add domain unit tests for hierarchy depth, protected-category behavior, activation, and naming rules. Cross-record cycle prevention remains covered by the open Application item above.

### 1.4 Transactions

- [x] Implement the transaction model with:
  - stable ID;
  - account ID;
  - effective date;
  - absolute charged amount;
  - charged currency;
  - direction;
  - type;
  - status;
  - optional original foreign amount and currency;
  - optional counterparty;
  - optional bank description or payment reference;
  - optional user notes;
  - category assignment;
  - import provenance required for imported records;
  - optional bank transaction ID;
  - deterministic duplicate fingerprint and fingerprint version.
- [x] Require account, date, non-zero charged amount, currency, direction, and type before a transaction can become `Valid`.
- [x] Route zero-value imported rows to `NeedsReview`.
- [x] Require charged currency to match the account's balance currency.
- [x] Preserve original amount and currency when a foreign purchase supplies them.
- [x] Default valid income and expense transactions without a selected category to `Not Categorized`.
- [x] Require transfer transactions to have no category.
- [x] Allow users to correct all imported transaction fields through explicit domain behavior.
- [x] Remove review-only raw-row data when a transaction becomes valid.
- [x] Add domain unit tests for validation, correction, promotion, currency rules, categorization, and direction/type combinations.

### 1.5 Internal transfers

- [x] Implement an internal-transfer model or invariant-owning relationship that links exactly two different transactions.
- [x] Require one outgoing and one incoming transaction on different tracked accounts.
- [x] Require both transactions to have the `Transfer` type after pairing.
- [x] Allow transfer-side amounts and currencies to differ.
- [x] Prevent one transaction from belonging to multiple transfer pairs.
- [x] Define safe unlink behavior that restores an explicit user-selected income or expense type.
- [x] Add domain unit tests for valid pairs, same-account rejection, direction mismatch, duplicate links, cross-currency pairing, and unlinking.

### 1.6 Balance and cash-flow calculations

- [x] Implement signed balance effects from absolute amount plus direction.
- [x] Ensure valid transfers affect account balances.
- [x] Ensure transfers do not contribute to income, expense, or net-cash-flow totals.
- [x] Ensure `NeedsReview` transactions do not affect balances or reports.
- [x] Ensure valid `Not Categorized` transactions do affect reports.
- [ ] Implement category roll-up semantics so parent totals include direct and child assignments.
- [ ] Keep totals separated by charged currency.
- [x] Add domain tests covering all calculation and exclusion rules implemented in the framework-free model.

## 2. Application contracts and use cases

### 2.1 Persistence and infrastructure ports

- [x] Define purpose-documented interfaces for family-member, account, category, transaction, transfer, import-batch, and balance-checkpoint persistence.
- [x] Define a unit-of-work or transaction boundary that can atomically persist canonical transactions, review items, batch counts, checkpoints, and outbox entries.
- [x] Define query ports for paginated transaction browsing and aggregated reporting without leaking EF Core query types.
- [x] Define a clock abstraction for UTC batch timestamps.
- [x] Define local-file storage operations for save, open, and delete by opaque stable reference.
- [x] Define import-parser selection by supported bank.
- [x] Define job-submission and transactional-outbox contracts.
- [x] Add XML summaries to every interface describing its purpose and contract.

### 2.2 Family-member use cases

- [x] Implement create, get, list, update, and delete use cases.
- [x] Validate required and normalized display names.
- [x] Reject deletion while account ownership exists.
- [x] Add application tests for success, not-found, validation, and ownership-conflict outcomes.

### 2.3 Bank-account use cases

- [x] Implement create, get, list, update, and delete use cases.
- [x] Support adding and removing explicitly identified owners while retaining at least one owner.
- [x] Enforce bank-plus-normalized-IBAN uniqueness.
- [x] Prevent balance-currency changes that would invalidate imported transactions.
- [x] Reject deletion while transactions or import history exist.
- [ ] Return derived account balance separately per account currency.
- [ ] Add application tests for personal and joint accounts, uniqueness, ownership changes, protected deletion, and balance retrieval.

### 2.4 Category use cases

- [x] Implement create, get, list-as-hierarchy, update, activate/deactivate, and delete use cases.
- [x] Enforce the two-level hierarchy and protected-category rules.
- [x] Reject deactivate/delete while assigned transactions exist.
- [x] Return enough hierarchy information for parent roll-ups and frontend rendering.
- [x] Add application tests for CRUD, hierarchy movement, protected operations, and referenced-category conflicts.

### 2.5 Transaction use cases

- [x] Implement get-by-ID and paginated list use cases.
- [ ] Implement transaction update with full financial-field correction and optimistic-concurrency handling.
- [x] Implement promotion from `NeedsReview` to `Valid` with complete validation.
- [x] Implement category assignment and notes updates through the same invariant-safe model.
- [x] Define create and delete application operations for the full CRUD-shaped API, but make them return a deliberate V1-disabled outcome.
- [x] Support sorting by documented stable fields with a deterministic secondary sort.
- [x] Support filters for date range, account, owner, category, type, direction, currency, and exact/normalized counterparty matching.
- [x] Do not implement unrestricted free-text search.
- [ ] Add application tests for filtering, sorting, pagination, updates, concurrency conflicts, review promotion, and disabled operations.

### 2.6 Transfer use cases

- [x] Implement manual pairing of two existing transactions.
- [x] Implement unlinking or correction behavior consistent with the domain decision.
- [x] Implement automatic candidate detection for transactions on the same effective date.
- [x] Pair automatically only when exactly one unambiguous candidate satisfies the matching rules.
- [x] Leave ambiguous and unmatched movements unchanged as income or expense.
- [x] Make automatic pairing idempotent at the application boundary; database uniqueness for concurrent import processing remains tracked in Section 4.2.
- [x] Add application tests for exact matches, no match, ambiguous matches, cross-currency pairs, repeated execution, and manual override.

### 2.7 Reporting use cases

- [ ] Implement account-balance queries based on valid movements and available balance checkpoints.
- [ ] Implement income, expense, and net-cash-flow reports.
- [ ] Implement category totals with parent roll-up.
- [ ] Support grouping by calendar day, month, and year.
- [ ] Apply date range, account, owner, category, type, direction, currency, and counterparty filters where meaningful.
- [ ] Return separate totals by currency and never silently convert EUR and USD.
- [ ] Include valid `Not Categorized` transactions.
- [ ] Exclude transfers and `NeedsReview` transactions from income and expense totals.
- [ ] Add application tests for every grouping, filter, ownership rule, category roll-up, exclusion, and multi-currency behavior.

## 3. Import application workflow

### 3.1 Import-batch lifecycle

- [x] Model application behavior for `Queued`, `Processing`, `Completed`, and `Failed` batch states.
- [x] Record original filename, bank, account, queued time, processing times, status, row counters, and user-readable outcome.
- [x] Record total, valid, needs-review, duplicate, and conflict counts.
- [x] Record each attempt's start time, end time, and sanitized error summary.
- [x] Prevent completed batch mutation and deletion.
- [x] Allow failed-batch retry using its retained file.
- [x] Allow deletion only for failed batches and coordinate deletion of their retained file.
- [x] Add application tests for every state transition, retry, immutability rule, and deletion restriction.

### 3.2 Upload and queue use case

- [x] Validate that the selected account exists and the uploaded content is an accepted CSV input.
- [x] Save the uploaded file to local storage under an opaque generated reference rather than a user-controlled path.
- [x] Persist the queued batch and transactional outbox entry atomically.
- [x] Return the stable batch ID and status-resource location to the API.
- [x] Compensate safely if file persistence succeeds but durable batch creation fails.
- [x] Add application tests for accepted uploads, supported account-bank selection, missing accounts, invalid input, and partial-failure cleanup. Undefined bank values are also rejected by the account domain invariant.

### 3.3 Process-import use case

- [x] Load the batch by stable ID and make repeated job execution idempotent.
- [x] Mark and timestamp the processing attempt.
- [x] Select the bank-specific parser through an application contract.
- [x] Verify a CSV-provided IBAN against the selected account when available.
- [x] Derive the statement period from the earliest and latest parsed effective dates.
- [x] Process valid rows even when other rows fail.
- [x] Turn incomplete, zero-value, invalid, and conflicting rows into `NeedsReview` transactions with parsed values, source row number, errors, and raw CSV row.
- [x] Remove the raw row when a review transaction is later promoted to valid.
- [x] Create balance checkpoints when opening and closing balances are available.
- [x] Mark reconciliation unavailable when required balances are absent.
- [x] Complete the batch with a reconciliation warning rather than discarding valid rows on mismatch.
- [x] Run unambiguous transfer detection after canonical transaction persistence.
- [x] Commit transactions, review items, checkpoints, batch counters, and any downstream outbox work atomically where consistency requires it.
- [x] Delete the source file only after successful processing commits, including completion with review items.
- [x] Retain the source file after a failed attempt.
- [x] Mark the batch failed after three unsuccessful Hangfire attempts.
- [x] Sanitize persisted and returned errors.
- [x] Add application tests for mixed valid/invalid data, reconciliation, idempotency, cleanup, retries, and failures.

### 3.4 Duplicate and conflict rules

- [x] Prefer a normalized bank-provided transaction ID as the duplicate key when available.
- [x] Define a versioned deterministic fingerprint for rows without a stable bank ID.
- [x] Include account, effective date, charged amount, charged currency, normalized counterparty, and normalized reference in the initial fingerprint as required by the PRD.
- [x] Skip exact duplicates and count them in the batch.
- [x] Define and document what constitutes a materially conflicting record.
- [x] Persist conflicts as `NeedsReview` rather than silently overwriting or merging them.
- [x] Enforce duplicate safety with database uniqueness constraints in addition to application checks.
- [x] Support overlapping statement periods without duplicating canonical transactions.
- [x] Add tests for stable IDs, fingerprints, normalization, overlap, exact duplicates, conflicts, and concurrent imports.

## 4. Infrastructure and SQL Server Express

### 4.1 EF Core context and schema ownership

- [x] Implement the backend EF Core context in `PersonalFinance.Infrastructure`.
- [x] Expose registration through the Infrastructure `DI` structure.
- [x] Map Cashflow-owned data to the `cashflow` schema and import-owned data to the `imports` schema.
- [x] Keep Hangfire tables in the `jobs` schema.
- [x] Configure all relationships, required values, delete behaviors, maximum lengths, precision, and concurrency tokens explicitly.
- [x] Keep persistence annotations and EF dependencies out of the Domain project.
- [x] Add provider-backed model-validation tests against SQL Server Express.

### 4.2 Relational model implementation

- [x] Map family members.
- [x] Map bank accounts with unique normalized bank-plus-IBAN identity.
- [x] Map account-owner membership with a composite uniqueness constraint.
- [x] Map categories with parent relationship, system protection data, and hierarchy constraints supported by SQL Server.
- [x] Map transactions with financial fields, review state, import provenance, duplicate identities, concurrency token, and optional foreign-currency detail.
- [x] Map transfer pairs with uniqueness constraints that prevent transaction reuse.
- [x] Map import batches and attempt history.
- [x] Map statement balance checkpoints and reconciliation results.
- [x] Add only indexes justified by uniqueness, foreign-key integrity, transaction browsing, duplicate checks, and required report filters; avoid speculative performance tuning.
- [x] Add SQL Server check constraints for absolute/positive amounts, valid required-state combinations, and other invariants that can be enforced relationally.
- [x] Add integration tests proving database constraints reject invalid direct writes.

### 4.3 Initial migration and seed data

- [x] Generate an explicit initial Cashflow migration.
- [x] Review generated SQL for schema names, precision, constraints, indexes, and destructive operations.
- [x] Seed the protected `Not Categorized` category with a stable identity.
- [x] Seed the PRD's default category hierarchy with stable, idempotent data.
- [x] Ensure ordinary seeded categories remain user-editable while the system category remains protected.
- [x] Document how migrations are applied to SQL Server Express; do not auto-migrate concurrently from both hosts.
- [x] Apply the migration to a clean SQL Server Express test database.
- [x] Test upgrade, seed idempotency, and rollback behavior where rollback is supported.

### 4.4 Persistence adapters

- [x] Implement application persistence ports without leaking tracked EF entities across boundaries.
- [x] Implement paginated queries using deterministic ordering.
- [x] Implement server-side report aggregation and category roll-up with correct currency separation.
- [x] Implement concurrency-conflict detection and application-level result mapping.
- [x] Implement transaction-level duplicate checks backed by unique database constraints.
- [x] Add SQL Server Express integration tests for repositories, queries, filters, pagination, reporting, and concurrent writes.

### 4.5 Local import-file storage

- [x] Implement a local filesystem adapter using generated opaque paths beneath one configured import root.
- [x] Prevent path traversal and filename collision.
- [x] Preserve original filename only as metadata, not as the storage path.
- [x] Support atomic-enough writes so the Engine never reads a partial upload.
- [x] Delete files after successful completed imports.
- [x] Retain files for queued, processing, and failed batches.
- [x] Delete retained files when a failed batch is intentionally deleted.
- [x] Make repeated cleanup safe and observable.
- [x] Add integration tests using an isolated temporary directory.

### 4.6 Bank-specific CSV adapters

- [x] Implement a common parser contract that returns normalized parsed rows plus row-specific errors without creating domain entities directly.
- [x] Implement the ABN AMRO CSV mapping strategy.
- [x] Implement the Bunq CSV mapping strategy.
- [x] Implement the Revolut CSV mapping strategy.
- [x] Handle each provider's delimiter, quoting, encoding, headers, date format, decimal format, direction/sign convention, transaction ID, counterparty, reference, IBAN, currency, foreign amount, and available statement balances.
- [x] Reject an unsupported or structurally unrecognized format with a user-readable batch error.
- [x] Preserve the raw CSV row only in parser results that become `NeedsReview` records.
- [x] Add fixture-based parser tests for representative exports from each bank, including malformed, zero-value, foreign-currency, duplicate, and partially populated rows.
- [x] Keep sanitized fixtures free of real family financial information.

### 4.7 Outbox and Hangfire infrastructure

- [x] Persist job-submission intent in the same transaction as the queued import batch.
- [x] Implement an idempotent outbox dispatcher.
- [x] Submit only stable batch IDs as Hangfire arguments.
- [x] Configure an `imports` queue and a policy that permits three total executions: the initial execution plus no more than two retries.
- [x] Ensure duplicate job delivery cannot duplicate transactions or corrupt batch counters.
- [x] Store user-visible processing state in import tables rather than relying on Hangfire state.
- [x] Add integration tests for outbox dispatch repetition, job duplication, retry exhaustion, and recovery.

## 5. API host

### 5.1 Composition and configuration

- [x] Register Application and Infrastructure services through their `DI` structures.
- [x] Configure the SQL Server Express connection without committing secrets.
- [x] Configure the local import-storage root and upload limits.
- [x] Configure Hangfire client/outbox dispatch without running the Hangfire server in the API host.
- [x] Add startup validation for required configuration.
- [x] Keep migrations as an explicit operator/deployment action.

### 5.2 HTTP conventions

- [x] Define consistent route naming under the Cashflow capability.
- [x] Define transport DTOs independently from domain and persistence types.
- [x] Define validation-problem and business-conflict responses.
- [x] Map not-found, invariant violation, duplicate, concurrency, disabled-operation, and processing-state outcomes to consistent HTTP status codes.
- [x] Use `202 Accepted` plus a status URI for queued imports.
- [x] Define pagination request limits and response metadata.
- [x] Define sortable and filterable fields explicitly rather than accepting arbitrary property names.
- [ ] Add OpenAPI descriptions for all endpoints and disabled V1 operations.

### 5.3 Family-member endpoints

- [x] Add create, get, list, update, and delete endpoints.
- [x] Return a conflict response when deletion is blocked by account ownership.
- [ ] Add API integration tests for happy paths, validation, not-found, and conflict behavior.

### 5.4 Bank-account and ownership endpoints

- [x] Add create, get, list, update, and delete endpoints.
- [x] Include explicit owners and derived balance in appropriate responses.
- [x] Add or update ownership through invariant-safe operations.
- [x] Return a conflict response when deletion or currency changes are blocked by financial history.
- [ ] Add API integration tests for personal and joint ownership, uniqueness, balance output, and protected operations.

### 5.5 Category endpoints

- [x] Add create, get, hierarchy list, update, activate/deactivate, and delete endpoints.
- [x] Expose system-category and parent information needed by clients.
- [x] Return conflict responses for protected or referenced categories.
- [ ] Add API integration tests for hierarchy validation and every protected operation.

### 5.6 Transaction and transfer endpoints

- [x] Add get and paginated/filterable/sortable list endpoints.
- [ ] Add update and review-promotion endpoints with concurrency handling.
- [x] Add create and delete routes that clearly return the chosen V1-disabled response.
- [x] Add manual transfer-pair and unpair/correction endpoints.
- [x] Ensure response models expose original and charged monetary values without ambiguity.
- [ ] Add API integration tests for filters, pagination, sorting, update, review, transfer pairing, concurrency, and disabled operations.

### 5.7 Import endpoints

- [x] Add CSV upload endpoint requiring selected account ID.
- [x] Return `202 Accepted`, batch ID, and status URI.
- [x] Add batch get and paginated list endpoints.
- [x] Add failed-batch retry and delete endpoints.
- [x] Reject mutation or deletion of completed batches.
- [x] Expose counts, timing, reconciliation outcome, and sanitized attempt errors.
- [ ] Add API integration tests for upload, status, retry, deletion restrictions, invalid files, and IBAN mismatch.

### 5.8 Reporting endpoints

- [x] Add account-balance endpoint.
- [x] Add cash-flow totals endpoint with day/month/year grouping.
- [x] Add category totals endpoint with parent roll-up.
- [x] Support the PRD's report filters and currency-separated results.
- [ ] Add API integration tests proving transfers and review items are excluded while uncategorized valid transactions are included.

## 6. Engine host

### 6.1 Worker composition

- [x] Make `PersonalFinance.Engine` independently runnable.
- [x] Register Application and Infrastructure services through their `DI` structures.
- [x] Configure the Hangfire SQL Server storage and `imports` queue.
- [x] Add startup validation for connection, queue, and file-storage configuration.
- [x] Keep business rules out of Engine registration and job types.

### 6.2 Import job adapter

- [x] Implement a thin job accepting only the stable import-batch ID.
- [x] Invoke the process-import application use case.
- [x] Configure three total executions, accounting for Hangfire's distinction between the initial execution and configured retry count.
- [x] Ensure final failure is recorded durably and safely if Hangfire exhausts retries.
- [x] Avoid passing file contents, entities, secrets, or large graphs as job arguments.
- [ ] Add Engine integration tests for successful execution, retry, repeated delivery, and final failure.

### 6.3 Outbox dispatcher execution

- [x] Decide and document whether the dispatcher runs as an Engine recurring job or another approved Engine-owned process.
- [x] Implement safe polling, claim, dispatch, and completion semantics.
- [x] Tolerate crashes between Hangfire submission and outbox completion without losing work or duplicating effects.
- [x] Add integration tests for recovery at each interruption point.

## 7. End-to-end scenarios

- [ ] Import a valid ABN AMRO EUR statement and verify transactions, batch counts, balance, and reports.
- [ ] Import a Bunq statement containing valid and malformed rows and verify valid persistence plus review items.
- [ ] Import a Revolut statement containing a USD original amount charged to a EUR account and verify both values and EUR reporting.
- [ ] Import transactions into a USD-balance account and verify household reports return separate EUR and USD totals.
- [ ] Reimport an identical file and verify no duplicate canonical transactions.
- [ ] Import overlapping statements and verify transaction deduplication plus retained balance checkpoints.
- [ ] Import materially conflicting data and verify a user-resolvable `NeedsReview` record.
- [ ] Correct a review item, mark it valid, remove its raw CSV row, and verify it begins contributing to balances and reports.
- [ ] Detect one unambiguous same-day internal transfer and verify it affects both account balances but not income or expense.
- [ ] Leave ambiguous transfer candidates unpaired, then pair them manually.
- [ ] Verify jointly owned account transactions appear under each owner filter without dividing values.
- [ ] Verify parent-category totals include direct and child assignments.
- [ ] Verify a completed import deletes its file even when it contains review items.
- [ ] Force three processing failures, verify failed state and retained file, retry, and delete the failed batch and file.
- [ ] Verify transaction create and delete endpoints exist but are disabled.

## 8. Documentation and operational readiness

- [ ] Update `src/backend/README.md` with setup, SQL Server Express connection, migration, API, Engine, Hangfire, local-file, and test instructions as each capability becomes real.
- [ ] Update the root README when project-level supported capabilities change.
- [ ] Keep `src/backend/AGENTS.md` synchronized with approved architecture, schema, dependency, and host-responsibility changes.
- [x] Document required configuration keys without committing credentials or machine-specific paths.
- [ ] Document how to create, migrate, back up, and restore the SQL Server Express database.
- [ ] Document how failed import files are located, retried, and intentionally deleted through supported application behavior.
- [x] Document that authentication and authorization are absent in V1 and that deployment must remain on a trusted internal network.
- [x] Document how sanitized bank fixtures are maintained when provider CSV layouts change.
- [ ] Ensure comments and XML documentation describe non-obvious assumptions and remain accurate.

## 9. Final V1 verification gate

- [ ] Every Must and Should requirement in the PRD has a corresponding completed implementation item or an explicitly approved scope change.
- [ ] Every code change has regression coverage in the owning test layer.
- [ ] Domain and application test suites pass.
- [ ] SQL Server Express integration tests pass against a clean migrated database.
- [ ] API and Engine integration tests pass.
- [ ] Critical end-to-end scenarios pass.
- [ ] The complete solution builds with no errors or warnings introduced by the feature.
- [ ] A clean SQL Server Express database can be created from migrations and seeded deterministically.
- [ ] No provider fixture, configuration file, log, or test output contains real family financial data or secrets.
- [ ] The PRD, checklist, backend README, root README, and relevant comments accurately reflect shipped behavior.
- [ ] Deferred Could and Won't Have items are not accidentally exposed as supported V1 behavior.
