"""Divide the EditMode and PlayMode suites between two jobs each, and prove afterwards that nothing was left out.

  playmode_halves.py filter SUITE     print the -testFilter value of editmode-a, editmode-b, playmode-a or playmode-b
  playmode_halves.py gate DIR RESULT  judge the four reports in DIR. RESULT is the four jobs' joint result

Half b is every class whose name starts with a letter in HALF_B or EDIT_HALF_B. Half a is everything else, so a
new class always belongs to a half without being listed anywhere. Times: docs/tooling/playmode-time-budget.md.
"""

import argparse
from collections import Counter
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

import results


# One unbroken stretch of the run order keeps nearly every class behind the same class as before.
HALF_B = "F-R"
EDIT_HALF_B = "M-T"

# Both filters are written as an exclusion ("!"). A filter that INCLUDES names also wakes the matching
# [Explicit] tests, such as hour-long picture runs. An exclusion leaves them skipped, as an unfiltered run does.
# The framework tries a pattern on a test and on every suite above it, so "everything but half b" must not
# match the suites that hold half b: the project, the assembly (.dll) and the namespaces down to PlayMode.
#
# EditMode classes live in some twenty namespaces, so there the class is found by its own name: the first part
# that ends in "Tests" with something before it. A class named otherwise would run in both halves, and the gate
# would say so.
_EDIT_CLASS = r"^((?!\w+Tests\b)\w+\.)*"
FILTERS = {
    "editmode-a": rf"!{_EDIT_CLASS}[{EDIT_HALF_B}]\w*Tests\b",
    "editmode-b": rf"!{_EDIT_CLASS}(?![{EDIT_HALF_B}])\w+Tests\b",
    "playmode-a": rf"!^HiddenHarbours\.Tests\.PlayMode\.[{HALF_B}]",
    "playmode-b": rf"!^(?!HiddenHarbours(\.Tests(\.PlayMode(\.[{HALF_B}]|$)|$)|$))(?!.*\.dll$).*\.",
}

PLATFORMS = {"EditMode": "editmode", "PlayMode": "playmode"}
HALVES = "ab"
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


def judge_halves(directory, platform, prefix, summaries):
    """Problems in how one suite's two halves, taken together, cover what its assemblies hold."""
    problems = []
    lists = {}
    for half in HALVES:
        name = f"{prefix}-{half}-known.tsv"
        try:
            lists[half] = read_known(directory / name)
        except (OSError, ValueError) as error:
            problems.append(f"{name}: no usable list of test classes ({error})")
    if len(lists) == 2 and lists["a"] != lists["b"]:
        odd = sorted(name for name, _ in lists["a"].items() ^ lists["b"].items())
        problems.append(f"the two {platform} halves were built with different test classes: "
                        + ", ".join(dict.fromkeys(odd)))
    reports = {half: f"{prefix}-{half}-results.xml" for half in HALVES}
    ran = {half: summaries[report].fixtures for half, report in reports.items() if report in summaries}
    if lists and len(ran) == 2:
        for known in lists.values():
            problems += [f"{platform} {problem}" for problem in coverage(known, ran)
                         if f"{platform} {problem}" not in problems]
        print(f"\n{platform} classes: {len(ran['a'])} in half a + {len(ran['b'])} in half b, "
              f"{len(next(iter(lists.values())))} in the assemblies")
    return problems


def gate(directory, jobs):
    problems = []
    if jobs != "success":
        problems.append(f"the four test jobs ended as '{jobs or 'unknown'}', not 'success'")
    summaries = {}
    for name in (f"{suite}-results.xml" for suite in FILTERS):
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

    for platform, prefix in PLATFORMS.items():
        problems += judge_halves(directory, platform, prefix, summaries)
    print()
    for problem in problems:
        print(f"ERROR: {problem}")
    if not problems:
        print("All four jobs ran and passed, and every class ran in exactly one half of its suite.")
    return 1 if problems else 0


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("filter").add_argument("suite", choices=sorted(FILTERS))
    judge = commands.add_parser("gate")
    judge.add_argument("directory", type=Path)
    judge.add_argument("jobs")
    args = parser.parse_args(argv)
    if args.command == "filter":
        print(FILTERS[args.suite])
        return 0
    return gate(args.directory, args.jobs)


if __name__ == "__main__":
    sys.exit(main())
