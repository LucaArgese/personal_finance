# Cash Flow Product Requirements Document

## Document purpose

This document defines the product requirements and characteristics of the backend Cash Flow capability. It intentionally avoids prescribing a database schema, implementation architecture, or delivery checklist. Those technical decisions will be derived separately for each implementation task.

## Product summary

Cash Flow gives a single family a reliable view of money entering and leaving its bank accounts. It imports historical and current bank-statement data, helps users resolve incomplete or conflicting records, supports categorization, and provides account-balance and cash-flow reporting through an API.

The first version is intended for private family use with modest data volumes. Correctness, traceability of imports, and ease of correction are more important than high throughput or broad configurability.

## Goals

- Consolidate transactions from ABN AMRO, Bunq, and Revolut accounts.
- Provide a continuous view of incoming and outgoing cash flow.
- Prevent duplicate imports while surfacing ambiguous conflicts for human review.
- Let users correct and categorize imported data without unnecessary restrictions.
- Reconcile imported movements against statement balance information when available.
- Expose the data and reports needed by a future frontend through an API.
- Support importing as much historical statement data as is available.

## Users and operating context

- The application serves one household only.
- A family member is identified by an ID and display name.
- V1 does not require authentication or authorization because it will operate in a trusted internal environment.
- Multiple family members may use the system and may individually or jointly own accounts.
- The capability must operate with SQL Server Express as its relational data store.
- Performance optimization for large-scale or public use is not a V1 objective.

## Scope priorities

### Must have

- Family-member management.
- Bank-account management, including ownership by one or more family members.
- CSV imports for ABN AMRO, Bunq, and Revolut through a bank-specific mapping strategy.
- Asynchronous import processing with status and outcome information.
- Duplicate prevention and conflict review.
- A review workflow for incomplete or invalid imported rows.
- Transaction browsing and correction.
- A two-level category hierarchy with one category per non-transfer transaction.
- Income, expense, and internal-transfer classification.
- Automatic detection of unambiguous internal transfers.
- Account-balance and cash-flow reporting with day, month, and year grouping.
- Filtering, sorting, and pagination through the API.
- Separate reporting totals per currency.

### Should have

- Reconciliation against statement opening and closing balances when those values are supplied.
- Retention of useful import-batch timing, outcome, and row-count information.
- Clear user-facing details for failed imports and transactions requiring review.
- Seeded household-oriented categories that can be adapted by users.

### Could have

- A transaction change history that preserves imported values and subsequent user corrections.
- Excluding transactions from balances and reports without deleting them.

### Won't have in V1

- User authentication or authorization.
- Manual transaction creation through the usable product workflow.
- Budgets.
- Recurring-payment or subscription detection.
- Automatic category suggestions.
- User-configurable CSV column mappings.
- Bulk migration of transactions between categories.
- Data or report export.
- Cross-currency conversion for household-wide reporting.
- A frontend specification or implementation.

## Core concepts

### Family members

- A family member has a stable identity and display name.
- Family members may own one or more bank accounts.
- A family member cannot be deleted while they remain an owner of an account.

### Bank accounts

- An account is identified by its bank and IBAN.
- Supported V1 banks are ABN AMRO, Bunq, and Revolut.
- An account has exactly one balance currency.
- An account may be personally owned or jointly owned by explicitly identified family members.
- Reports filtered by an owner include the full value of transactions from jointly owned accounts; values are not divided between owners.
- An account cannot be deleted while it has transactions or import history.
- The account balance is derived from transaction movements and available statement balance checkpoints. It is not a manually editable value.
- No distinction between current, savings, credit-card, or other account types is required.

### Transactions

- Bank-statement imports are the source of transactions in the intended V1 workflow.
- A transaction uses an absolute, non-negative monetary amount and a separate direction of `Incoming` or `Outgoing`.
- A transaction has a business type of `Income`, `Expense`, or `Transfer`.
- A valid transaction requires an account, effective date, charged amount, charged currency, direction, and type.
- The effective date is the calendar date on which the value was actually charged to or credited to the account. Time of day and booking date are not required.
- Zero-value rows require review rather than becoming valid transactions automatically.
- Counterparty, bank-provided description or payment reference, user notes, and category are supported but are not required for validity.
- Users may correct all transaction fields, including financial fields, after import.
- V1 exposes the complete CRUD-shaped API surface for future compatibility, but transaction creation and deletion operations are disabled. Reading and updating are usable.

### Foreign-currency transactions

- V1 supports EUR and USD.
- A foreign-currency transaction preserves both the original amount and currency and the amount charged to the account in the account's balance currency.
- Cash-flow and balance reporting uses the charged amount. The original amount remains available as transaction detail.
- Household-wide reporting does not convert between currencies; it presents a separate total for each currency.

### Categories

- Income and expense transactions share one category hierarchy.
- The hierarchy has no more than two levels total: a parent and an optional child.
- A transaction may be assigned directly to either a parent or a child.
- A transaction may have only one category.
- Parent-category reporting includes transactions assigned directly to the parent and transactions assigned to its children.
- V1 ships with a practical set of household-oriented parent and child categories.
- The system includes a protected `Not Categorized` category that users cannot rename, move, deactivate, or delete.
- Valid income and expense transactions may remain assigned to `Not Categorized` so they still contribute to cash-flow reporting.
- Transfer transactions do not have a category.
- Users may create, rename, move, and deactivate ordinary categories.
- A category with assigned transactions cannot be deactivated or deleted. V1 does not provide bulk transaction migration to unblock that operation.

The initial category set should cover common household needs without attempting to be exhaustive:

- Income
  - Salary
  - Benefits
  - Interest
  - Other Income
- Housing
  - Mortgage or Rent
  - Utilities
  - Home Maintenance
- Groceries and Household
  - Groceries
  - Household Supplies
- Transport
  - Public Transport
  - Fuel
  - Vehicle Costs
- Health
  - Healthcare
  - Insurance
- Family
  - Childcare
  - Education
- Lifestyle
  - Dining Out
  - Entertainment
  - Shopping
  - Holidays and Travel
- Financial
  - Bank Fees
  - Taxes
- Gifts and Donations
- Other
- Not Categorized

### Internal transfers

- Transfers between tracked accounts affect both account balances but do not count as household income or expense.
- An internal transfer links exactly two transactions: an outgoing movement from the source account and an incoming movement to the destination account.
- The two sides may have different amounts when accounts use different currencies.
- Automatic detection considers transactions occurring on the same effective date.
- The system automatically links a transfer only when it finds one unambiguous matching counterpart.
- Ambiguous or unmatched movements remain classified as income or expense and contribute to reporting until corrected by a user.
- Manual correction links two existing account transactions; it does not create a one-sided internal transfer.

## Import workflow

### Upload and validation

- The user selects an existing bank account and uploads a CSV statement.
- The system selects a built-in mapping strategy based on the account's bank.
- When the CSV contains an IBAN, the importer verifies it against the selected account as a safety check.
- CSV mapping rules are maintained in code; end-user mapping configuration is not required.
- The statement period is derived from the earliest and latest transaction dates.
- Missing opening or closing balances do not prevent import. Reconciliation is marked unavailable when the required balance information is absent.

### Asynchronous processing

- Imports are processed asynchronously.
- An import batch moves through `Queued`, `Processing`, `Completed`, or `Failed`.
- The uploaded file remains available on local storage while processing is pending.
- Hangfire makes no more than three automatic processing attempts.
- A batch becomes `Failed` after the third unsuccessful attempt.
- A failed batch retains its file so it can be retried.
- Only a failed batch may be deliberately deleted; deleting it also removes its retained file.
- A completed batch is an immutable log and cannot be deleted.
- Completion with rows requiring review still counts as a successful batch, and its source file is removed.

### Batch log

For every import, users can view:

- bank and account;
- original filename;
- time queued;
- processing start and completion times;
- overall status;
- total row count;
- valid transaction count;
- needs-review count;
- duplicate count;
- conflict count; and
- a user-readable outcome.

Each failed attempt records its start time, end time, and a user-readable error summary. API responses must not expose sensitive stack traces.

### Duplicate and conflict handling

- Reimporting the same statement must not duplicate transactions.
- A stable bank-provided transaction ID is the preferred duplicate identity when available.
- If no stable bank ID exists, the system uses a deterministic identity based on relevant transaction attributes, including account, effective date, charged amount, charged currency, counterparty, and bank reference.
- Exact duplicates are skipped and counted in the batch outcome.
- Similar records with materially conflicting data are not silently chosen or merged. They enter `NeedsReview` so the user can resolve them.
- Overlapping statement date ranges are allowed; deduplication operates at transaction level.
- Statement balance checkpoints are retained for reconciliation without duplicating transactions.

### Invalid and incomplete rows

- Valid rows are imported even when other rows in the same statement are invalid.
- Incomplete, invalid, zero-value, and conflicting rows become `NeedsReview` transactions.
- A review item retains every successfully parsed value, its source row number, validation errors, and the raw CSV row.
- `NeedsReview` items are excluded from balances and financial reports.
- Users can correct a review item and promote it to `Valid` once all required information is present.
- The raw CSV row is removed after promotion to `Valid`.

### Reconciliation

- When opening and closing statement balances are available, the system checks whether the imported account movements reconcile with them.
- A mismatch does not discard otherwise valid transactions.
- The batch completes but clearly reports the reconciliation issue for review.

## API characteristics

- The backend exposes CRUD operations for family members, bank accounts, account ownership, categories, and other major managed entities, subject to the business restrictions in this document.
- Import batches are read-only logs after completion. Failed batches additionally support retry and deletion.
- Transactions expose a full CRUD-shaped API surface, but create and delete are disabled in V1. Read and update are enabled.
- Transaction collections support pagination and sorting.
- Transaction and report queries support filtering by date range, account, account owner, category, transaction type, direction, currency, and counterparty.
- Free-text search across transaction fields is not required in V1.
- The API supplies data for a separate future frontend; frontend behavior is outside this PRD.

## Reporting requirements

V1 provides income totals, expense totals, net cash flow, balances by account, household totals separated by currency, and income and expense totals by category.

Cash-flow results can be grouped by calendar day, month, or year to support both detailed review and long historical periods. Results honor all applicable filters. Transfer transactions and `NeedsReview` items are excluded from income and expense totals. Valid uncategorized transactions remain included under `Not Categorized`.

## Business rules summary

- The product serves one household.
- All account ownership is explicit.
- Bank and IBAN identify an account for import purposes.
- Amounts are absolute; direction determines their effect on an account balance.
- Only valid transactions affect balances and reports.
- Internal transfers affect account balances but not household income or expense.
- Imported transaction data is user-correctable.
- Duplicate data must not be silently inserted.
- Ambiguity must be visible and resolvable by a user.
- Completed imports do not retain source files.
- Failed imports retain source files until retry succeeds or the user deletes the failed batch.

## V1 acceptance outcomes

V1 is product-complete when a user can:

1. Create family members and personal or jointly owned bank accounts.
2. Upload supported ABN AMRO, Bunq, and Revolut CSV statements against a selected account.
3. Observe queued and running imports and inspect their final outcome.
4. Reimport overlapping or identical statement data without creating duplicate transactions.
5. Review and correct incomplete or conflicting rows without blocking valid rows from the same batch.
6. Browse, sort, paginate, filter, and edit imported transactions.
7. Organize income and expenses using the protected default and user-managed two-level categories.
8. Have unambiguous same-day transfers between owned accounts detected and excluded from income and expense totals.
9. Manually pair transfers that automatic detection could not resolve.
10. View balances and income, expense, and net-cash-flow totals grouped by day, month, or year and separated by currency.
11. Inspect reconciliation outcomes when statement balances are available.
12. Retry a failed import up to the configured automatic-attempt limit and delete failed batches when they are no longer needed.

## Future considerations

Potential later versions may add category suggestions based on counterparties and prior corrections, recurring-payment detection, budgets, transaction audit history, transaction exclusion, exports, authentication and authorization, configurable import mappings, currency conversion, and a frontend experience. Inclusion here does not commit these capabilities to a future release.
