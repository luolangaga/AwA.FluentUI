"""Validate a gallery-parity matrix and report declared coverage, not image results."""

import argparse
from collections import Counter
import json
from pathlib import Path


DEFAULT_MATRIX = Path(__file__).with_name("gallery-parity-matrix.json")
STATIC_STATES = ("not_captured", "diagnostic", "exact")
MOTION_STATES = (*STATIC_STATES, "not_applicable")
NATIVE_IDENTIFIED = {"confirmed", "identified", "yes"}


def nonempty_text(value):
    return isinstance(value, str) and bool(value.strip())


def count_states(values, ordered):
    counts = Counter(values)
    return {state: counts[state] for state in ordered}


def summarize_rows(rows, label, is_catalog):
    if not isinstance(rows, list):
        raise ValueError(f"{label} must be an array")

    names = set()
    native = Counter()
    for i, row in enumerate(rows):
        where = f"{label}[{i}]"
        if not isinstance(row, dict) or not nonempty_text(row.get("entry")):
            raise ValueError(f"{where} must have a nonempty entry")
        where += f" ({row['entry']})"
        if is_catalog and not nonempty_text(row.get("category")):
            raise ValueError(f"{where} must have a nonempty category")
        identity = (row.get("category"), row["entry"]) if is_catalog else row["entry"]
        if identity in names:
            raise ValueError(f"{where} duplicates an existing entry")
        names.add(identity)

        if row.get("static") not in STATIC_STATES:
            raise ValueError(f"{where}.static must be one of {', '.join(STATIC_STATES)}")
        if row.get("motion") not in MOTION_STATES:
            raise ValueError(f"{where}.motion must be one of {', '.join(MOTION_STATES)}")
        if type(row.get("strictPass")) is not bool:
            raise ValueError(f"{where}.strictPass must be a JSON boolean")

        counterpart = row.get("nativeCounterpart")
        if is_catalog and not nonempty_text(counterpart):
            raise ValueError(f"{where}.nativeCounterpart must be a nonempty status")
        if counterpart is not None:
            if not nonempty_text(counterpart):
                raise ValueError(f"{where}.nativeCounterpart must be a nonempty status")
            native[counterpart] += 1
        if row["motion"] == "not_applicable" and not nonempty_text(row.get("note")):
            raise ValueError(f"{where} must document why motion is not applicable")

        if row["strictPass"]:
            if row["static"] != "exact" or row["motion"] not in {"exact", "not_applicable"}:
                raise ValueError(f"{where}: a strict pass requires exact static and exact or documented non-applicable motion")
            if is_catalog and counterpart not in NATIVE_IDENTIFIED:
                raise ValueError(f"{where}: a strict pass requires an identified native counterpart")

    result = {
        "entries": len(rows),
        "static": count_states((row["static"] for row in rows), STATIC_STATES),
        "motion": count_states((row["motion"] for row in rows), MOTION_STATES),
        "strictPass": sum(row["strictPass"] for row in rows),
        "neitherCaptured": sum(row["static"] == row["motion"] == "not_captured" for row in rows),
    }
    if is_catalog or native:
        result["nativeCounterpart"] = dict(sorted(native.items()))
    return result


def summarize(matrix):
    if not isinstance(matrix, dict) or type(matrix.get("format")) is not int or matrix["format"] != 1:
        raise ValueError("expected a format-1 gallery-parity matrix")
    declared = matrix.get("catalogEntries")
    skipped = matrix.get("skipped", 0)
    if type(declared) is not int or declared < 0 or type(skipped) is not int or skipped < 0:
        raise ValueError("catalogEntries and skipped must be nonnegative integers")

    catalog = summarize_rows(matrix.get("entries"), "entries", is_catalog=True)
    if declared != catalog["entries"] + skipped:
        raise ValueError("catalogEntries must equal the number of entries plus skipped")
    return {
        "format": 1,
        "catalogEntries": declared,
        "skipped": skipped,
        "catalog": catalog,
        "galleryShell": summarize_rows(matrix.get("galleryShell", []), "galleryShell", is_catalog=False),
    }


def print_report(report):
    print(f"Catalog: {report['catalogEntries']} declared, {report['skipped']} skipped")
    for title, key in (("Catalog entries", "catalog"), ("Gallery shell (separate)", "galleryShell")):
        section = report[key]
        print(f"{title}: {section['entries']}")
        for field in ("static", "motion", "nativeCounterpart"):
            if field in section:
                counts = ", ".join(f"{status}={count}" for status, count in section[field].items())
                print(f"  {field}: {counts or '(none)'}")
        print(f"  neither captured: {section['neitherCaptured']}")
        print(f"  strict passes declared: {section['strictPass']}/{section['entries']}")
    print("Diagnostic evidence is not a strict pass. This report does not inspect capture files.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("matrix", nargs="?", type=Path, default=DEFAULT_MATRIX)
    parser.add_argument("--json", action="store_true", help="emit a stable JSON summary")
    args = parser.parse_args()
    try:
        matrix = json.loads(args.matrix.read_text(encoding="utf-8-sig"))
        report = summarize(matrix)
    except (OSError, ValueError) as exc:
        parser.error(f"{args.matrix}: {exc}")
    if args.json:
        print(json.dumps(report, indent=2))
    else:
        print_report(report)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

