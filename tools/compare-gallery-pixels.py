"""Exact RGBA comparison of aligned WinUI Gallery captures; never resamples images."""

import argparse
import json
from pathlib import Path

from PIL import Image, ImageChops


def load_capture(path, region):
    with Image.open(path) as source:
        capture = source.convert("RGBA")
    if region is None:
        return capture
    x, y, width, height = region
    if min(x, y) < 0 or min(width, height) <= 0:
        raise ValueError("Region must have nonnegative origin and positive size")
    if x + width > capture.width or y + height > capture.height:
        raise ValueError(f"Region {region} lies outside {path} ({capture.size})")
    return capture.crop((x, y, x + width, y + height))


def compare(reference, candidate):
    if reference.size != candidate.size:
        raise ValueError(
            f"Image sizes differ: {reference.size} vs {candidate.size}. "
            "Match the viewport or specify equally sized native-pixel regions."
        )
    if reference.mode != "RGBA" or candidate.mode != "RGBA":
        raise ValueError("Both images must be RGBA")
    delta = ImageChops.difference(reference, candidate)
    r, g, b, a = delta.split()
    channel_max = ImageChops.lighter(ImageChops.lighter(r, g), ImageChops.lighter(b, a))
    hist = channel_max.histogram()
    pixels = reference.width * reference.height
    mismatches = pixels - hist[0]
    return {
        "width": reference.width,
        "height": reference.height,
        "pixels": pixels,
        "differentPixels": mismatches,
        "differentPercent": 100 * mismatches / pixels,
        "maxChannelDelta": max(i for i, count in enumerate(hist) if count),
        "meanMaxChannelDelta": sum(i * count for i, count in enumerate(hist)) / pixels,
        "differenceBounds": channel_max.getbbox(),
        "exactMatch": mismatches == 0,
    }, channel_max


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--reference-region", nargs=4, type=int, metavar=("X", "Y", "W", "H"))
    parser.add_argument("--candidate-region", nargs=4, type=int, metavar=("X", "Y", "W", "H"))
    parser.add_argument("--diff", type=Path, help="Write a grayscale max-channel delta PNG")
    parser.add_argument("--measure-only", action="store_true", help="Report differences without a failing exit code")
    args = parser.parse_args()
    try:
        if args.diff is not None:
            if args.diff.resolve() in (args.reference.resolve(), args.candidate.resolve()):
                raise ValueError("The difference image must not overwrite either input")
            if args.diff.exists() and any(args.diff.samefile(path) for path in (args.reference, args.candidate)):
                raise ValueError("The difference image must not overwrite either input")
        reference = load_capture(args.reference, args.reference_region)
        candidate = load_capture(args.candidate, args.candidate_region)
        report, delta = compare(reference, candidate)
        if args.diff is not None:
            delta.save(args.diff, format="PNG")
    except (ValueError, OSError) as error:
        parser.error(str(error))
    print(json.dumps(report, indent=2))
    return 0 if report["exactMatch"] or args.measure_only else 1


if __name__ == "__main__":
    raise SystemExit(main())
