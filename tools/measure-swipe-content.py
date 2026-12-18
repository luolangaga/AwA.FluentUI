"""Report exact sampled ink bands for the owned two-action 192 DPI crop."""
import json
import sys
from pathlib import Path

from PIL import Image


def observed_bands(image, left, right):
    rows = []
    for y in range(image.height):
        xs = [x for x in range(left, right) if max(image.getpixel((x, y))) < 175]
        if len(xs) >= 2:
            rows.append((y, min(xs), max(xs)))

    groups = []
    for y, x0, x1 in rows:
        # A thresholded letter descender may skip up to four anti-aliased rows.
        if not groups or y > groups[-1][1] + 5:
            groups.append([y, y, x0, x1])
        else:
            band = groups[-1]
            band[1:] = [y, min(band[2], x0), max(band[3], x1)]

    if len(groups) != 2:
        raise ValueError(f"Expected icon and label bands, found {groups}")
    first, second = groups
    gap = second[0] - first[1] - 1
    if gap < 2:
        raise ValueError(f"Expected visible icon-label separation, found {gap}px")
    return {
        "iconBounds": [first[2], first[0], first[3] - first[2] + 1, first[1] - first[0] + 1],
        "textBounds": [second[2], second[0], second[3] - second[2] + 1, second[1] - second[0] + 1],
        "visibleInkGap": gap,
    }


directory = Path(sys.argv[1])
w, h = map(int, sys.argv[2:4])
with Image.open(directory / "0.png") as capture:
    if capture.size != (w, h):
        raise ValueError(f"Unexpected crop shape: {capture.size}")
    im = capture.convert("RGB")

mid = w // 2
print(json.dumps({
    "accept": observed_bands(im, 0, mid - 8),
    "flag": observed_bands(im, mid + 8, w),
    "crop": [w, h],
    "path": str(directory),
}))

