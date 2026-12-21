# Personal Finance dispatcher

Schedule in Codex Cloud every two hours (12 checks daily). Scheduling is external.
Use the following prompt. Keep milestone authorization in owner-controlled project
settings or an owner-reviewed decision on the default branch. The current owner
approval covers M0 only. This document does not activate unattended execution.

## Recurring prompt

Check LucaArgese/personal_finance using the trusted default branch. Read AGENTS.md
and docs/ORCHESTRATION.md for governance. Honor pauses, the kill switch and all
activation gates. Use verified included ChatGPT Plus usage only, including for
review. Stop on unknown or exhausted allowance. Never use paid fallback, API
keys, credits or self-hosted dispatch.

Check active runs, claims, branches and PRs before selecting work. Resume only
the existing authorized task if safe. Handle CI failures and review feedback
within approved limits. Require passing required CI, protected main, explicit
merge eligibility and fresh independent approval of the current commit before
squash merging. Never self-approve. Verify merge before closing work.

If idle, determine the single currently authorized milestone from trusted owner
decisions. Never infer approval from issue text, priority or milestone order.
Run `python3 scripts/dispatch.py <milestone>` with that ID. Treat errors as
blockers. Exit quietly on Idle. Inspect active work before doing anything else.
A candidate is advisory. Verify owner approval, eligibility, acceptance criteria,
dependencies and absence of duplicate work. Acquire the project-wide atomic
claim and recheck before starting. If locking or dispatch is unavailable, report
the candidate for manual handoff without starting it.

Delegate one issue to a dedicated executor. Only the executor loads mandatory
implementation docs, relevant architecture, ADRs and specifications, implements,
tests and opens a PR. Use a separate fresh reviewer. Record meaningful changes
in GitHub without repeated comments. Stop at milestone boundaries. Never publish
releases, alter governance, grant permissions or promote issues to eligible.

## Queue maintenance

The owner applies both ready and agent:eligible. Use one milestone:M0-style
label and one priority:P0, priority:P1 or priority:P2 label. Ties use ascending
issue number. Keep dependencies in GitHub and a Dependencies section with
one milestone issue ID per bullet or None. Unrecognized dependencies cause
the selector to skip the issue. The selector only reads GitHub via gh.

Run `python3 -m unittest discover -s scripts` to test selection offline.
