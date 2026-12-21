import unittest

from dispatch import connector_pages, select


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


class Connector(unittest.TestCase):
    def test_pagination(self):
        path = "issues?state=all"
        prefix = "https://api.github.com/repos/LucaArgese/personal_finance/issues?state=all&per_page=100&page="
        data = {prefix + "1": [issue(n) for n in range(100)]}
        with self.assertRaises(ValueError):
            connector_pages(data, path)
        data[prefix + "2"] = [issue(101)]
        self.assertEqual(len(connector_pages(data, path)), 101)

    def test_missing_blockers_never_mean_unblocked(self):
        path = "issues/3/dependencies/blocked_by"
        url = f"https://api.github.com/repos/LucaArgese/personal_finance/{path}?per_page=100&page=1"
        for data in ({}, {url: {"message": "Forbidden"}}):
            with self.assertRaises(ValueError):
                connector_pages(data, path)
        self.assertEqual(connector_pages({url: []}, path), [])
