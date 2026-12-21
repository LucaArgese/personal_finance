# Personal Finance

Local-first household financial monitoring, built in Rust. The current bootstrap binary exits successfully without output. It has no application features yet.

## Native Linux development

Install rustup and a system linker (on Ubuntu, install `build-essential`). From the repository root, rustup selects Rust 1.100.1 with rustfmt and Clippy. The crate uses edition 2024.

```sh
cargo build --locked
cargo fmt --all -- --check
cargo clippy --locked --all-targets --all-features -- -D warnings
cargo test --locked
cargo build --release --locked
```

## Project documents

- [Roadmap](ROADMAP.md)
- [Product](docs/PRODUCT.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Domain](docs/DOMAIN.md)
- [Import pipeline](docs/IMPORT_PIPELINE.md)
- [Reporting](docs/REPORTING.md)
- [Security](docs/SECURITY.md)
- [Testing](docs/TESTING.md)
- [Deployment](docs/DEPLOYMENT.md)
- [Orchestration](docs/ORCHESTRATION.md)
- [Agent instructions](AGENTS.md)
- [Backlog](docs/BACKLOG.md)

Never upload real financial data or credentials. This project uses the [MIT License](LICENSE).
