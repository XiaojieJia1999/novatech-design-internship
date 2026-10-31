"""Render caption strips from a recording manifest without touching Unity assets.

Usage: python prepare_captions.py path/to/manifest.json
The manifest is updated with absolute captionPath fields, and an English .srt
is emitted when every clip has a known frame range/sourceFrameCount.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

WIDTH, HEIGHT = 1920, 108
FONT = Path("C:/Windows/Fonts/segoeui.ttf")
BOLD = Path("C:/Windows/Fonts/segoeuib.ttf")


def fit(draw, text, font_path, start, minimum, max_width):
    for size in range(start, minimum - 1, -1):
        font = ImageFont.truetype(str(font_path), size)
        if draw.textlength(text, font=font) <= max_width:
            return font
    raise ValueError(f"Caption is too long for the strip: {text!r}")


def render(clip, index, total, target):
    image = Image.new("RGB", (WIDTH, HEIGHT), "#111C2A")
    draw = ImageDraw.Draw(image)
    category = clip.get("category", "GAME & LEARNING FEATURES").upper()
    label = f"{index + 1:02d}/{total:02d}  {category}"
    sgda = "SGDA: " + str(clip["sgda"])
    title, description = str(clip["title"]), str(clip["description"])
    draw.rectangle((0, 0, 7, HEIGHT), fill="#59D9C6")
    tiny = ImageFont.truetype(str(BOLD), 16)
    draw.text((32, 9), label, font=tiny, fill="#74D9CE")
    sgda_font = fit(draw, sgda, FONT, 19, 14, 1260)
    sgda_width = draw.textlength(sgda, font=sgda_font)
    if 1888 - sgda_width < 50 + draw.textlength(label, font=tiny):
        raise ValueError(f"Category and SGDA overlap in clip {clip['id']}")
    draw.text((1888 - sgda_width, 7), sgda, font=sgda_font, fill="#C7D4E2")
    title_font = fit(draw, title, BOLD, 29, 24, 1856)
    draw.text((32, 31), title, font=title_font, fill="#FFFFFF")
    description_font = fit(draw, description, FONT, 23, 19, 1856)
    draw.text((32, 69), description, font=description_font, fill="#DFE7F0")
    draw.line((0, HEIGHT - 1, WIDTH, HEIGHT - 1), fill="#314658", width=1)
    image.save(target)


def srt_time(frame, fps=30):
    ms = round(frame * 1000 / fps)
    hours, ms = divmod(ms, 3600000)
    minutes, ms = divmod(ms, 60000)
    seconds, ms = divmod(ms, 1000)
    return f"{hours:02}:{minutes:02}:{seconds:02},{ms:03}"


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("manifest", type=Path)
    args = parser.parse_args()
    manifest_path = args.manifest.resolve()
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    clips = manifest["clips"]
    if not clips:
        raise ValueError("The manifest has no clips")
    directory = manifest_path.parent / "captions"
    directory.mkdir(parents=True, exist_ok=True)
    subtitles, cursor, complete_times = [], 0, True
    for index, clip in enumerate(clips):
        for key in ("id", "path", "title", "sgda", "description"):
            if not clip.get(key):
                raise ValueError(f"Clip {index + 1} needs {key}")
        # The numeric file name avoids unsafe path characters in user titles.
        target = directory / f"caption_{index + 1:02}.png"
        render(clip, index, len(clips), target)
        clip["captionPath"] = str(target)
        start = int(clip.get("trimStartFrame", 0))
        end = int(clip.get("trimEndFrame", 0) or clip.get("sourceFrameCount", 0))
        if end <= start:
            complete_times = False
        elif complete_times:
            next_cursor = cursor + end - start
            subtitles.append(
                f"{index + 1}\n{srt_time(cursor)} --> {srt_time(next_cursor)}\n"
                f"{clip['title']}\n{clip['description']}\nSGDA: {clip['sgda']}\n"
            )
            cursor = next_cursor
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    if complete_times:
        (manifest_path.parent / "presentation.en.srt").write_text("\n".join(subtitles), encoding="utf-8")
    print(json.dumps({"captionCount": len(clips), "captionDirectory": str(directory),
                      "srtWritten": complete_times, "durationSeconds": cursor / 30 if complete_times else None}))


if __name__ == "__main__":
    main()
