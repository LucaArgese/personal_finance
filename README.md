# Personal Finance

Personal Finance is a shared household finance application for keeping our family's finances organized and understandable in one place.

The project is intended to provide a clear overview of our financial situation and help us make informed decisions together. It is currently in its initial development stage.

## Planned areas

- Cash flow, including income, expenses, transfers, and account balances
- Investments and portfolio insights
- Mortgage information and progress
- Additional household financial information as our needs evolve

## Project structure

```text
src/
├── backend/    Backend services and business logic
└── frontend/   User-facing application
```

The [`backend`](src/backend/README.md) README defines the backend architecture and technical direction. Its .NET 10 modular monolith now includes the Cash Flow domain and application workflows, SQL Server persistence, guarded local import storage, three bank CSV adapters, an executable HTTP API, and an independently runnable Hangfire import Engine. Product requirements for the first backend capability are defined in the [Cash Flow PRD](src/backend/documents/cashflow-prd.md). The `frontend` folder will contain its own README when its architecture and development workflow are established.
