"""Recover the PlayMode watchdog journal before artifact upload. Never replace Unity XML."""

import argparse
from collections import Counter
from pathlib import Path
import sys
import xml.etree.ElementTree as ET


def closed(path):
    # Cheap cutoff probe only. results.py still parses and gates both original files.
    try:
        with path.open("rb") as stream:
            stream.seek(max(0, path.stat().st_size - 256))
            return stream.read().rstrip().endswith(b"</test-run>")
    except OSError:
        return False


def recover(directory):
    root = ET.Element("test-run", result="Failed", label="CUT")
    suite = ET.SubElement(root, "test-suite", name="Partial PlayMode", result="Failed")
    counts = Counter()
    last = last_case = ""
    journal = directory / "playmode-events.tsv"
    if journal.exists():
        with journal.open(encoding="utf-8-sig", errors="replace") as rows:
            for row in rows:
                fields = row.rstrip("\n").split("\t")
                if not row.endswith("\n") or len(fields) != 6:
                    continue
                stamp, phase, kind, result, duration, name = fields
                last = f"{stamp} {phase} {kind} {name}"
                if kind == "case":
                    last_case = last
                    if phase == "FINISHED":
                        counts[result] += 1
                        ET.SubElement(suite, "test-case", fullname=name, result=result, duration=duration)
    root.set("total", str(sum(counts.values())))
    for result in ("Passed", "Failed", "Skipped", "Inconclusive"):
        root.set(result.lower(), str(counts[result]))
    ET.ElementTree(root).write(directory / "playmode-partial.xml", encoding="utf-8", xml_declaration=True)
    return last_case, last, sum(counts.values())


def note(path):
    if path.is_file():
        return path.read_text(encoding="utf-8", errors="replace").split("\n", 1)[0]
    return ""


def last_start(logs):
    # No log or no START is normal for a pre-test cut. Neither should abort recovery.
    last = ""
    try:
        path = max(logs.glob("playmode-tests-*.log"), key=lambda p: p.stat().st_mtime, default=None)
        if path:
            with path.open("rb") as stream:
                for line in stream:
                    if b"[HangWatchdog] START" in line:
                        last = line.decode(errors="replace").strip()
    except OSError:
        pass
    return last


def diagnose(directory, outcome, logs=Path("Builds/Logs")):
    hang = note(directory / "playmode-hang.txt")
    budget = note(directory / "playmode-budget.txt")
    complete = closed(directory / "playmode-results.xml")
    if complete and not hang and not budget and outcome != "cancelled":
        return ""
    directory.mkdir(exist_ok=True, parents=True)
    case, last, count = recover(directory)
    event = note(directory / "playmode-current-test.txt") or last or last_start(logs) or "no test recorded"
    cause = hang or budget or ("step cancelled" if outcome == "cancelled"
                               else "missing or unfinished Unity XML, check step time and editor exit")
    unit = "case" if count == 1 else "cases"
    message = f"PlayMode CUT — {cause}. {count} {unit} recorded. Last test event: {case or event}"
    if case and last != case:
        message += f". Last suite event: {last}"
    (directory / "playmode-cut.txt").write_text(message + "\n", encoding="utf-8")
    return message


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("outcome")
    args = parser.parse_args()
    message = diagnose(args.directory, args.outcome)
    if message:
        print(message)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
