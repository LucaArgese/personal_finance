# Open decisions and activation checklist
- License: MIT proposed, not selected; do not create license until approved.
- Exact stable Rust/PostgreSQL and library versions, Apalis compatibility/retry semantics and SQLx precision mapping verify M0.
- UI language English, multi-currency/EUR, individual/joint reporting and historical coverage are working defaults; confirm where needed; FX provider/rate date/rounding and UI theme pending. Missing conversion must not be estimated.
- Actual ABN AMRO/bunq/Revolut export formats and synthetic representative fixtures needed; avoid real statement uploads. Provider priority follows fixture availability.
- WSL LAN firewall + local HTTPS certificate trust and update artifact verification to validate. Backup path/retention confirm; plain automatic backups approved.
- Orchestration remains off: explicit milestone approval, verify included Plus access, quota handling and subscription-only continuation, daily issue limit, max repairs (3 proposed), protected checks and independent reviewer, manual pause, workflow dispatch/recovery and public contribution security must be validated.
- Visibility public verified 2026-12-20. Auto-merge currently disabled; configuration deferred. Native milestones/labels/Projects may need manual setup if connector cannot create them. See backlog manifest.
- No application implementation, workflows, credentials or releases in this preparation.
