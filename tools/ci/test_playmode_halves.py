import contextlib
import io
from pathlib import Path
import re
import tempfile
import unittest

import playmode_halves as halves

NS = "HiddenHarbours.Tests.PlayMode."
A = {NS + "ArrivalPlayTests": 2, NS + "SailPlayTests": 1, "HiddenHarbours.Tests.Audio.MusicPlayTests": 1}
B = {NS + "FishingPlayTests": 3, NS + "RoadPlayTests": 1}


def excluded(pattern, name):
    """The framework's rule for "!pattern": out when the test or any suite above it matches.

    The suites are the product, the assembly and each namespace, then the fixture, then the case.
    """
    assert pattern.startswith("!")
    parts = name.split(".")
    above = ["Hidden Harbours", "HiddenHarbours.Tests.PlayMode.dll", "HiddenHarbours.Tests.Audio.PlayMode.dll"]
    above += [".".join(parts[:i]) for i in range(1, len(parts) + 1)] + [name + ".ACase"]
    return any(re.search(pattern[1:], suite) for suite in above)


def report(fixtures, outcome="Passed"):
    total = sum(fixtures.values())
    suites = "".join(f'<test-suite type="TestFixture" fullname="{name}">'
                     # An inherited case names its base class: the gate must go by the fixture.
                     + f'<test-suite type="ParameterizedMethod"><test-case classname="Base" fullname="{name}.T" '
                       f'result="{outcome}"/></test-suite>' * count + "</test-suite>"
                     for name, count in fixtures.items())
    return (f'<test-run total="{total}" {outcome.lower()}="{total}" result="{outcome}">'
            f'<test-suite type="Assembly">{suites}</test-suite></test-run>')


class FilterTests(unittest.TestCase):
    def test_every_class_belongs_to_exactly_one_half(self):
        names = [NS + initial + "xPlayTests" for initial in "ABCDEFGHIJKLMNOPQRSTUVWXYZ_az"]
        names += [NS + "Boats.DeepTests", NS + "Fish.DeepTests", "HiddenHarbours.Tests.Audio.FootTests",
                  "HiddenHarbours.Tests.World.GullTests", "Elsewhere.FooTests"]
        for name in names:
            with self.subTest(name=name):
                self.assertNotEqual(excluded(halves.FILTERS["a"], name), excluded(halves.FILTERS["b"], name))

    def test_the_two_longest_classes_are_apart(self):
        self.assertFalse(excluded(halves.FILTERS["a"], NS + "DoryAtSeaLevelPlayTests"))
        self.assertFalse(excluded(halves.FILTERS["b"], NS + "FishingAsANewPlayerPlayTests"))

    def test_neither_filter_can_wake_explicit_tests_or_be_split_up(self):
        for pattern in halves.FILTERS.values():
            self.assertTrue(pattern.startswith("!"))
            self.assertNotRegex(pattern, r"[;'\s]")


class GateTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.directory = Path(temp.name)
        self.write("editmode-results.xml", report({"Edit": 2}))
        self.write("playmode-a-results.xml", report(A))
        self.write("playmode-b-results.xml", report(B))
        self.known({**A, **B})

    def write(self, name, text):
        (self.directory / name).write_text(text, encoding="utf-8")

    def known(self, fixtures, which="ab"):
        for half in which:
            self.write(f"playmode-{half}-known.tsv", "".join(f"{n}\t{c}\n" for n, c in fixtures.items()))

    def judge(self, jobs="success"):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = halves.main(["gate", str(self.directory), jobs])
        return code, out.getvalue()

    def red(self, text, jobs="success"):
        code, out = self.judge(jobs)
        self.assertEqual(code, 1, out)
        self.assertIn(text, out)

    def test_complete_halves_are_green(self):
        code, out = self.judge()
        self.assertEqual(code, 0, out)
        self.assertIn("3 in half a + 2 in half b, 5 in the assemblies", out)

    def test_a_job_that_did_not_succeed_is_red(self):
        for jobs in ("failure", "cancelled", "skipped", ""):
            with self.subTest(jobs=jobs):
                self.red("not 'success'", jobs)

    def test_each_missing_or_torn_file_is_red(self):
        for path in sorted(self.directory.iterdir()):
            whole = path.read_bytes()
            for spoiled in (None, b"", whole[:len(whole) // 2]):
                with self.subTest(name=path.name, size=None if spoiled is None else len(spoiled)):
                    path.unlink() if spoiled is None else path.write_bytes(spoiled)
                    self.red("ERROR: ")
                    path.write_bytes(whole)
        self.assertEqual(self.judge()[0], 0)

    def test_an_empty_or_wholly_skipped_report_is_red(self):
        for name, fixtures in (("editmode", {"Edit": 2}), ("playmode-a", A), ("playmode-b", B)):
            with self.subTest(name=name):
                self.write(f"{name}-results.xml", report({}))
                self.red("ZERO TESTS MATCHED")
                self.write(f"{name}-results.xml", report(fixtures, "Skipped"))
                self.red("not one test passed")
                self.write(f"{name}-results.xml", report(fixtures))

    def test_a_failed_test_is_red(self):
        self.write("playmode-b-results.xml", report(B, "Failed"))
        self.red("not a good result")

    def test_a_class_in_neither_half_is_red(self):
        self.known({**A, **B, NS + "GhostPlayTests": 4})
        self.red(f"NEITHER half (1): {NS}GhostPlayTests")

    def test_a_class_in_both_halves_is_red(self):
        self.write("playmode-b-results.xml", report({**B, NS + "SailPlayTests": 1}))
        self.red(f"BOTH halves (1): {NS}SailPlayTests")

    def test_a_class_that_ran_only_in_part_is_red(self):
        self.write("playmode-b-results.xml", report({**B, NS + "FishingPlayTests": 2}))
        self.red("FishingPlayTests 2 of 3")

    def test_an_unknown_class_and_differing_lists_are_red(self):
        self.known(A)
        self.red("not in the assemblies' list")
        self.known({**A, **B, NS + "GhostPlayTests": 4}, "b")
        self.red("different test classes")


if __name__ == "__main__":
    unittest.main()
