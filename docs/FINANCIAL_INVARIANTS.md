# Financial invariants
Each invariant requires automated regression tests and property tests where applicable.
- FIN-001 Exact decimals for monetary calculation; explicit currency and rounding.
- FIN-002 Repeated and overlapping imports idempotent.
- FIN-003 Reprocessing preserves manual overrides/splits/confirmed links or flags conflict.
- FIN-004 Confirmed internal transfers do not inflate consolidated external inflow/outflow; boundary scope is explicit.
- FIN-005 Split sum equals original signed amount exactly; no double count.
- FIN-006 Every imported entity traces to source(s).
- FIN-007 Original bytes and raw records immutable.
- FIN-008 Failed publication leaves previous valid data unchanged.
- FIN-009 Reconciled statement closing = opening + signed movements per account/currency/period; unexplained mismatch visible.
- FIN-010 Aggregates equal drill-down sum; categories and uncategorized reconcile.
- FIN-011 Never sum different currencies without explicit conversion rate/date; missing FX marked.
- FIN-012 Unknown coverage, incomplete statements and stale balances are not zero.
- FIN-013 Legitimate identical transactions remain distinct.
- FIN-014 Dry run/preview never modifies published entities.
- FIN-015 No projections or unsupported net worth/consumption estimates in M1.
