"""Reject transcript retakes whose native middle/last frames never scroll.

Run ValidatePresentationCapture.ExecuteFile for each take first. Its frame 225
(7.5 source seconds) and last frame must show the transcript's thumb below its
initial top position. This catches a Focus call made after recording ended.
This image check is intentionally not OCR: visually confirm Signals &
interfacing and the before/after Needs review / REVIEW PASS text as well.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image


def inspect_frame(path: Path) -> dict:
    image = Image.open(path).convert("RGB")
    if image.size != (1920, 1080):
        raise ValueError(f"Expected a native 1920x1080 capture, got {image.size}: {path}")
    pixels = np.asarray(image).astype(np.int16)
    # The production transcript's scroll track is at this stable native Game
    # View position. The initial red thumb starts near y=570; Signals is lower.
    strip = pixels[500:960, 1470:1540]
    red = ((strip[:, :, 0] > 120) & (strip[:, :, 1] < 115)
           & (strip[:, :, 2] < 115) & (strip[:, :, 0] > strip[:, :, 1] * 1.5))
    rows = np.flatnonzero(red.sum(axis=1) > 6) + 500
    groups = np.split(rows, np.where(np.diff(rows) != 1)[0] + 1)
    candidates = [g for g in groups if 20 <= len(g) <= 130]
    if len(candidates) != 1:
        return dict(path=str(path), passed=False, reason="Expected one visible red transcript scroll thumb.",
                    candidateRuns=[[int(g[0]), int(g[-1])] for g in candidates])
    thumb = candidates[0]
    top, bottom = int(thumb[0]), int(thumb[-1])
    return dict(path=str(path), passed=650 <= top <= 790, thumbTop=top, thumbBottom=bottom,
                reason="The thumb must be below the top-of-transcript position in the middle and last source frames.")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("before", type=Path, help="The replacement before-review .mp4")
    parser.add_argument("after", type=Path, help="The replacement after-review .mp4")
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    rows = []
    for state, video in (("before", args.before), ("after", args.after)):
        base = video.resolve().with_suffix("")
        for suffix in ("_frame_225.png", "_last.png"):
            result = inspect_frame(Path(str(base) + suffix))
            result["state"] = state
            rows.append(result)
    report = dict(status="passed" if all(row["passed"] for row in rows) else "failed",
                  samples=rows,
                  limitation="Pixel evidence verifies sustained scrolling, not semantic text. A human/model visual review must confirm Signals and Needs review/REVIEW PASS.")
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    if report["status"] != "passed":
        raise SystemExit(1)


if __name__ == "__main__":
    main()
