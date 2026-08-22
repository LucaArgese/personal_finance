# Backend Quality Review Handoff

## Purpose

This document preserves the state of the collaborative backend code review so a later conversation can resume without repeating completed analysis. Continue reviewing one area at a time, top-down, until the project owner decides the quality is sufficient.

## Review method

For each area:

1. Start at the host or HTTP entry point.
2. Follow the behavior through application, domain, infrastructure, and tests.
3. Discuss design and quality concerns before moving to the next area.
4. Implement each accepted improvement with regression tests and synchronized documentation.
5. Convert every accepted reusable principle into a rule in the applicable `AGENTS.md`.
6. Build and run the affected tests, then create one focused commit per macro-step.
7. Preserve unrelated working-tree changes.

## Current state

- Saved: 2026-08-22.
- Cash Flow V1 implementation checklist: complete; no unchecked items remain.
- Current review scope: `PersonalFinance.Api`, reviewed top-down before proceeding to other projects.
- Latest verification: `dotnet build PersonalFinance.slnx --no-restore` succeeds with zero warnings and errors; all 106 solution tests pass.
- Compiler policy: every backend production and test project inherits `AnalysisLevel=latest-all` and `TreatWarningsAsErrors=true` from `Directory.Build.props`.
- The literal `AnalysisLevel=All` is invalid in the .NET 10 SDK; `latest-all` is its supported MSBuild equivalent.

## Accepted API decisions

### Configuration

- Each consuming layer owns its strongly typed options, binding, annotation validation, and DI registration.
- Options constraints use data annotations and `ValidateDataAnnotations().ValidateOnStart()`.
- Composition roots pass configuration to layer registration extensions but do not retrieve or validate individual values.
- Secrets and environment-specific values stay out of committed settings. The connection string is supplied through `ConnectionStrings__PersonalFinance`, user secrets, or a deployment secret store.
- Committed `appsettings.json` files contain only portable, non-sensitive defaults such as `data/imports` and upload limits.

### Hangfire dashboard

- The API exposes `/hangfire` only in Development and retains Hangfire's local-request restriction.
- The API reads Hangfire storage but does not prepare the `jobs` schema, start a Hangfire server, or execute jobs.
- The Engine owns schema preparation and job execution and should be started at least once for a new database before opening the dashboard.

### Composition root

- Non-trivial exception policy lives in an API-owned internal static extension; `Program.cs` calls `UseApiExceptionHandler()`.
- Endpoint registration is hierarchical: `Program -> MapApiEndpoints -> MapCashflowEndpoints -> resource group registrars`.
- `Program.cs` should remain declarative and show registration and middleware order without containing policy implementations.

### Build quality

- Shared build policy belongs in `Directory.Build.props` rather than duplicated project properties.
- The complete current analyzer set is enabled and every unsuppressed warning is an error.
- Analyzer exceptions must be narrow, documented, and justified in `.editorconfig` or at the relevant member. Current exceptions cover generated EF migrations, scenario-oriented test ergonomics, reflection-driven Hangfire/EF behavior, HTTP contract shapes, and the intentional `Imports` capability name.

## Review commits

- `c4abcb7` — Adopt layer-owned validated options.
- `cf97faa` — Expose development Hangfire dashboard.
- `5616561` — Extract API exception handling pipeline.
- `89c6561` — Organize API endpoint registration hierarchy.
- `f92b2fd` — Enforce full analyzer policy.

Earlier Cash Flow completion commit: `e247177` — Complete cash flow V1 verification.

## Working-tree caution

At the time of this handoff, these user-owned API files are marked as modified and must not be overwritten or included in unrelated commits:

- `PersonalFinance.Api/Cashflow/BankAccountEndpoints.cs`
- `PersonalFinance.Api/Cashflow/CategoryEndpoints.cs`
- `PersonalFinance.Api/DI/ServiceCollectionExtensions.cs`

The visible textual DI changes make the extension class internal and simplify the `IOptions<ImportUploadOptions>` type reference. The two endpoint files are marked modified but currently show no textual diff, likely due to local line-ending state. Recheck `git status` and `git diff` before editing or committing.

## Next review point

Resume within the API project after composition and configuration. Review the HTTP exception contract in detail before moving into the first functional endpoint group:

1. Decide whether application/domain exception-to-status mappings are precise enough, especially the blanket `DomainRuleException -> 409` mapping.
2. Decide whether error handling should use ASP.NET Core `IExceptionHandler` implementations rather than the current pipeline extension body.
3. Review stable problem codes, safe production messages, logging, trace identifiers, content type, and OpenAPI error metadata.
4. Then review family-member functionality top-down: routes, transport contracts, application service, domain rules, repository, and tests.

## Resume prompt

Use this prompt in a new conversation:

> Continue the backend quality review from `src/backend/documents/backend-quality-review-handoff.md`. Read the repository and backend `AGENTS.md` files first, preserve the listed user-owned working-tree changes, and resume at the documented next review point. Continue one area at a time, convert accepted principles into `AGENTS.md` rules, test every change, and commit each macro-step.
