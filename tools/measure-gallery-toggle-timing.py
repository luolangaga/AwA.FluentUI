"""Measure ToggleSwitch track timing in paired WGC takes. This is not the exact-pixel gate."""

import argparse
import json
from pathlib import Path

from PIL import Image


def load_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def read_take(path, x, y):
    meta = load_json(path / "capture.json")
    input_log = load_json(path / "input.json")
    if meta["clock"] != "compositor-qpc-100ns" or input_log["clock"] != "QPC":
        raise ValueError(f"{path}: incompatible capture or dispatch clock")
    if input_log["input"] != "SendInput Space keydown and keyup":
        raise ValueError(f"{path}: expected the matched Space input protocol")
    frequency = input_log["frequency"]
    if type(frequency) is not int or frequency <= 0:
        raise ValueError(f"{path}: invalid counter frequency")
    if meta["crop"][2:] != [80, 40] or meta["dpi"] != 192:
        raise ValueError(f"{path}: expected the 80x40 crop at 200% DPI")
    if not 0 <= x < 80 or not 0 <= y < 40:
        raise ValueError("Track sample point is outside the crop")
    root = path.resolve()
    samples = []
    for f in meta["frames"]:
        tick = f["qpc100ns"]
        if type(tick) is not int or (samples and tick <= samples[-1][0]):
            raise ValueError(f"{path}: compositor timestamps are not increasing")
        file = (root / f["png"]).resolve()
        if not file.is_relative_to(root):
            raise ValueError(f"{path}: frame path leaves the take directory")
        with Image.open(file) as image:
            if image.format != "PNG" or image.size != (80, 40):
                raise ValueError(f"{file}: expected native-size PNG")
            pixels = image.convert("RGBA")
            samples.append((tick, pixels.getpixel((x, y)), pixels.tobytes()))
    if not samples:
        raise ValueError(f"{path}: no captured frames")

    def tick(name):
        value = input_log[name]
        if type(value) is not int:
            raise ValueError(f"{path}: invalid dispatch timestamp {name}")
        return value * 10_000_000 / frequency

    starts = [tick("openBefore"), tick("closeBefore")]
    ends = [tick("openAfter"), tick("closeAfter")]
    if not starts[0] <= ends[0] < starts[1] <= ends[1]:
        raise ValueError(f"{path}: invalid dispatch brackets")

    def phase(index):
        start, end = starts[index], ends[index]
        next_start = starts[1] if index == 0 else float("inf")
        baseline = [sample for sample in samples if sample[0] < start]
        frames = [sample for sample in samples if end <= sample[0] < next_start]
        if not baseline or len(frames) < 2:
            raise ValueError(f"{path}: capture is missing frames around input")
        before_color, before_rgba = baseline[-1][1:]
        final_color = frames[-1][1]
        if before_color == final_color:
            raise ValueError(f"{path}: track sample did not reach a different color")
        bands, observed = [], before_color
        for presentation, color, _ in frames:
            if color != observed:
                bands.append({"msAfterSendStart": round((presentation - start) / 10_000, 3),
                              "rgba": color})
                observed = color
        first_change = next(t for t, _, rgba in frames if rgba != before_rgba)
        # The final band must persist until the next input, not just match once.
        return {
            "dispatchBracketMs": round((end - start) / 10_000, 3),
            "firstChangedCropFrameMs": round((first_change - start) / 10_000, 3),
            "firstFinalTrackFrameMs": bands[-1]["msAfterSendStart"],
            "startRGBA": before_color,
            "finalRGBA": final_color,
            "trackChanges": bands,
        }

    return {"take": path.name, "frames": len(samples), "open": phase(0), "close": phase(1)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--track-x", type=int, default=74)
    parser.add_argument("--track-y", type=int, default=20)
    args = parser.parse_args()
    try:
        report = {
            "diagnosticOnly": True,
            "timeOrigin": "start of guarded Space input dispatch; not an application event timestamp",
            "sample": [args.track_x, args.track_y],
            "reference": read_take(args.reference, args.track_x, args.track_y),
            "candidate": read_take(args.candidate, args.track_x, args.track_y),
        }
    except (ValueError, KeyError, TypeError, OSError, StopIteration) as error:
        parser.error(str(error))
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()

