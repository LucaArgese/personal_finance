# Project Guardrails

These rules apply repository-wide.

## Naming and documentation

- Start private method names with a lowercase letter.
- Give every interface an XML `<summary>` describing its purpose and contract.
- Give every private method with crucial or complex logic an XML `<summary>` describing its intent and important behavior, not its implementation.
- Add useful IDE-navigable XML references: `<see cref="..."/>`, `<seealso cref="..."/>`, `<paramref name="..."/>`, `<typeparamref name="..."/>`, `<c>`, and `<see href="...">...</see>`. Add `<remarks>`, `<param>`, `<typeparam>`, `<returns>`, `<exception>`, or `<value>` only when they clarify constraints, assumptions, side effects, or outcomes.
- Comment non-obvious assumptions at the relevant branch or line, explaining why they are valid and how they affect behavior. Do not comment obvious logic.
- Keep comments accurate when behavior, inputs, assumptions, or outcomes change.

## Architecture

- `backend/README.md` is the backend architecture contract. Read and follow it before changing backend code, projects, dependencies, relationships, folders, or namespaces.
- Put each backend source file in the documented project and folder that owns its responsibility. Do not create alternate or empty convention folders.
- Define one reusable top-level type per file and name the file after it. A type used by only one class may be nested in that class; give a reused type its own correctly placed file.
- Preserve documented references and layer boundaries. Keep business behavior out of hosts, persistence code, helpers, mappers, extensions, options, and provider-specific infrastructure.
- Projects providing injectable services or options must expose registration through their documented `DI` structure; hosts remain composition roots.
- Architectural changes require explicit user approval and a matching update to `backend/README.md`.
- Do not install third-party packages without explicit user approval.

## Tests

- Cover every code change with relevant regression tests, update them with the implementation, and run the affected suite after each repository change. Work is incomplete while those tests fail.
- Delete tests only when their behavior is intentionally removed or replaced; retain equivalent coverage where applicable and explain the deletion.
- Give every test a human-readable scenario comment covering its input, context, assumptions, and expected outcome.
- Use only the official Microsoft testing SDK; do not add third-party testing SDKs.
