from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageFilter


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Prepare an AI-regenerated teaching infographic for Unity."
    )
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--width", required=True, type=int)
    parser.add_argument("--height", required=True, type=int)
    args = parser.parse_args()

    if args.width <= 0 or args.height <= 0:
        raise ValueError("Output dimensions must be positive.")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(args.input) as source:
        image = source.convert("RGB")
        image = image.resize((args.width, args.height), Image.Resampling.LANCZOS)
        # AI regeneration supplies clean glyphs and line art. A restrained final
        # sharpening pass compensates only for the 2x resampling step.
        image = image.filter(ImageFilter.UnsharpMask(radius=0.7, percent=80, threshold=3))
        image.save(args.output, format="PNG", optimize=True, dpi=(96, 96))


if __name__ == "__main__":
    main()
