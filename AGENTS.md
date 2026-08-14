# Repository Guardrails

These rules apply across the entire repository. More specific instructions in nested `AGENTS.md` files supplement these rules for their directory trees.

## Project structure

- This project is a shared household finance application covering areas such as cash flow, investments, and mortgage management.
- `src/backend` owns backend services and business logic. Follow `src/backend/AGENTS.md` and its README before changing that area.
- `src/frontend` owns the user-facing application. Follow its local documentation and instructions when they are added.
- Keep technical implementation details in the README belonging to the relevant source area; keep the root README focused on the project-level overview.
- Use the modern `.slnx` format for .NET solution files; do not add legacy `.sln` files.
- Declare NuGet package usage with versionless `PackageReference` items in the project that uses each package. Declare every package version centrally in the solution-level `Directory.Packages.props`; do not place package versions in project files.

## Documentation

- Keep documentation accurate whenever behavior, architecture, setup, dependencies, assumptions, or supported capabilities change.
- Update the README nearest to the changed code with the relevant technical details.
- Agents MUST update every applicable parent README in the same change when information presented at a higher level is affected, including the root `README.md`. Work is incomplete while a higher-level README is inaccurate or omits important project-level information.
- Keep comments accurate when behavior, inputs, assumptions, or outcomes change.
- Comment non-obvious assumptions at the relevant branch or line, explaining why they are valid and how they affect behavior. Do not comment obvious logic.

## Changes and tests

- Respect the ownership, architecture, naming, dependency, and testing rules defined by the nearest applicable `AGENTS.md`.
- Cover every code change with relevant regression tests, update them with the implementation, and run the affected suite after each repository change. Work is incomplete while those tests fail.
- Delete tests only when their behavior is intentionally removed or replaced; retain equivalent coverage where applicable and explain the deletion.
