"""Compare two lossless Gallery frame manifests at the same input-relative timestamps."""

import argparse
import importlib.util
import json
from pathlib import Path

_spec = importlib.util.spec_from_file_location(
    "gallery_pixels", Path(__file__).with_name("compare-gallery-pixels.py")
)
_pixels = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_pixels)


def read_manifest(path):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(data, dict) or not isinstance(data.get("frames"), list) or not data["frames"]:
        raise ValueError(f"{path}: a nonempty frames array is required")
    frames = {}
    root = path.parent.resolve()
    previous = -1
    for frame in data["frames"]:
        if not isinstance(frame, dict):
            raise ValueError(f"{path}: frame entries must be objects")
        at = frame.get("atMs")
        label = frame.get("png")
        if type(at) is not int or at < 0 or at <= previous:
            raise ValueError(f"{path}: atMs values must be increasing, nonnegative integers")
        if not isinstance(label, str) or not label.lower().endswith(".png"):
            raise ValueError(f"{path}: each frame requires a relative PNG file")
        relative = Path(label)
        image = (root / relative).resolve()
        if relative.is_absolute() or not image.is_relative_to(root):
            raise ValueError(f"{path}: frame path must stay inside the manifest directory")
        frames[at] = image
        previous = at
    if next(iter(frames)) != 0:
        raise ValueError(f"{path}: record the input-relative zero frame")
    return frames


def compare_sequences(reference, candidate):
    if set(reference) != set(candidate):
        raise ValueError(
            "Frame times differ: missing from candidate "
            f"{sorted(reference.keys() - candidate.keys())}; "
            f"missing from reference {sorted(candidate.keys() - reference.keys())}"
        )

    frames = []
    for at, reference_path in reference.items():
        try:
            expected = _pixels.load_capture(reference_path, None)
            actual = _pixels.load_capture(candidate[at], None)
            report, _ = _pixels.compare(expected, actual)
        except (OSError, ValueError) as error:
            raise ValueError(f"{at} ms: {error}") from error
        frames.append({"atMs": at, **report})
    return {
        "exactMatch": all(frame["exactMatch"] for frame in frames),
        "framesCompared": len(frames),
        "framesWithDifferences": sum(not frame["exactMatch"] for frame in frames),
        "frames": frames,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    args = parser.parse_args()
    try:
        report = compare_sequences(read_manifest(args.reference), read_manifest(args.candidate))
    except (OSError, ValueError) as error:
        parser.error(str(error))
    print(json.dumps(report, indent=2))
    return 0 if report["exactMatch"] else 1


if __name__ == "__main__":
    raise SystemExit(main())

