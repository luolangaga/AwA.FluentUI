"""Convert actual WGC PNG frames to the Gallery comparator's legacy time grid.

Default mode needs an actual input-zero frame plus exact integer-millisecond
offsets. It does not resample, round, or claim visual or input parity. The
explicit diagnostic mode rebases at the first retained post-input sample;
use its preserved source times rather than the projected grid for timing.
"""

import argparse
from fractions import Fraction
import json
from pathlib import Path, PureWindowsPath


WGC_CLOCK = "compositor-qpc-100ns"
TICKS_PER_SECOND = 10_000_000


def ratio(value):
    return {"numerator": value.numerator, "denominator": value.denominator}


def positive_int(value, label):
    if type(value) is not int or value <= 0:
        raise ValueError(f"{label} must be a positive integer")
    return value


def read_json_object(path):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(data, dict):
        raise ValueError(f"{path.name} must contain a JSON object")
    return data


def inside_png(root, label):
    if not isinstance(label, str) or not label.lower().endswith(".png"):
        raise ValueError("every WGC frame needs a relative PNG path")
    win = PureWindowsPath(label)
    path = Path(label)
    if path.is_absolute() or win.drive or win.root:
        raise ValueError(f"PNG path must be relative: {label!r}")
    resolved = (root / path).resolve()
    if not resolved.is_relative_to(root):
        raise ValueError(f"PNG path escapes the capture directory: {label!r}")
    if not resolved.is_file():
        raise ValueError(f"WGC PNG does not exist: {label!r}")
    return resolved.relative_to(root).as_posix()


def convert(capture_path, origin_qpc, qpc_frequency, *, duration_ms=None, diagnostic_first_frame=False):
    origin_qpc = positive_int(origin_qpc, "origin QPC")
    qpc_frequency = positive_int(qpc_frequency, "QPC frequency")
    if duration_ms is not None:
        positive_int(duration_ms, "duration-ms")
    origin_s = Fraction(origin_qpc, qpc_frequency)

    capture_path = capture_path.resolve()
    data = read_json_object(capture_path)
    if data.get("clock") != WGC_CLOCK:
        raise ValueError(f"expected capture clock {WGC_CLOCK!r}")
    raw_frames = data.get("frames")
    if not isinstance(raw_frames, list) or not raw_frames:
        raise ValueError("WGC capture has no frames")

    root = capture_path.parent
    retained = []
    counts = {"source": len(raw_frames), "beforeOrigin": 0, "afterDuration": 0}
    prev_tick = 0
    seen_pngs = set()
    for idx, raw in enumerate(raw_frames):
        if not isinstance(raw, dict):
            raise ValueError(f"WGC frame {idx} is not an object")
        tick = positive_int(raw.get("qpc100ns"), f"frame {idx} qpc100ns")
        if tick <= prev_tick:
            raise ValueError(f"WGC frame times must be strictly increasing (frame {idx})")
        prev_tick = tick

        png = inside_png(root, raw.get("png"))
        if png in seen_pngs:
            raise ValueError(f"unexpected reused WGC PNG: {png!r}")
        seen_pngs.add(png)
        elapsed_ms = (Fraction(tick, TICKS_PER_SECOND) - origin_s) * 1000
        if elapsed_ms < 0:
            counts["beforeOrigin"] += 1
        elif duration_ms is not None and elapsed_ms > duration_ms:
            counts["afterDuration"] += 1
        else:
            retained.append((tick, png, elapsed_ms))

    if not retained:
        raise ValueError("no actual WGC frame is at/after the specified input origin and within the duration")
    shift = retained[0][2] if diagnostic_first_frame else Fraction(0)
    if not diagnostic_first_frame and retained[0][2] != 0:
        first = retained[0][2]
        raise ValueError(
            "no actual input-zero frame; first retained sample is "
            f"{first.numerator}/{first.denominator} ms after input. "
            "Use --diagnostic-first-frame only for non-strict analysis."
        )
    result_frames = []
    prev_ms = -1
    for tick, png, elapsed_ms in retained:
        at = elapsed_ms - shift
        if not diagnostic_first_frame and at.denominator != 1:
            raise ValueError(
                f"frame {png!r} is off the exact integer-ms grid; "
                "the legacy comparator cannot represent it exactly. "
                "Use --diagnostic-first-frame only for non-strict analysis."
            )
        bucket = at.numerator // at.denominator
        if bucket <= prev_ms:
            raise ValueError(f"multiple frames project to atMs={bucket}; will not silently drop any frame")
        prev_ms = bucket
        result_frames.append({
            "atMs": bucket,
            "png": png,
            "qpc100ns": tick,
            "inputRelativeMsExact": ratio(elapsed_ms),
        })

    counts["retained"] = len(result_frames)
    source_metadata = {
        k: data[k] for k in ("clock", "pid", "dpi", "size", "crop", "changedFrames") if k in data
    }
    return {
        "format": 1,
        "frames": result_frames,
        "wgcSource": {"manifest": capture_path.name, **source_metadata},
        "sourceFrameCounts": counts,
        "inputOrigin": {"qpc": origin_qpc, "frequency": qpc_frequency},
        "timeProjection": {
            "mode": "diagnostic-first-frame-floor" if diagnostic_first_frame else "exact-input-relative-ms",
            "diagnosticOnly": bool(diagnostic_first_frame),
            "gridZeroAfterInputMsExact": ratio(shift),
            "durationMsFromInput": duration_ms,
            "strictPassVerified": False,
            "caution": (
                "Projected atMs hides input latency and sub-ms timing; never use this grid to claim strict parity. "
                if diagnostic_first_frame else
                "Exact timestamps alone do not prove matching input, state, conditions, compositor cadence, or pixels. "
            ) + "Capture SystemRelativeTime and input QPC must share the same epoch on the recorded host.",
        },
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="WGC capture.json")
    origin = parser.add_mutually_exclusive_group(required=True)
    origin.add_argument("--origin-qpc", type=int, help="explicit input-event QPC tick")
    origin.add_argument("--input", type=Path, help="use an input.json with a selected QPC field")
    parser.add_argument("--qpc-frequency", type=int, help="required with --origin-qpc, in ticks/second")
    parser.add_argument("--origin-key", help="required with --input, e.g. close")
    parser.add_argument("--duration-ms", type=int, help="optionally discard frames outside 0..duration-ms from actual input")
    parser.add_argument(
        "--diagnostic-first-frame", action="store_true",
        help="project from the first post-input frame; not suitable for strict parity",
    )
    parser.add_argument(
        "--output", type=Path,
        help="fresh JSON path beside the capture, otherwise print JSON to stdout",
    )
    args = parser.parse_args()
    try:
        if args.input is not None:
            if args.origin_key is None or args.qpc_frequency is not None:
                raise ValueError("--input requires --origin-key and takes frequency from input.json")
            input_data = read_json_object(args.input)
            ticks = input_data.get(args.origin_key)
            freq = input_data.get("frequency")
        else:
            if args.origin_key is not None or args.qpc_frequency is None:
                raise ValueError("--origin-qpc requires --qpc-frequency and does not use --origin-key")
            ticks, freq = args.origin_qpc, args.qpc_frequency
        manifest = convert(
            args.capture, ticks, freq,
            duration_ms=args.duration_ms,
            diagnostic_first_frame=args.diagnostic_first_frame,
        )
        payload = json.dumps(manifest, indent=2) + "\n"
        if args.output is None:
            print(payload, end="")
        else:
            output = args.output
            if output.suffix.lower() != ".json" or output.parent.resolve() != args.capture.resolve().parent:
                raise ValueError("--output must be a new JSON file beside capture.json (PNG paths stay relative)")
            with output.open("x", encoding="utf-8", newline="\n") as handle:
                handle.write(payload)
    except (OSError, ValueError) as exc:
        parser.error(str(exc))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

