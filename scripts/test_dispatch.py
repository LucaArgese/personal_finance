import unittest

from dispatch import select


def issue(n, priority="P0", extra=()):
    tags = ["ready", "agent:eligible", "milestone:M0", "priority:" + priority, *extra]
    return dict(number=n, labels=[dict(name=t) for t in tags], state="open",
                title=f"M0-{n:02} — Example", assignees=[], body="## Dependencies\nNone")


class Queue(unittest.TestCase):
    def pick(self, *items, blockers=()):
        return select(items, "M0", lambda n: blockers)

    def test_order(self):
        self.assertEqual(self.pick(issue(1, "P1"), issue(4), issue(3)), "Candidate #3")

    def test_exclusions(self):
        for tag in ("blocked", "needs-decision", "agent:human-approval", "milestone:M1"):
            self.assertEqual(self.pick(issue(1, extra=[tag])), "Idle")
        for field in ({"assignees": [1]}, {"labels": []}, {"body": ""}):
            self.assertEqual(self.pick(issue(1) | field), "Idle")

    def test_active(self):
        for item in (issue(2, extra=["in-progress"]), issue(2) | {"pull_request": {}}):
            self.assertEqual(self.pick(issue(1), item), "Inspect active work")

    def test_dependencies(self):
        child = issue(3) | {"body": "## Dependencies\r\n- M0-01\r\n\r\n## Acceptance criteria"}
        parent = issue(1) | dict(state="closed", state_reason="not_planned")
        self.assertEqual(self.pick(child), "Idle")
        self.assertEqual(self.pick(child, parent), "Idle")
        parent["state_reason"] = "completed"
        self.assertEqual(self.pick(child, parent, blockers=[issue(2)]), "Idle")
        self.assertEqual(self.pick(child, parent), "Candidate #3")
