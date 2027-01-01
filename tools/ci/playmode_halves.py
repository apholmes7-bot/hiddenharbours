"""Divide the PlayMode suite between two jobs, and prove afterwards that nothing was left out.

  playmode_halves.py filter a|b       print that half's -testFilter value
  playmode_halves.py gate DIR RESULT  judge the three reports in DIR. RESULT is the three jobs' joint result

Half b is every class whose name starts with a letter in HALF_B. Half a is everything else, so a new
class always belongs to a half without being listed anywhere. Times: docs/tooling/playmode-time-budget.md.
"""

import argparse
from collections import Counter
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

import results


# One unbroken stretch of the run order keeps nearly every class behind the same class as before.
HALF_B = "F-R"

# Both filters are written as an exclusion ("!"). A filter that INCLUDES names also wakes the matching
# [Explicit] tests, such as hour-long picture runs. An exclusion leaves them skipped, as an unfiltered run does.
# The framework tries a pattern on a test and on every suite above it, so "everything but half b" must not
# match the suites that hold half b: the project, the assembly (.dll) and the namespaces down to PlayMode.
FILTERS = {
    "a": rf"!^HiddenHarbours\.Tests\.PlayMode\.[{HALF_B}]",
    "b": rf"!^(?!HiddenHarbours(\.Tests(\.PlayMode(\.[{HALF_B}]|$)|$)|$))(?!.*\.dll$).*\.",
}

EDIT = "editmode-results.xml"
HALVES = {half: (f"playmode-{half}-results.xml", f"playmode-{half}-known.tsv") for half in FILTERS}
MAX_NAMES = 40


def read_known(path):
    """The fixtures the test assemblies hold, as PlayModeHangWatchdog wrote them before filtering."""
    known = {}
    for row in path.read_text(encoding="utf-8-sig").splitlines():
        name, count = row.rsplit("\t", 1)
        if name in known:
            raise ValueError(f"{name} is listed twice")
        known[name] = int(count)
    if not known:
        raise ValueError("no test class is listed")
    return known


def coverage(known, ran):
    """Problems in how the two halves (Counters of cases by fixture) cover the known fixtures."""
    problems = []

    def add(title, names):
        names = sorted(names)
        if names:
            more = f" and {len(names) - MAX_NAMES} more" if len(names) > MAX_NAMES else ""
            problems.append(f"{title} ({len(names)}): " + ", ".join(names[:MAX_NAMES]) + more)

    both = ran["a"] + ran["b"]
    add("classes that ran in NEITHER half", known.keys() - both.keys())
    add("classes that ran in BOTH halves", ran["a"].keys() & ran["b"].keys())
    add("classes that ran but are not in the assemblies' list", both.keys() - known.keys())
    add("classes that reported a different number of tests than the assemblies hold",
        (f"{name} {both[name]} of {known[name]}" for name in known.keys() & both.keys()
         if both[name] != known[name] and not (name in ran["a"] and name in ran["b"])))
    return problems


def gate(directory, jobs):
    problems = []
    if jobs != "success":
        problems.append(f"the three test jobs ended as '{jobs or 'unknown'}', not 'success'")
    summaries = {}
    for name in (EDIT, *(report for report, _ in HALVES.values())):
        try:
            summary = results.read_results(directory / name)
        except (OSError, ValueError, ET.ParseError) as error:
            problems.append(f"{name}: no complete report ({error})")
            continue
        summaries[name] = summary
        if results.report(name, summary):
            problems.append(f"{name}: not a good result, see above")
        if not summary.counts["Passed"]:
            problems.append(f"{name}: not one test passed")

    lists = {}
    for half, (_, name) in HALVES.items():
        try:
            lists[half] = read_known(directory / name)
        except (OSError, ValueError) as error:
            problems.append(f"{name}: no usable list of test classes ({error})")
    if len(lists) == 2 and lists["a"] != lists["b"]:
        odd = sorted(name for name, _ in lists["a"].items() ^ lists["b"].items())
        problems.append("the two halves were built with different test classes: " + ", ".join(dict.fromkeys(odd)))
    ran = {half: summaries[report].fixtures for half, (report, _) in HALVES.items() if report in summaries}
    if lists and len(ran) == 2:
        for known in lists.values():
            problems += [problem for problem in coverage(known, ran) if problem not in problems]
        print(f"\nPlayMode classes: {len(ran['a'])} in half a + {len(ran['b'])} in half b, "
              f"{len(next(iter(lists.values())))} in the assemblies")
    print()
    for problem in problems:
        print(f"ERROR: {problem}")
    if not problems:
        print("All three jobs ran and passed, and every PlayMode class ran in exactly one half.")
    return 1 if problems else 0


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("filter").add_argument("half", choices=sorted(FILTERS))
    judge = commands.add_parser("gate")
    judge.add_argument("directory", type=Path)
    judge.add_argument("jobs")
    args = parser.parse_args(argv)
    if args.command == "filter":
        print(FILTERS[args.half])
        return 0
    return gate(args.directory, args.jobs)


if __name__ == "__main__":
    sys.exit(main())
