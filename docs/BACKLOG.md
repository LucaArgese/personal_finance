# Backlog manifest

Stable IDs are dependency references (not issue numbers). All work remains unauthorized until milestone approval. M1 additionally depends on M0 completion. Each issue includes acceptance criteria and applicable tests. Native GitHub milestone/label/project configuration pending where unsupported.

## M0-01 — Initialize Rust project and pin stable toolchain
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: None (milestone approval required)

Acceptance criteria:
- [ ] Verify latest stable release and edition 2024
- [ ] pin toolchain and lockfile
- [ ] clean native Linux build
- [ ] no app features
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-02 — Axum, Tokio and lifecycle
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-01

Acceptance criteria:
- [ ] Minimal health endpoint and graceful shutdown
- [ ] configurable bind address
- [ ] HTTP smoke test
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-03 — PostgreSQL and SQLx migrations
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-01

Acceptance criteria:
- [ ] Native PG setup, parameterized access and versioned migration
- [ ] provision isolated test DB
- [ ] clean migration and transaction rollback tested
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-04 — Modular application structure
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-02, M0-03

Acceptance criteria:
- [ ] Single crate with web/domain/infrastructure boundaries
- [ ] dependency directions documented
- [ ] no future feature modules
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-05 — Askama and static assets
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-04

Acceptance criteria:
- [ ] SSR layout and escaped template output, local CSS/JS delivery, no CDN
- [ ] SSR test
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-06 — Tailwind and reusable layout
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-05

Acceptance criteria:
- [ ] Build-time styles, accessible responsive shell, no framework or placeholder future nav
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-07 — Native JS and ECharts
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-05

Acceptance criteria:
- [ ] Locally served pinned chart asset and native module demo using synthetic data
- [ ] no SPA/bundler runtime
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-08 — Financial primitives and identifiers
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-03, M0-04

Acceptance criteria:
- [ ] Typed IDs, exact signed decimals, currency validation and rounding boundary tests
- [ ] verify NUMERIC mapping
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-09 — Apalis persistent job foundation
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-03, M0-04

Acceptance criteria:
- [ ] Validate compatible library, durable job restart recovery and bounded transient retry
- [ ] single worker, idempotency tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-10 — Configuration and structured logging
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-02, M0-03

Acceptance criteria:
- [ ] Safe defaults and secret-free config example, restricted logging
- [ ] sanitized errors, fail-fast config validation
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-11 — Local password authentication
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-05, M0-10

Acceptance criteria:
- [ ] Argon2id, server-side sessions, CSRF, secure cookies, rate limit and CLI reset
- [ ] auth and session tests, LAN HTTPS plan
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-12 — Testing infrastructure
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-03, M0-04

Acceptance criteria:
- [ ] Native unit/property/PG/HTTP harness with separate test credentials
- [ ] Playwright release suite and coverage tooling
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-13 — GitHub Actions quality gates
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-12

Acceptance criteria:
- [ ] PR fmt/clippy/compiler strict, tests, coverage >=80%, security/license/secrets and locked build
- [ ] no autonomous execution
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-14 — Codex environment and controlled bootstrap
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-13

Acceptance criteria:
- [ ] Verify Linux setup without containers
- [ ] Verify subscription-only Codex Cloud access and independent review. Document permissions, pause/resume and manual handoff if unattended continuation is unavailable.
- [ ] Use only the included ChatGPT Plus allowance for Codex tasks and independent reviews. No OpenAI API calls, API keys, purchased credits or paid fallback. If allowance is exhausted or included access cannot be verified, pause and report the blocker. Keep execution disabled until separately authorized.
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-15 — WSL2 installation and systemd
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-10, M0-11

Acceptance criteria:
- [ ] Document native PostgreSQL, service and executable install
- [ ] validate loopback and LAN firewall/HTTPS
- [ ] no Docker
- [ ] startup/shutdown smoke tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-16 — Backup and restore scripts
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-03, M0-15

Acceptance criteria:
- [ ] Daily/on-demand plain pg_dump outside WSL disk with restrictive ACL
- [ ] restore disposable DB and validate counts/content
- [ ] catch-up after downtime
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-17 — Release pipeline
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-13, M0-15, M0-16

Acceptance criteria:
- [ ] Versioned native executable, local assets, checksums and verified provenance
- [ ] manual publication approval, release E2E
- [ ] no actual release
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## M0-18 — Safe automatic updates
Milestone: M0 | Priority: P0 | Area: infrastructure

Dependencies: M0-16, M0-17

Acceptance criteria:
- [ ] Only manually authorized stable releases
- [ ] verify provenance, stop workers, backup, migrate, install, health check, recovery
- [ ] simulate invalid artifact and failed upgrade
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-01 — Financial institutions
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: M0-04, M0-08

Acceptance criteria:
- [ ] Stable institution identifiers, seed three supported banks
- [ ] reject duplicates
- [ ] persistence tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-02 — Account owners and joint ownership
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-01

Acceptance criteria:
- [ ] Support individuals and joint ownership independent of login
- [ ] verify household scope without duplicate account counting
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-03 — Financial accounts and currencies
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-01, FIN-02

Acceptance criteria:
- [ ] Institution-scoped identities, currency, archive status and editable metadata
- [ ] preserve history
- [ ] reject invalid currency
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-04 — Statements and balance snapshots
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-03

Acceptance criteria:
- [ ] Persist period, currency, optional opening/closing and dated balances
- [ ] distinguish unknown from zero
- [ ] test overlapping periods
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-05 — Normalized transactions
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-03, FIN-04

Acceptance criteria:
- [ ] Signed exact amount, booking/value dates, references, counterparty and classification
- [ ] validate dates and precision
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## FIN-06 — Transaction source relationships
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-05, IMP-02

Acceptance criteria:
- [ ] Many raw records link to one transaction
- [ ] trace provenance without loss
- [ ] enforce integrity
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-01 — Source file persistence and hashing
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: M0-03, M0-10

Acceptance criteria:
- [ ] Store original bytes and SHA-256, safe filename and size
- [ ] identical source detected
- [ ] malformed file retains evidence
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-02 — Import batches and raw records
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-01

Acceptance criteria:
- [ ] Track batch times/status/parser version/counts
- [ ] immutable JSONB/raw row index
- [ ] retry preserves evidence
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-03 — Automatic provider and format detection
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-02

Acceptance criteria:
- [ ] Detect supported provider/format with confidence
- [ ] manual fallback for ambiguous/unknown
- [ ] tests for wrong extension and malformed input
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-04 — Processing runs and transformation orchestration
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-02, IMP-03, M0-09, FIN-05

Acceptance criteria:
- [ ] Separate versioned processing runs and parser/transformer contracts
- [ ] durable ingestion-to-processing handoff
- [ ] automatic processing and recovery
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-05 — ABN AMRO adapter
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-04, FIN-06, IMP-08, IMP-10

Acceptance criteria:
- [ ] Verify representative synthetic export format before coding
- [ ] parse/normalize date/amount/account refs
- [ ] test valid, invalid and overlap
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-06 — bunq adapter
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-04, FIN-06, IMP-08, IMP-10

Acceptance criteria:
- [ ] Verify synthetic export structure and account/currency field semantics
- [ ] reuse pipeline
- [ ] valid/invalid/overlap fixtures
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-07 — Revolut adapter
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-04, FIN-06, IMP-08, IMP-10

Acceptance criteria:
- [ ] Verify representative synthetic CSV and currency/transaction conventions
- [ ] normalization and overlap tests
- [ ] flag unsupported FX
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-08 — Transaction deduplication
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: FIN-06, IMP-04

Acceptance criteria:
- [ ] Prefer verified institution/account IDs, fallback fingerprint with occurrence ambiguity review
- [ ] same-file/overlap/repeated identical purchase property tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-09 — Partial processing and error reporting
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-04

Acceptance criteria:
- [ ] Quarantine invalid rows while valid rows process
- [ ] counts and actionable local diagnostics
- [ ] mark incomplete coverage
- [ ] no sensitive logs
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-10 — Atomic publication
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-04, IMP-08, IMP-09

Acceptance criteria:
- [ ] Commit validated entities and provenance atomically
- [ ] simulate mid-write failure and repeated delivery
- [ ] previous data intact
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-11 — Balance reconciliation
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: FIN-04, IMP-10

Acceptance criteria:
- [ ] Check closing = opening + movements by account/currency/period
- [ ] mismatch and missing data explicit
- [ ] property/integration tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-12 — Historical reprocessing and preview
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-10, TXN-07

Acceptance criteria:
- [ ] Compare new/changed/removed/conflicts without mutation
- [ ] approve guarded against stale state
- [ ] preserve overrides and rollback failure
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## IMP-13 — Import activity and progress UI
Milestone: M1 | Priority: P0 | Area: imports

Dependencies: IMP-10, IMP-11, IMP-12

Acceptance criteria:
- [ ] Upload, provider fallback, status/history, SSE reconnect state, errors and preview approval
- [ ] retry queued work safely
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-01 — Category hierarchy
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-05

Acceptance criteria:
- [ ] Manage editable hierarchical categories
- [ ] prevent cycles and destructive history changes
- [ ] uncategorized visible
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-02 — Deterministic categorization rules
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: TXN-01

Acceptance criteria:
- [ ] Ordered prioritized conditions for descriptions/counterparties/account/amount
- [ ] stable tie-break
- [ ] no AI
- [ ] rule regression tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-03 — Manual categorization overrides
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: TXN-01, TXN-02

Acceptance criteria:
- [ ] Store override separately from imported facts
- [ ] precedence and reset
- [ ] preserve source and test recategorization
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-04 — Transaction splitting
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-05, TXN-01

Acceptance criteria:
- [ ] User-defined signed splits sum exactly
- [ ] reject invalid sums
- [ ] aggregation not parent+children
- [ ] property tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-05 — Internal transfer matching
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: FIN-05, IMP-08

Acceptance criteria:
- [ ] Match opposing directions, amount/currency, account and reference/date evidence
- [ ] strong automatic matches, ambiguous suggestions
- [ ] late counterpart regression
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-06 — Manual transfer confirmation and correction
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: TXN-05

Acceptance criteria:
- [ ] Confirm/unmatch suggestions with durable manual choice
- [ ] validate incompatible links
- [ ] no silent automatic overwrite
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## TXN-07 — Preserve manual changes during reprocessing
Milestone: M1 | Priority: P0 | Area: domain

Dependencies: TXN-03, TXN-04, TXN-06, IMP-10

Acceptance criteria:
- [ ] Transfer corrections/splits/categories retained or conflict flagged
- [ ] test reprocess stable identity and removed source record
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-01 — Shared financial aggregation definitions
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: FIN-05, TXN-04, TXN-05

Acceptance criteria:
- [ ] Reusable exact SQL/Rust aggregate semantics
- [ ] scoped transfers/refunds, unknowns and FX
- [ ] drill-down equality tests
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-02 — Transaction search filtering and pagination
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: FIN-05, TXN-03

Acceptance criteria:
- [ ] SSR searchable/filterable/sortable paginated transactions and raw provenance
- [ ] no raw data in logs
- [ ] stable URL filters
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-03 — Account overview and balance history
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: FIN-04, IMP-11

Acceptance criteria:
- [ ] As-of balances, date coverage and account history
- [ ] no zero imputation
- [ ] reconcile snapshots and movements
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-04 — Household overview dashboard
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: REP-01, REP-03, REP-07

Acceptance criteria:
- [ ] Simple current/historical totals and charts with filters
- [ ] no forecast/budget/net worth
- [ ] all totals drill down
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-05 — Monthly income and cash outflows
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: REP-01

Acceptance criteria:
- [ ] Show historical inflow/outflow/net flow, explicit transfer and mortgage/investment semantics
- [ ] month boundaries tested
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-06 — Category breakdowns
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: REP-01, TXN-02

Acceptance criteria:
- [ ] Show historical category totals and uncategorized
- [ ] totals equal underlying filtered splits/transactions
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REP-07 — Data completeness and reconciliation warnings
Milestone: M1 | Priority: P0 | Area: reporting

Dependencies: IMP-09, IMP-11, REP-01

Acceptance criteria:
- [ ] Surface missing periods, partial imports, unresolved transfers, FX and reconciliation warnings on affected reports
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REL-01 — Complete synthetic statement fixtures
Milestone: M1 | Priority: P0 | Area: testing

Dependencies: IMP-05, IMP-06, IMP-07

Acceptance criteria:
- [ ] Validated synthetic fixture matrix for supported versions, invalid/overlap/identical/refunds/transfers
- [ ] no real records
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REL-02 — Financial invariant verification
Milestone: M1 | Priority: P0 | Area: testing

Dependencies: IMP-12, TXN-07, REP-01, REL-01

Acceptance criteria:
- [ ] All FIN invariants automated with applicable proptest
- [ ] verify >=80% coverage and no failed checks
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REL-03 — End-to-end import acceptance tests
Milestone: M1 | Priority: P0 | Area: testing

Dependencies: IMP-13, REP-02, REP-04, REP-05, REP-06, REL-01

Acceptance criteria:
- [ ] Playwright release journeys login/import/progress/error review/category/transfer/reprocess/aggregates/mobile
- [ ] real PG synthetic only
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REL-04 — Backup and recovery verification
Milestone: M1 | Priority: P0 | Area: testing

Dependencies: M0-16, REL-01, IMP-12

Acceptance criteria:
- [ ] Full original bytes/raw/entity/override restoration to isolated DB
- [ ] verify configured path and permissions
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

## REL-05 — M1 release validation and documentation
Milestone: M1 | Priority: P0 | Area: testing

Dependencies: REL-02, REL-03, REL-04, REP-04

Acceptance criteria:
- [ ] Validate all M1 scope and excluded features, strict CI/E2E, WSL upgrade/restore, docs
- [ ] request owner release approval, never publish autonomously
- [ ] Applicable invariant and automated tests pass; no out-of-scope work.

