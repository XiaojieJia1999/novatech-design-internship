"""Create integrated feature headers; no separate subtitles or framework labels.

Usage: python prepare_revision_headers.py path/to/manifest.json
Only the top 1920x108 panel is drawn. The native compositor preserves the whole
gameplay image beneath it. Text has fixed minimum sizes and never gets cropped.
"""
from __future__ import annotations
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

WIDTH, HEIGHT = 1920, 108
REGULAR = "C:/Windows/Fonts/segoeui.ttf"
BOLD = "C:/Windows/Fonts/segoeuib.ttf"
SEMIBOLD = "C:/Windows/Fonts/seguisb.ttf"


def font(path, size):
    return ImageFont.truetype(path, size)


def checked_text(draw, xy, text, face, color, max_width):
    if draw.textlength(text, font=face) > max_width:
        raise ValueError(f"Header text exceeds its reserved space: {text!r}")
    box = draw.textbbox(xy, text, font=face)
    if box[3] > HEIGHT - 7:
        raise ValueError(f"Header text exceeds its vertical space: {text!r}")
    draw.text(xy, text, font=face, fill=color)


def render(clip, target):
    is_game = clip["category"] == "GAME FEATURES"
    accent = "#176C66" if is_game else "#4259AC"
    image = Image.new("RGB", (WIDTH, HEIGHT), "#F4F3EF")
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, WIDTH, 3), fill=accent)
    section = "PART 01" if is_game else "PART 02"
    category = "GAME FEATURES" if is_game else "LEARNING FEATURES"
    draw.text((36, 19), section, font=font(SEMIBOLD, 17), fill=accent)
    draw.text((36, 48), category, font=font(BOLD, 23), fill="#233335")
    draw.line((312, 23, 312, 85), fill="#D2D8D4", width=1)
    checked_text(draw, (348, 12), clip["title"], font(SEMIBOLD, 34), "#173237", 1536)
    checked_text(draw, (348, 60), clip["description"], font(REGULAR, 25), "#42575B", 1536)
    draw.line((0, HEIGHT - 1, WIDTH, HEIGHT - 1), fill="#D7DCD8", width=1)
    image.save(target)
    return image


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("manifest", type=Path)
    args = parser.parse_args()
    path = args.manifest.resolve()
    manifest = json.loads(path.read_text(encoding="utf-8-sig"))
    directory = path.parent / "headers"
    directory.mkdir(parents=True, exist_ok=True)
    clips = manifest["clips"]
    if not clips:
        raise ValueError("The manifest has no clips")
    categories = [c.get("category") for c in clips]
    first_learning = categories.index("LEARNING FEATURES")
    if categories[:first_learning] != ["GAME FEATURES"] * first_learning or categories[first_learning:] != ["LEARNING FEATURES"] * (len(clips) - first_learning):
        raise ValueError("The video must contain all game features, then all learning features")
    for index, clip in enumerate(clips):
        target = directory / f"feature_{index + 1:02d}.png"
        render(clip, target)
        clip["captionPath"] = str(target)
        clip.pop("sgda", None)
    manifest["writeSubtitles"] = False
    path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(headers=len(clips), gameFeatures=first_learning,
                          learningFeatures=len(clips)-first_learning, directory=str(directory))))


if __name__ == "__main__":
    main()
