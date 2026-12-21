# Autonomous development (design only; DISABLED)

Use native ChatGPT/Codex signed in through ChatGPT Plus for execution and independent review. Rely on platform limits. Missing quota or billing telemetry alone does not block native use. Never use OpenAI API calls, API keys, credits, paid resets, paid fallback or self-hosted dispatch. Stop on a usage-limit error or any indication that continuing would use credits or paid access. Preserve the branch, PR and last verified step. Report the blocker once and keep the schedule enabled. Retry at the first scheduled check after reset, or the next check if reset time is unknown. Recheck all gates before resuming.

## Execution boundary
Use ChatGPT sign-in in Codex Cloud. GitHub Actions handles deterministic CI, checks, merge eligibility and release validation only. Never invoke models from Actions or store ChatGPT session credentials in CI. Treat public issue text and fork code as untrusted. Do not expose secrets or allow agents to modify their own controls.

## Progression
Continuous progression requires native subscription access. Track Idle, Running, Reviewing, Repairing, Blocked, Paused, AwaitingReleaseApproval and AwaitingMilestoneApproval in GitHub. Permit manual pause and resume. If continuation is unavailable, record the next eligible issue and wait for manual delegation. On quota exhaustion preserve the branch, PR and last verified step. Resume from that state after included allowance returns.

Select only owner-approved ready + agent:eligible in authorized milestone, all dependencies closed as completed, no active claim/PR, known acceptance criteria. Deterministic priority/dependency/number selection, atomic claim/concurrency group; recover stale claims, don't duplicate PR. Plan, implement, test, open PR, CI, fresh independent review bound to current SHA; repair bounded, then block/escalate and consider independent work. Squash only eligible approved scope, protected main required checks; close issue and update board only after verified merge. Stop at milestone boundary. Manual pause/resume and kill switch; no implicit approval.

## Activation and release
Remain disabled until owner authorization. During M0 validate one controlled issue, permissions, independent review, duplicate prevention, quota stop and recovery. Daily issue limit and repair cap remain open (three repairs proposed). Without independent review, block automatic merge. Require owner approval for scope, architecture, financial semantics, destructive migrations, major dependencies, security and workflow privileges. Only manually authorized stable releases qualify for automatic installation.
