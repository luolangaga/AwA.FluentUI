"""Run with python -B tools/test-convert-gallery-wgc-sequence.py."""

import importlib.util
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest


spec = importlib.util.spec_from_file_location(
    "convert_gallery_wgc_sequence", Path(__file__).with_name("convert-gallery-wgc-sequence.py")
)
converter = importlib.util.module_from_spec(spec)
spec.loader.exec_module(converter)


class ConverterTests(unittest.TestCase):
    def setUp(self):
        self.temp = TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.capture = self.root / "capture.json"

    def fixture(self, ticks, labels=None):
        labels = labels or [f"{i}.png" for i in range(len(ticks))]
        for label in labels:
            if Path(label).name == label:
                (self.root / label).touch()
        self.capture.write_text(json.dumps({
            "clock": converter.WGC_CLOCK,
            "frames": [{"qpc100ns": tick, "png": label} for tick, label in zip(ticks, labels)],
        }), encoding="utf-8-sig")

    def test_exact_grid_and_duration_keep_source_clock(self):
        self.fixture([99_999, 100_000, 110_000, 120_000])
        report = converter.convert(self.capture, 60_000, 6_000_000, duration_ms=1)
        self.assertEqual([f["atMs"] for f in report["frames"]], [0, 1])
        self.assertEqual([f["qpc100ns"] for f in report["frames"]], [100_000, 110_000])
        self.assertEqual(report["sourceFrameCounts"], {
            "source": 4, "beforeOrigin": 1, "afterDuration": 1, "retained": 2,
        })
        self.assertFalse(report["timeProjection"]["strictPassVerified"])

    def test_does_not_invent_input_zero_in_exact_mode(self):
        self.fixture([99_999, 110_001, 123_459])
        with self.assertRaisesRegex(ValueError, "no actual input-zero frame"):
            converter.convert(self.capture, 100_000, 10_000_000)

    def test_diagnostic_keeps_exact_rational_input_and_rebases(self):
        self.fixture([99_999, 110_001, 123_459])
        report = converter.convert(self.capture, 100_000, 10_000_000, diagnostic_first_frame=True)
        self.assertEqual([f["atMs"] for f in report["frames"]], [0, 1])
        self.assertEqual(report["frames"][0]["inputRelativeMsExact"], {"numerator": 10_001, "denominator": 10_000})
        self.assertEqual(report["timeProjection"]["gridZeroAfterInputMsExact"],
                         report["frames"][0]["inputRelativeMsExact"])
        self.assertTrue(report["timeProjection"]["diagnosticOnly"])

    def test_fractional_nonintegral_qpc_conversion_preserved(self):
        self.fixture([333_334, 343_341])
        report = converter.convert(self.capture, 1, 30, diagnostic_first_frame=True)
        self.assertEqual(report["frames"][0]["inputRelativeMsExact"], {"numerator": 1, "denominator": 15_000})
        self.assertEqual([f["atMs"] for f in report["frames"]], [0, 1])

    def test_exact_rejects_off_grid_frame(self):
        self.fixture([100_000, 110_001])
        with self.assertRaisesRegex(ValueError, "off the exact integer-ms grid"):
            converter.convert(self.capture, 100_000, 10_000_000)

    def test_rejects_quantization_collision(self):
        self.fixture([100_000, 100_001])
        with self.assertRaisesRegex(ValueError, "will not silently drop"):
            converter.convert(self.capture, 100_000, 10_000_000, diagnostic_first_frame=True)

    def test_rejects_escape_and_reordered_frame(self):
        self.fixture([100_000], ["../foreign.png"])
        with self.assertRaisesRegex(ValueError, "escapes"):
            converter.convert(self.capture, 100_000, 10_000_000)
        self.fixture([100_000, 90_000])
        with self.assertRaisesRegex(ValueError, "strictly increasing"):
            converter.convert(self.capture, 100_000, 10_000_000)


if __name__ == "__main__":
    unittest.main()

