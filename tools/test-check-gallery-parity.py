"""Run with python -B tools/test-check-gallery-parity.py."""

import importlib.util
from pathlib import Path
import unittest


spec = importlib.util.spec_from_file_location(
    "check_gallery_parity", Path(__file__).with_name("check-gallery-parity.py")
)
checker = importlib.util.module_from_spec(spec)
spec.loader.exec_module(checker)


def row(**overrides):
    return {
        "category": "Inputs",
        "entry": "Button",
        "nativeCounterpart": "identified",
        "static": "diagnostic",
        "motion": "diagnostic",
        "strictPass": False,
        **overrides,
    }


def matrix(*rows, **overrides):
    return {
        "format": 1,
        "catalogEntries": len(rows),
        "skipped": 0,
        "entries": list(rows),
        **overrides,
    }


class CoverageTests(unittest.TestCase):
    def test_diagnostics_are_not_strict_and_shell_counts_are_separate(self):
        report = checker.summarize(matrix(
            row(),
            row(entry="Pending", static="not_captured", motion="not_captured",
                nativeCounterpart="unchecked"),
            galleryShell=[{
                "entry": "Sidebar", "static": "diagnostic", "motion": "diagnostic",
                "strictPass": False,
            }],
        ))
        self.assertEqual(report["catalog"]["static"], {"not_captured": 1, "diagnostic": 1, "exact": 0})
        self.assertEqual(report["catalog"]["nativeCounterpart"], {"identified": 1, "unchecked": 1})
        self.assertEqual(report["catalog"]["strictPass"], 0)
        self.assertEqual(report["catalog"]["neitherCaptured"], 1)
        self.assertEqual(report["galleryShell"]["entries"], 1)

    def test_strict_diagnostic_claim_is_invalid(self):
        with self.assertRaisesRegex(ValueError, "strict pass requires exact"):
            checker.summarize(matrix(row(strictPass=True)))

    def test_a_declared_exact_pair_is_counted(self):
        report = checker.summarize(matrix(row(static="exact", motion="exact", strictPass=True)))
        self.assertEqual(report["catalog"]["strictPass"], 1)

    def test_strict_requires_identified_native_counterpart(self):
        with self.assertRaisesRegex(ValueError, "identified native counterpart"):
            checker.summarize(matrix(row(static="exact", motion="exact", strictPass=True,
                                         nativeCounterpart="unchecked")))

    def test_motion_not_applicable_requires_a_note(self):
        with self.assertRaisesRegex(ValueError, "document why motion"):
            checker.summarize(matrix(row(motion="not_applicable")))

    def test_wrong_total_duplicate_and_nonboolean_strict_are_invalid(self):
        for data in (
            matrix(row(), catalogEntries=2),
            matrix(row(), row()),
            matrix(row(strictPass="false")),
        ):
            with self.subTest(data=data), self.assertRaises(ValueError):
                checker.summarize(data)


if __name__ == "__main__":
    unittest.main()

