import tempfile
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

import playmode_cut
import results


class PlayModeCutTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.directory = Path(temp.name)
        self.original = self.directory / "playmode-results.xml"
        self.partial = self.directory / "playmode-partial.xml"
        self.events = self.directory / "playmode-events.tsv"

    def test_step_kill_before_first_case_is_explicit_and_red(self):
        message = playmode_cut.diagnose(self.directory, "failure", self.directory)
        self.assertIn("no test recorded", message)
        self.assertIn("PlayMode CUT", message)
        self.assertFalse(self.original.exists())
        self.assertEqual(ET.parse(self.partial).getroot().get("total"), "0")
        self.assertTrue(results.read_results(self.partial).problems())

    def test_torn_last_row_and_unfinished_case_do_not_become_results(self):
        self.original.write_bytes(b"<test-run>")
        self.events.write_bytes(
            b"t\tSTART\tsuite\t\t0\tFixture\r\n"
            b"t\tFINISHED\tcase\tPassed\t1.2\tA & B\r\n"
            b"t\tFINISHED\tcase\tSkipped\t0\tGpu\n"
            b"t\tSTART\tcase\t\t0\tStill running\n"
            b"t\tFINISHED\tcase\tPassed\t0\tStill run")
        message = playmode_cut.diagnose(self.directory, "success")
        self.assertIn("START case Still running", message)
        self.assertEqual(self.original.read_bytes(), b"<test-run>")
        summary = results.read_results(self.partial)
        self.assertEqual(dict(summary.counts), {"Passed": 1, "Skipped": 1})
        self.assertTrue(summary.problems())
        self.assertEqual(ET.parse(self.partial).find(".//test-case").get("fullname"), "A & B")

    def test_hang_names_last_case_and_suite(self):
        self.events.write_bytes(b"t\tFINISHED\tcase\tFailed\t10\tBad\nt\tSTART\tsuite\t\t0\tNext\n")
        (self.directory / "playmode-hang.txt").write_text("HANG: gap\nstacks")
        message = playmode_cut.diagnose(self.directory, "failure")
        for text in ("HANG: gap", "FINISHED case Bad", "START suite Next"):
            self.assertIn(text, message)
        self.assertEqual(results.read_results(self.partial).counts["Failed"], 1)

    def test_budget_and_fallback(self):
        (self.directory / "playmode-budget.txt").write_text("budget expired\n")
        log = self.directory / "playmode-tests-1.log"
        log.write_bytes(b"[HangWatchdog] START First\nnoise\n[HangWatchdog] START Case\n")
        message = playmode_cut.diagnose(self.directory, "failure", self.directory)
        self.assertIn("[HangWatchdog] START Case", message)
        self.assertIn("budget expired", message)

    def test_complete_assertion_failure_is_not_a_cut(self):
        self.original.write_bytes(b'<test-run result="Failed"></test-run>\r\n')
        self.assertEqual(playmode_cut.diagnose(self.directory, "failure"), "")
        self.assertFalse(self.partial.exists())
        self.assertIn("step cancelled", playmode_cut.diagnose(self.directory, "cancelled"))
