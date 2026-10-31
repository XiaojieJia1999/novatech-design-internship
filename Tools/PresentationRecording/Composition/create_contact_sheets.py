"""Make review sheets from compositor first/middle/last PNGs (7 clips per JPEG)."""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


path = Path(sys.argv[1]).resolve()
report = json.loads(path.read_text(encoding="utf-8-sig"))
font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 19)
clips = report["clips"]
output = path.parent / "previews"
for start in range(0, len(clips), 7):
    chunk = clips[start:start + 7]
    sheet = Image.new("RGB", (1800, len(chunk) * 374), "#101823")
    draw = ImageDraw.Draw(sheet)
    for row, clip in enumerate(chunk):
        y = row * 374
        draw.text((12, y + 6), f"{start + row + 1:02}  {clip['id']}  |  {clip['title']}", font=font, fill="white")
        for column, key in enumerate(("preview", "previewMiddle", "previewLast")):
            source = clip.get(key)
            if source and Path(source).exists():
                frame = Image.open(source).convert("RGB").resize((592, 333), Image.Resampling.LANCZOS)
                sheet.paste(frame, (column * 600 + 4, y + 35))
    target = output / f"contact_sheet_{start // 7 + 1:02}.jpg"
    sheet.save(target, quality=92, subsampling=0)
    print(target)
