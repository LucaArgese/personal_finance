"""Read-only queue selection. Run on the trusted default branch."""
import json
import re
import subprocess

REPO = "LucaArgese/personal_finance"


def pages(path):
    result = subprocess.check_output(
        ["gh", "api", "--paginate", f"repos/{REPO}/{path}" + ("&" if "?" in path else "?") + "per_page=100",
         "--jq", ".[] | @json"]
    )
    return [json.loads(line) for line in result.splitlines()]


def labels(issue):
    return {label["name"] for label in issue["labels"]}


def completed(issue):
    return issue["state"] == "closed" and issue["state_reason"] == "completed"


def dependencies_done(issue, issues, blockers):
    section = re.search(r"^## Dependencies[ \t]*\n(.*?)(?=^## |\Z)",
                        (issue["body"] or "").replace("\r\n", "\n"), re.M | re.S)
    if not section:
        return False
    deps = section[1].strip()
    if not deps:
        return False
    if deps.lower() not in ("none", "none."):
        for key in re.split(r"[,\s]+", re.sub(r"^- ", "", deps, flags=re.M)):
            if not re.fullmatch(r"M\d+(?:\.\d+)?-\d+", key):
                return False
            matches = [i for i in issues if "pull_request" not in i and i["title"].split()[:1] == [key]]
            if len(matches) != 1 or not completed(matches[0]):
                return False
    return all(completed(i) for i in blockers(issue["number"]))


def select(issues, milestone, blockers):
    opened = [i for i in issues if i["state"] == "open"]
    if any("pull_request" in i or labels(i) & {"in-progress", "needs-review"}
           for i in opened):
        return "Inspect active work"
    candidates = []
    for i in opened:
        tags = labels(i)
        if not {"ready", "agent:eligible"} <= tags or i["assignees"]:
            continue
        if tags & {"blocked", "needs-decision", "agent:human-approval"}:
            continue
        if {t for t in tags if t.startswith("milestone:")} != {"milestone:" + milestone}:
            continue
        priorities = [t for t in tags if t.startswith("priority:")]
        if len(priorities) == 1 and priorities[0] in ("priority:P0", "priority:P1", "priority:P2"):
            candidates.append((priorities[0], i["number"], i))
    for _, number, issue in sorted(candidates):
        if dependencies_done(issue, issues, blockers):
            return f"Candidate #{number}"
    return "Idle"


if __name__ == "__main__":
    import sys

    milestone, = sys.argv[1:]
    print(select(pages("issues?state=all"), milestone,
                 lambda n: pages(f"issues/{n}/dependencies/blocked_by")))
