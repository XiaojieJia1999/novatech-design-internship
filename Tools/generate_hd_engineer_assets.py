from __future__ import annotations

import re
import uuid
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
SCALE = 4

SOURCE_TEXTURE = ROOT / "Assets" / "Characters.png"
SOURCE_TEXTURE_META = ROOT / "Assets" / "Characters.png.meta"
SOURCE_IDLE = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerIdle.anim"
SOURCE_WALK = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerWalk.anim"
SOURCE_CONTROLLER = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerCon.controller"
SOURCE_PREFAB = ROOT / "Assets" / "Prefab" / "Engineer.prefab"

HD_TEXTURE = ROOT / "Assets" / "Characters_HD.png"
HD_TEXTURE_META = ROOT / "Assets" / "Characters_HD.png.meta"
HD_IDLE = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerIdle_HD.anim"
HD_WALK = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerWalk_HD.anim"
HD_CONTROLLER = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerCon_HD.controller"
HD_PREFAB = ROOT / "Assets" / "Prefab" / "Engineer_HD.prefab"


def new_guid() -> str:
    return uuid.uuid4().hex


def existing_or_new_guid(meta_path: Path) -> str:
    if meta_path.exists():
        return read_guid(meta_path)
    return new_guid()


def read_guid(meta_path: Path) -> str:
    match = re.search(r"^guid: ([0-9a-f]+)$", meta_path.read_text(encoding="utf-8"), re.MULTILINE)
    if not match:
        raise ValueError(f"Could not read guid from {meta_path}")
    return match.group(1)


def exact_resize(image: Image.Image, scale: int) -> Image.Image:
    src = image.convert("RGBA")
    width, height = src.size
    return src.resize((width * scale, height * scale), Image.Resampling.NEAREST)


def make_hd_texture() -> None:
    image = Image.open(SOURCE_TEXTURE).convert("RGBA")
    hd = exact_resize(image, SCALE)
    HD_TEXTURE.parent.mkdir(parents=True, exist_ok=True)
    hd.save(HD_TEXTURE)


def make_hd_texture_meta(old_texture_guid: str, hd_texture_guid: str) -> None:
    text = SOURCE_TEXTURE_META.read_text(encoding="utf-8")
    text = text.replace(f"guid: {old_texture_guid}", f"guid: {hd_texture_guid}", 1)
    text = re.sub(r"spritePixelsToUnits: 100\b", f"spritePixelsToUnits: {100 * SCALE}", text)
    text = re.sub(r"textureCompression: 1\b", "textureCompression: 0", text)
    text = re.sub(r"maxTextureSize: 2048\b", "maxTextureSize: 4096", text)

    lines = text.splitlines()
    scaled_lines: list[str] = []
    rect_depth = 0
    for line in lines:
        stripped = line.strip()
        if stripped == "rect:":
            rect_depth = 5
            scaled_lines.append(line)
            continue

        if rect_depth > 0:
            rect_depth -= 1
            match = re.match(r"^(\s+)(x|y|width|height): ([0-9.]+)$", line)
            if match:
                prefix, key, raw_value = match.groups()
                value = float(raw_value)
                scaled = value * SCALE
                number = str(int(scaled)) if scaled.is_integer() else str(scaled)
                scaled_lines.append(f"{prefix}{key}: {number}")
                continue

        scaled_lines.append(line)

    HD_TEXTURE_META.write_text("\n".join(scaled_lines) + "\n", encoding="utf-8")


def write_meta(source_meta: Path, target_meta: Path, guid: str) -> None:
    text = source_meta.read_text(encoding="utf-8")
    text = re.sub(r"^guid: [0-9a-f]+$", f"guid: {guid}", text, count=1, flags=re.MULTILINE)
    target_meta.write_text(text, encoding="utf-8")


def make_anim(source: Path, target: Path, old_texture_guid: str, hd_texture_guid: str, name: str) -> None:
    text = source.read_text(encoding="utf-8")
    text = text.replace(old_texture_guid, hd_texture_guid)
    text = re.sub(r"m_Name: Engineer(Idle|Walk)\b", f"m_Name: {name}", text, count=1)
    target.write_text(text, encoding="utf-8")


def make_controller(
    old_idle_guid: str,
    old_walk_guid: str,
    old_controller_guid: str,
    hd_idle_guid: str,
    hd_walk_guid: str,
    hd_controller_guid: str,
) -> None:
    text = SOURCE_CONTROLLER.read_text(encoding="utf-8")
    text = text.replace(old_idle_guid, hd_idle_guid)
    text = text.replace(old_walk_guid, hd_walk_guid)
    text = text.replace("m_Name: EngineerCon", "m_Name: EngineerCon_HD", 1)
    text = text.replace("m_Name: EngineerWalk", "m_Name: EngineerWalk_HD", 1)
    text = text.replace("m_Name: EngineerIdle", "m_Name: EngineerIdle_HD", 1)
    HD_CONTROLLER.write_text(text, encoding="utf-8")
    write_meta(SOURCE_CONTROLLER.with_suffix(SOURCE_CONTROLLER.suffix + ".meta"), HD_CONTROLLER.with_suffix(HD_CONTROLLER.suffix + ".meta"), hd_controller_guid)


def make_prefab(old_texture_guid: str, old_controller_guid: str, hd_texture_guid: str, hd_controller_guid: str, hd_prefab_guid: str) -> None:
    text = SOURCE_PREFAB.read_text(encoding="utf-8")
    text = text.replace(old_texture_guid, hd_texture_guid)
    text = text.replace(old_controller_guid, hd_controller_guid)
    text = text.replace("m_Name: Engineer", "m_Name: Engineer_HD", 1)
    HD_PREFAB.write_text(text, encoding="utf-8")
    write_meta(SOURCE_PREFAB.with_suffix(SOURCE_PREFAB.suffix + ".meta"), HD_PREFAB.with_suffix(HD_PREFAB.suffix + ".meta"), hd_prefab_guid)


def main() -> None:
    old_texture_guid = read_guid(SOURCE_TEXTURE_META)
    old_idle_guid = read_guid(SOURCE_IDLE.with_suffix(SOURCE_IDLE.suffix + ".meta"))
    old_walk_guid = read_guid(SOURCE_WALK.with_suffix(SOURCE_WALK.suffix + ".meta"))
    old_controller_guid = read_guid(SOURCE_CONTROLLER.with_suffix(SOURCE_CONTROLLER.suffix + ".meta"))

    hd_texture_guid = existing_or_new_guid(HD_TEXTURE_META)
    hd_idle_guid = existing_or_new_guid(HD_IDLE.with_suffix(HD_IDLE.suffix + ".meta"))
    hd_walk_guid = existing_or_new_guid(HD_WALK.with_suffix(HD_WALK.suffix + ".meta"))
    hd_controller_guid = existing_or_new_guid(HD_CONTROLLER.with_suffix(HD_CONTROLLER.suffix + ".meta"))
    hd_prefab_guid = existing_or_new_guid(HD_PREFAB.with_suffix(HD_PREFAB.suffix + ".meta"))

    make_hd_texture()
    make_hd_texture_meta(old_texture_guid, hd_texture_guid)

    make_anim(SOURCE_IDLE, HD_IDLE, old_texture_guid, hd_texture_guid, "EngineerIdle_HD")
    write_meta(SOURCE_IDLE.with_suffix(SOURCE_IDLE.suffix + ".meta"), HD_IDLE.with_suffix(HD_IDLE.suffix + ".meta"), hd_idle_guid)
    make_anim(SOURCE_WALK, HD_WALK, old_texture_guid, hd_texture_guid, "EngineerWalk_HD")
    write_meta(SOURCE_WALK.with_suffix(SOURCE_WALK.suffix + ".meta"), HD_WALK.with_suffix(HD_WALK.suffix + ".meta"), hd_walk_guid)

    make_controller(old_idle_guid, old_walk_guid, old_controller_guid, hd_idle_guid, hd_walk_guid, hd_controller_guid)
    make_prefab(old_texture_guid, old_controller_guid, hd_texture_guid, hd_controller_guid, hd_prefab_guid)

    print(f"Wrote {HD_TEXTURE.relative_to(ROOT)}")
    print(f"Wrote {HD_IDLE.relative_to(ROOT)}")
    print(f"Wrote {HD_WALK.relative_to(ROOT)}")
    print(f"Wrote {HD_CONTROLLER.relative_to(ROOT)}")
    print(f"Wrote {HD_PREFAB.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
