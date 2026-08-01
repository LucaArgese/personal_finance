# Backend Guardrails

These rules apply to the `src/backend` directory tree in addition to the repository-wide instructions in the root `AGENTS.md`.

## Naming and documentation

- Start private method names with a lowercase letter.
- Give every interface an XML `<summary>` describing its purpose and contract.
- Give every private method with crucial or complex logic an XML `<summary>` describing its intent and important behavior, not its implementation.
- Add useful IDE-navigable XML references: `<see cref="..."/>`, `<seealso cref="..."/>`, `<paramref name="..."/>`, `<typeparamref name="..."/>`, `<c>`, and `<see href="...">...</see>`. Add `<remarks>`, `<param>`, `<typeparam>`, `<returns>`, `<exception>`, or `<value>` only when they clarify constraints, assumptions, side effects, or outcomes.

## Architecture

- `README.md` is the backend architecture contract. Read and follow it before changing backend code, projects, dependencies, relationships, folders, or namespaces.
- Put each backend source file in the documented project and folder that owns its responsibility. Do not create alternate or empty convention folders.
- Define one reusable top-level type per file and name the file after it. A type used by only one class may be nested in that class; give a reused type its own correctly placed file.
- Preserve documented references and layer boundaries. Keep business behavior out of hosts, persistence code, helpers, mappers, extensions, options, and provider-specific infrastructure.
- Projects providing injectable services or options must expose registration through their documented `DI` structure; hosts remain composition roots.
- Architectural changes require explicit user approval and matching updates to the backend `README.md` and any affected higher-level README.
- Do not install third-party packages without explicit user approval.

## Tests

- Give every test a human-readable scenario comment covering its input, context, assumptions, and expected outcome.
- Use only the official Microsoft testing SDK; do not add third-party testing SDKs.
