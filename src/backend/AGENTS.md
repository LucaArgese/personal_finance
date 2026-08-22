# Backend Agent Contract

Applies to `src/backend/**` in addition to the [root `AGENTS.md`](../../AGENTS.md). This file is the detailed technical architecture contract. The adjacent `README.md` contains the high-level architecture and business concepts; keep both synchronized when their respective content changes.

## Architecture

- Implement a modular monolith with Clean Architecture dependency direction.
- Run two composition roots: `PersonalFinance.Api` for synchronous HTTP and `PersonalFinance.Engine` for Hangfire execution. They share application/domain code but are independently runnable and scalable.
- Keep the relational database as the source of truth. Hangfire storage schedules and tracks execution; it is not business storage.
- Organize core code by capability: `Households`, `Cashflow`, `Investments`, `Mortgages`, and `Imports`.
- Communicate across modules through explicit application contracts. Never query another module's tables or persistence implementation directly.
- Do not introduce microservices, full CQRS, event sourcing, a message broker, per-module databases, or per-module assemblies without an evidenced requirement, explicit approval, and documentation updates.

## Structure and ownership

The backend solution is `PersonalFinance.slnx`, and its projects target .NET 10. The initial project files intentionally contain no application code; add folders and source files only when they own implemented behavior. NuGet versions are managed centrally by `Directory.Packages.props`, while each consuming project owns its versionless package references.

Create projects/folders only when they own implemented behavior; do not add empty convention scaffolding.

```text
src/backend/
|- PersonalFinance.Api/             HTTP host and composition root
|- PersonalFinance.Engine/          Hangfire worker host and composition root
|- PersonalFinance.Domain/          Framework-free financial model and rules
|- PersonalFinance.Application/     Use cases, orchestration, and ports
|- PersonalFinance.Infrastructure/  EF Core, Hangfire, files, and provider adapters
`- tests/                            Tests mirroring production responsibilities
```

- `Api`: executable ASP.NET Core minimal API with built-in OpenAPI generation, HTTP contracts, authentication/authorization boundaries, middleware, validation at the transport boundary, and DI composition. No business rules, persistence logic, or Hangfire server.
- `Engine`: independently runnable .NET generic host using Microsoft.Extensions.Hosting, Hangfire server, queue/schedule configuration, and thin job adapters. Jobs load durable state by stable ID and invoke application use cases; they do not implement business rules.
- `Domain`: entities, value objects, invariants, domain services, and financial calculations. No host, persistence, serialization, network, Hangfire, or EF Core dependencies.
- `Application`: use cases, commands/queries where useful, workflow orchestration, and infrastructure contracts/ports. May depend only on `Domain`; no concrete infrastructure or host dependencies.
- `Infrastructure`: implements application/domain ports for EF Core persistence, migrations, Hangfire submission, file storage, and external-provider integration. Provider-specific parsing/mapping stays here; normalized validation and meaning stay in application/domain code.
- `tests`: domain unit, application, provider-backed persistence integration, Engine/outbox, API integration, and critical end-to-end tests. Mirror the behavior and ownership of production code.

Allowed project edges:

```text
Api -----------\
                +--> Application --> Domain
Engine --------/
Infrastructure -----> Application --> Domain

Api ---------> Infrastructure   # composition only
Engine ------> Infrastructure   # composition only
```

Hosts resolve infrastructure only during composition. Keep behavior out of controllers, endpoints, jobs, EF mappings, repositories, mappers, DI extensions, options, and provider adapters.

Within core projects, use capability-first folders/namespaces. A module owns its model, use cases, mappings, and import normalization rules. Add shared abstractions only for genuinely shared semantics; never create a generic `Common`, `Helpers`, or `Utils` dumping ground.

## API and asynchronous work

- Execute short commands and queries synchronously.
- For long work, persist a processing resource, record an outbox entry in the same transaction, return `202 Accepted` with a status URI, and let the Engine process it.
- Use a transactional outbox for job submission that must not be lost. Dispatch may repeat; both dispatcher and target use case must be idempotent.
- Pass only stable IDs and small immutable values as Hangfire arguments. Never pass entities, file contents, secrets, tokens, or large graphs.
- Use queues such as `imports`, `synchronization`, `calculations`, and `maintenance` for workload isolation; never depend on queue ordering for correctness.
- Store user-visible progress/errors in application processing records, not only in Hangfire state.
- The API may register Hangfire storage and expose the monitoring dashboard, but it must never register a Hangfire server or execute jobs.
- Expose the Hangfire dashboard without additional authorization only in Development. Outside Development, leave it unmapped until an explicit authenticated and authorized operator policy is implemented and tested.

## Configuration

- Represent externally supplied settings with strongly typed options classes owned by the layer that consumes them.
- Declare options constraints with data annotations on the options type. Bind options and activate annotation validation in that layer's DI registration extension; composition roots delegate registration and must not retrieve, unpack, or validate individual settings.
- Validate required options at host startup with `ValidateOnStart()` so an invalid host never accepts work.
- Keep secrets and environment-specific values, including connection strings and credentials, out of committed settings files. Supply them through environment variables, development user secrets, or the deployment platform's secret store.
- Use committed `appsettings.json` files only for non-sensitive, portable defaults such as relative paths, limits, and feature behavior. Environment-specific files must not contain secrets.
- Follow .NET environment-variable hierarchy naming, using double underscores such as `ConnectionStrings__PersonalFinance`.
- Cover options binding, validation, defaults, and startup failure with tests owned by the consuming host or layer.

## Persistence and imports

- Use EF Core with the selected relational provider. The initial topology is one database with module-owned schemas: `households`, `cashflow`, `investments`, `mortgages`, `imports`, plus a Hangfire-owned `jobs` schema.
- SQL Server Express is the selected relational provider. Adding or changing provider packages requires explicit approval.
- Apply migrations as explicit deployment artifacts, not concurrently from every host.
- Model money with fixed-precision decimals and ISO currency; never use binary floating point.
- Store timestamps consistently in UTC and retain financially meaningful source/local dates separately.
- Enforce ownership, foreign keys, required values, precision, deduplication, and concurrency in the database where applicable.
- Preserve household ownership and financial source/correction provenance.
- Import through durable batches/staging: ingest -> parse -> validate -> normalize -> deduplicate -> commit canonical records -> recalculate.
- Keep uploaded content outside Hangfire arguments. Make import retries safe using provider IDs or deterministic fingerprints backed by unique constraints.

## Code conventions

- Put every source file in the project, capability, and folder that owns its responsibility.
- Define one reusable top-level type per file and name the file after it. A type used by only one class may be nested.
- Start private method names with a lowercase letter.
- Give every interface an XML `<summary>` describing its purpose and contract.
- Give every private method with crucial or complex logic an XML `<summary>` describing intent and important behavior, not implementation.
- Add useful IDE-navigable XML references such as `<see cref="..."/>`, `<seealso cref="..."/>`, `<paramref name="..."/>`, `<typeparamref name="..."/>`, `<c>`, and `<see href="...">...</see>`. Add other XML elements only when they clarify constraints, assumptions, side effects, or outcomes.
- Comment non-obvious assumptions at the controlling branch/line and explain why they are valid. Do not comment obvious mechanics.
- Projects providing injectable services/options expose registration through their `DI` structure; hosts remain the only composition roots.
- Keep composition roots declarative and readable. Move non-trivial middleware configuration and HTTP policy into API-owned internal static extension classes, leaving `Program.cs` to express pipeline order with descriptive calls.
- Compose minimal API routes hierarchically. `Program.cs` calls one root endpoint-registration extension; the root delegates to capability-group registrars; each capability folder owns its route group and delegates to the resource-group registrations it contains.
- Do not install third-party packages without explicit user approval.

## Tests and change control

- Apply shared compiler and analyzer policy centrally through `Directory.Build.props`; every backend production and test project must use the SDK's `AnalysisLevel` value `latest-all` (the MSBuild representation of all analyzer rules) and treat warnings as errors.
- During collaborative code review, record every accepted reusable engineering principle in the applicable `AGENTS.md` as part of the same change. When pausing a multi-session review, update its repository handoff with completed decisions, verification state, working-tree cautions, and the exact next review point.
- Cover every code change with regression tests and run the affected suite after each repository change.
- Use only the official Microsoft testing SDK; do not add third-party testing SDKs.
- Give every test a human-readable scenario comment covering input, context, assumptions, and expected outcome.
- Test database-dependent behavior against the selected real provider, not only an in-memory substitute.
- Delete tests only when behavior is intentionally removed/replaced; retain equivalent coverage where applicable and explain the deletion.
- Changes to projects, dependencies, references, module ownership, persistence strategy, schemas, or host responsibilities require explicit user approval and an update to this file. Also update `src/backend/README.md` and every affected parent README when their high-level architecture or project-level information changes.
