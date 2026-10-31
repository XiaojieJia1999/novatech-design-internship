from __future__ import annotations

import hashlib
import math
import re
import uuid
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
AVATAR_DIR = ROOT / "Assets" / "Resources" / "Avatars"
ANIM_DIR = AVATAR_DIR / "Animation"
PREFAB_DIR = AVATAR_DIR / "Prefabs"
SHEET_PATH = AVATAR_DIR / "AvatarPack_HD.png"
SHEET_META_PATH = AVATAR_DIR / "AvatarPack_HD.png.meta"
SOURCE_CONTROLLER = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerCon_HD.controller"
SOURCE_CONTROLLER_META = ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerCon_HD.controller.meta"
SOURCE_PREFAB = ROOT / "Assets" / "Prefab" / "Engineer_HD.prefab"
SOURCE_PREFAB_META = ROOT / "Assets" / "Prefab" / "Engineer_HD.prefab.meta"

CELL_W = 160
CELL_H = 192
IDLE_FRAMES = 5
WALK_FRAMES = 10
FRAMES_PER_AVATAR = IDLE_FRAMES + WALK_FRAMES
PPU = 600


@dataclass(frozen=True)
class AvatarStyle:
    key: str
    display: str
    skin: tuple[int, int, int, int]
    hair: tuple[int, int, int, int]
    shirt: tuple[int, int, int, int]
    shirt_shadow: tuple[int, int, int, int]
    pants: tuple[int, int, int, int]
    shoes: tuple[int, int, int, int]
    accent: tuple[int, int, int, int]
    glasses: bool = False
    skirt: bool = False
    coat: bool = False
    tie: bool = False


AVATARS = [
    AvatarStyle(
        "InternEngineer_01",
        "Intern Engineer 01",
        (245, 184, 132, 255),
        (113, 58, 20, 255),
        (0, 116, 214, 255),
        (0, 82, 166, 255),
        (22, 70, 146, 255),
        (20, 35, 48, 255),
        (210, 42, 50, 255),
        tie=True,
    ),
    AvatarStyle(
        "InternEngineer_02",
        "Intern Engineer 02",
        (238, 177, 126, 255),
        (28, 32, 30, 255),
        (20, 128, 196, 255),
        (15, 94, 156, 255),
        (46, 86, 143, 255),
        (32, 43, 54, 255),
        (23, 159, 176, 255),
        glasses=True,
        coat=False,
    ),
    AvatarStyle(
        "InternEngineer_03",
        "Intern Engineer 03",
        (231, 165, 128, 255),
        (66, 47, 38, 255),
        (34, 150, 112, 255),
        (24, 111, 84, 255),
        (21, 126, 188, 255),
        (85, 37, 43, 255),
        (255, 171, 33, 255),
        skirt=True,
    ),
    AvatarStyle(
        "InternEngineer_04",
        "Intern Engineer 04",
        (227, 169, 114, 255),
        (132, 69, 25, 255),
        (111, 100, 187, 255),
        (72, 62, 139, 255),
        (43, 76, 93, 255),
        (22, 35, 40, 255),
        (247, 184, 44, 255),
        glasses=True,
    ),
    AvatarStyle(
        "InternEngineer_05",
        "Intern Engineer 05",
        (239, 181, 132, 255),
        (58, 41, 31, 255),
        (222, 100, 44, 255),
        (173, 72, 34, 255),
        (33, 54, 88, 255),
        (30, 32, 42, 255),
        (22, 142, 184, 255),
        tie=True,
    ),
]


def read_guid(meta_path: Path) -> str:
    match = re.search(r"^guid: ([0-9a-f]+)$", meta_path.read_text(encoding="utf-8"), re.MULTILINE)
    if not match:
        raise ValueError(f"Could not read guid from {meta_path}")
    return match.group(1)


def existing_or_new_guid(meta_path: Path) -> str:
    if meta_path.exists():
        return read_guid(meta_path)
    return uuid.uuid4().hex


def stable_internal_id(name: str) -> int:
    digest = hashlib.sha256(name.encode("utf-8")).digest()
    value = int.from_bytes(digest[:8], byteorder="little", signed=True)
    if value == 0:
        return 1
    return value


def stable_sprite_id(name: str) -> str:
    return hashlib.md5(name.encode("utf-8")).hexdigest()


def draw_rounded(draw: ImageDraw.ImageDraw, xy, radius, fill, outline=None, width=1) -> None:
    draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=width)


def draw_limb(draw: ImageDraw.ImageDraw, start, end, color, width) -> None:
    draw.line([start, end], fill=color, width=width)
    r = width // 2
    draw.ellipse((start[0] - r, start[1] - r, start[0] + r, start[1] + r), fill=color)
    draw.ellipse((end[0] - r, end[1] - r, end[0] + r, end[1] + r), fill=color)


def color_shift(color: tuple[int, int, int, int], amount: int) -> tuple[int, int, int, int]:
    return (
        max(0, min(255, color[0] + amount)),
        max(0, min(255, color[1] + amount)),
        max(0, min(255, color[2] + amount)),
        color[3],
    )


def draw_avatar_frame(style: AvatarStyle, frame: int, moving: bool) -> Image.Image:
    scale = 4
    canvas = Image.new("RGBA", (CELL_W * scale, CELL_H * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(canvas)

    cx = CELL_W * scale // 2
    floor_y = 166 * scale
    bob = ([-1, -2, -1, 0, -1][frame] if not moving else round(math.sin(frame / WALK_FRAMES * math.tau) * 2.2)) * scale
    phase = frame / WALK_FRAMES * math.tau if moving else 0
    arm_swing = round(math.sin(phase) * 10) * scale
    leg_swing = round(math.sin(phase) * 11) * scale
    opposite_leg = round(math.sin(phase + math.pi) * 11) * scale

    outline = (28, 30, 34, 255)
    coat_line = (59, 95, 134, 255)
    goggles = (231, 247, 255, 210)
    skin_shadow = color_shift(style.skin, -34)

    head_y = 22 * scale + bob
    body_top = 82 * scale + bob
    body_bottom = 137 * scale + bob
    hip_y = body_bottom - 2 * scale

    if style.key in {"InternEngineer_03", "InternEngineer_05"}:
        hair_back = (cx - 41 * scale, head_y + 7 * scale, cx + 41 * scale, head_y + 80 * scale)
        draw.ellipse(hair_back, fill=style.hair, outline=outline, width=3 * scale)
        if style.key == "InternEngineer_05":
            draw.ellipse((cx + 26 * scale, head_y - 1 * scale, cx + 68 * scale, head_y + 54 * scale), fill=style.hair, outline=outline, width=2 * scale)
            draw_rounded(draw, (cx + 32 * scale, head_y + 6 * scale, cx + 51 * scale, head_y + 17 * scale), 5 * scale, style.accent, outline, 1 * scale)

    neck = (cx - 10 * scale, 70 * scale + bob, cx + 10 * scale, 92 * scale + bob)
    draw_rounded(draw, neck, 5 * scale, style.skin, outline, 2 * scale)

    body = (cx - 36 * scale, body_top, cx + 36 * scale, body_bottom)
    draw_rounded(draw, body, 12 * scale, style.shirt, outline, 3 * scale)
    draw.rectangle((body[0] + 5 * scale, body[3] - 18 * scale, body[2] - 5 * scale, body[3] - 4 * scale), fill=style.shirt_shadow)
    draw.line((cx, body_top + 8 * scale, cx, body_bottom - 3 * scale), fill=outline, width=2 * scale)

    if style.tie:
        draw.polygon([(cx, body_top + 11 * scale), (cx - 8 * scale, body_top + 37 * scale), (cx, body_top + 56 * scale), (cx + 8 * scale, body_top + 37 * scale)], fill=style.accent, outline=outline)

    if style.skirt:
        draw.polygon([(cx - 26 * scale, body_bottom - 2 * scale), (cx + 26 * scale, body_bottom - 2 * scale), (cx + 36 * scale, body_bottom + 18 * scale), (cx - 36 * scale, body_bottom + 18 * scale)], fill=style.shirt_shadow, outline=outline)
        hip_y = body_bottom + 14 * scale

    badge = (cx + 17 * scale, body_top + 22 * scale, cx + 33 * scale, body_top + 36 * scale)
    draw_rounded(draw, badge, 2 * scale, (246, 248, 238, 255), outline, 1 * scale)
    draw.rectangle((badge[0] + 3 * scale, badge[1] + 3 * scale, badge[2] - 3 * scale, badge[1] + 6 * scale), fill=style.accent)

    left_arm_end = (cx - 48 * scale, body_bottom - 3 * scale + (-arm_swing if moving else -1 * scale))
    right_arm_end = (cx + 48 * scale, body_bottom - 3 * scale + (arm_swing if moving else 1 * scale))
    draw_limb(draw, (cx - 33 * scale, body_top + 12 * scale), left_arm_end, style.shirt_shadow, 13 * scale)
    draw_limb(draw, (cx + 33 * scale, body_top + 12 * scale), right_arm_end, style.shirt_shadow, 13 * scale)
    draw_limb(draw, (cx - 33 * scale, body_top + 12 * scale), left_arm_end, outline, 3 * scale)
    draw_limb(draw, (cx + 33 * scale, body_top + 12 * scale), right_arm_end, outline, 3 * scale)
    draw.ellipse((left_arm_end[0] - 7 * scale, left_arm_end[1] - 6 * scale, left_arm_end[0] + 7 * scale, left_arm_end[1] + 7 * scale), fill=style.skin, outline=outline, width=2 * scale)
    draw.ellipse((right_arm_end[0] - 7 * scale, right_arm_end[1] - 6 * scale, right_arm_end[0] + 7 * scale, right_arm_end[1] + 7 * scale), fill=style.skin, outline=outline, width=2 * scale)

    left_foot = (cx - 17 * scale + (leg_swing if moving else -3 * scale), floor_y)
    right_foot = (cx + 17 * scale + (opposite_leg if moving else 3 * scale), floor_y)
    leg_width = 10 * scale if style.skirt else 12 * scale
    draw_limb(draw, (cx - 15 * scale, hip_y), left_foot, style.pants, leg_width)
    draw_limb(draw, (cx + 15 * scale, hip_y), right_foot, style.pants, leg_width)
    draw_rounded(draw, (left_foot[0] - 12 * scale, left_foot[1] - 5 * scale, left_foot[0] + 12 * scale, left_foot[1] + 6 * scale), 4 * scale, style.shoes, outline, 2 * scale)
    draw_rounded(draw, (right_foot[0] - 12 * scale, right_foot[1] - 5 * scale, right_foot[0] + 12 * scale, right_foot[1] + 6 * scale), 4 * scale, style.shoes, outline, 2 * scale)

    head = (cx - 39 * scale, head_y, cx + 39 * scale, head_y + 67 * scale)
    draw.ellipse(head, fill=style.skin, outline=outline, width=3 * scale)
    draw.pieslice((head[0] - 4 * scale, head[1] - 14 * scale, head[2] + 4 * scale, head[3] - 26 * scale), 180, 360, fill=style.hair, outline=outline, width=2 * scale)

    if style.key == "InternEngineer_01":
        draw.polygon([(cx - 38 * scale, head_y + 22 * scale), (cx - 14 * scale, head_y - 8 * scale), (cx + 27 * scale, head_y + 13 * scale), (cx + 3 * scale, head_y + 26 * scale)], fill=style.hair)
        draw.polygon([(cx - 18 * scale, head_y + 16 * scale), (cx + 30 * scale, head_y + 6 * scale), (cx + 38 * scale, head_y + 30 * scale), (cx + 4 * scale, head_y + 24 * scale)], fill=style.hair)
    elif style.key == "InternEngineer_02":
        draw.polygon([(cx - 39 * scale, head_y + 20 * scale), (cx - 24 * scale, head_y - 9 * scale), (cx - 5 * scale, head_y + 12 * scale), (cx + 10 * scale, head_y - 12 * scale), (cx + 35 * scale, head_y + 20 * scale), (cx + 4 * scale, head_y + 18 * scale)], fill=style.hair)
        draw.polygon([(cx - 32 * scale, head_y + 7 * scale), (cx - 10 * scale, head_y - 16 * scale), (cx + 1 * scale, head_y + 13 * scale)], fill=color_shift(style.hair, 16))
    elif style.key == "InternEngineer_03":
        draw.polygon([(cx - 36 * scale, head_y + 22 * scale), (cx - 9 * scale, head_y - 6 * scale), (cx + 13 * scale, head_y + 23 * scale), (cx - 4 * scale, head_y + 28 * scale)], fill=style.hair)
        draw.polygon([(cx + 6 * scale, head_y + 14 * scale), (cx + 34 * scale, head_y + 26 * scale), (cx + 28 * scale, head_y + 34 * scale), (cx + 16 * scale, head_y + 25 * scale)], fill=style.hair)
    elif style.key == "InternEngineer_04":
        draw.polygon([(cx - 42 * scale, head_y + 23 * scale), (cx - 27 * scale, head_y - 9 * scale), (cx - 8 * scale, head_y + 12 * scale), (cx + 6 * scale, head_y - 16 * scale), (cx + 21 * scale, head_y + 13 * scale), (cx + 38 * scale, head_y - 4 * scale), (cx + 42 * scale, head_y + 25 * scale)], fill=style.hair)
        draw.polygon([(cx - 11 * scale, head_y + 3 * scale), (cx + 13 * scale, head_y - 21 * scale), (cx + 27 * scale, head_y + 9 * scale)], fill=color_shift(style.hair, 20))
    elif style.key == "InternEngineer_05":
        draw.polygon([(cx - 37 * scale, head_y + 20 * scale), (cx - 5 * scale, head_y - 10 * scale), (cx + 31 * scale, head_y + 17 * scale), (cx + 4 * scale, head_y + 26 * scale)], fill=style.hair)
        draw.polygon([(cx + 8 * scale, head_y + 17 * scale), (cx + 35 * scale, head_y + 28 * scale), (cx + 29 * scale, head_y + 36 * scale), (cx + 17 * scale, head_y + 25 * scale)], fill=style.hair)

    draw_rounded(draw, (cx - 31 * scale, head_y + 24 * scale, cx - 5 * scale, head_y + 43 * scale), 5 * scale, goggles, coat_line, 3 * scale)
    draw_rounded(draw, (cx + 5 * scale, head_y + 24 * scale, cx + 31 * scale, head_y + 43 * scale), 5 * scale, goggles, coat_line, 3 * scale)
    draw.line((cx - 5 * scale, head_y + 34 * scale, cx + 5 * scale, head_y + 34 * scale), fill=coat_line, width=3 * scale)

    draw.ellipse((cx - 21 * scale, head_y + 29 * scale, cx - 10 * scale, head_y + 40 * scale), fill=(18, 18, 20, 255))
    draw.ellipse((cx + 10 * scale, head_y + 29 * scale, cx + 21 * scale, head_y + 40 * scale), fill=(18, 18, 20, 255))
    draw.ellipse((cx - 17 * scale, head_y + 31 * scale, cx - 13 * scale, head_y + 35 * scale), fill=(255, 255, 255, 255))
    draw.ellipse((cx + 14 * scale, head_y + 31 * scale, cx + 18 * scale, head_y + 35 * scale), fill=(255, 255, 255, 255))

    nose = (cx - 6 * scale, head_y + 33 * scale, cx + 8 * scale, head_y + 47 * scale)
    draw.ellipse(nose, fill=skin_shadow, outline=color_shift(style.skin, -55), width=1 * scale)
    draw.arc((cx - 18 * scale, head_y + 45 * scale, cx + 18 * scale, head_y + 62 * scale), 15, 165, fill=(135, 44, 42, 255), width=3 * scale)

    return canvas.resize((CELL_W, CELL_H), Image.Resampling.LANCZOS)


def sprite_name(style: AvatarStyle, state: str, frame: int) -> str:
    return f"Avatar_{style.key}_{state}_{frame}"


def sprite_entries() -> list[dict[str, object]]:
    entries = []
    sheet_height = len(AVATARS) * CELL_H
    for row, style in enumerate(AVATARS):
        for col in range(FRAMES_PER_AVATAR):
            state = "Idle" if col < IDLE_FRAMES else "Walk"
            frame = col if state == "Idle" else col - IDLE_FRAMES
            name = sprite_name(style, state, frame)
            entries.append(
                {
                    "name": name,
                    "internal_id": stable_internal_id(name),
                    "sprite_id": stable_sprite_id(name),
                    "x": col * CELL_W,
                    "y": sheet_height - ((row + 1) * CELL_H),
                    "width": CELL_W,
                    "height": CELL_H,
                }
            )
    return entries


def make_sheet() -> None:
    AVATAR_DIR.mkdir(parents=True, exist_ok=True)
    sheet = Image.new("RGBA", (FRAMES_PER_AVATAR * CELL_W, len(AVATARS) * CELL_H), (0, 0, 0, 0))
    for row, style in enumerate(AVATARS):
        for col in range(FRAMES_PER_AVATAR):
            if col < IDLE_FRAMES:
                frame_image = draw_avatar_frame(style, col, moving=False)
            else:
                frame_image = draw_avatar_frame(style, col - IDLE_FRAMES, moving=True)
            sheet.alpha_composite(frame_image, (col * CELL_W, row * CELL_H))
    sheet.save(SHEET_PATH)


def make_sheet_meta(sheet_guid: str, entries: list[dict[str, object]]) -> None:
    header = [
        "fileFormatVersion: 2",
        f"guid: {sheet_guid}",
        "TextureImporter:",
        "  internalIDToNameTable:",
    ]
    for entry in entries:
        header.extend(
            [
                "  - first:",
                f"      213: {entry['internal_id']}",
                f"    second: {entry['name']}",
            ]
        )

    settings = f"""  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.2}}
  spritePixelsToUnits: {PPU}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: WebGL
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites:
"""

    sprite_lines = []
    for entry in entries:
        sprite_lines.append(
            f"""    - serializedVersion: 2
      name: {entry['name']}
      rect:
        serializedVersion: 2
        x: {entry['x']}
        y: {entry['y']}
        width: {entry['width']}
        height: {entry['height']}
      alignment: 9
      pivot: {{x: 0.5, y: 0.2}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {entry['sprite_id']}
      internalID: {entry['internal_id']}
      vertices: []
      indices: 
      edges: []
      weights: []
"""
        )

    footer = [
        "    outline: []",
        "    customData: ",
        "    physicsShape: []",
        "    bones: []",
        "    spriteID: ",
        "    internalID: 0",
        "    vertices: []",
        "    indices: ",
        "    edges: []",
        "    weights: []",
        "    secondaryTextures: []",
        "    nameFileIdTable:",
    ]
    for entry in sorted(entries, key=lambda item: str(item["name"])):
        footer.append(f"      {entry['name']}: {entry['internal_id']}")
    footer.extend(
        [
            "  mipmapLimitGroupName: ",
            "  pSDRemoveMatte: 0",
            "  userData: ",
            "  assetBundleName: ",
            "  assetBundleVariant: ",
        ]
    )

    SHEET_META_PATH.write_text("\n".join(header) + "\n" + settings + "".join(sprite_lines) + "\n".join(footer) + "\n", encoding="utf-8")


def write_meta_like(source_meta: Path, target_meta: Path, guid: str, main_file_id: int) -> None:
    text = source_meta.read_text(encoding="utf-8")
    text = re.sub(r"^guid: [0-9a-f]+$", f"guid: {guid}", text, count=1, flags=re.MULTILINE)
    text = re.sub(r"mainObjectFileID: \d+", f"mainObjectFileID: {main_file_id}", text, count=1)
    target_meta.write_text(text, encoding="utf-8")


def make_anim_clip(style: AvatarStyle, state: str, sheet_guid: str, entries_by_name: dict[str, dict[str, object]], anim_guid: str) -> Path:
    ANIM_DIR.mkdir(parents=True, exist_ok=True)
    frame_count = IDLE_FRAMES if state == "Idle" else WALK_FRAMES
    stop_time = frame_count / 12
    path = ANIM_DIR / f"{style.key}_{state}.anim"
    meta_path = path.with_suffix(path.suffix + ".meta")
    clip_name = f"{style.key}_{state}"
    curve_lines = []
    mapping_lines = []
    for frame in range(frame_count):
        name = sprite_name(style, state, frame)
        internal_id = entries_by_name[name]["internal_id"]
        time_value = frame / 12
        time_text = "0" if frame == 0 else f"{time_value:.8f}".rstrip("0").rstrip(".")
        curve_lines.extend(
            [
                f"    - time: {time_text}",
                f"      value: {{fileID: {internal_id}, guid: {sheet_guid}, type: 3}}",
            ]
        )
        mapping_lines.append(f"    - {{fileID: {internal_id}, guid: {sheet_guid}, type: 3}}")

    text = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {clip_name}
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves: []
  m_CompressedRotationCurves: []
  m_EulerCurves: []
  m_PositionCurves: []
  m_ScaleCurves: []
  m_FloatCurves: []
  m_PPtrCurves:
  - serializedVersion: 2
    curve:
{chr(10).join(curve_lines)}
    attribute: m_Sprite
    path: 
    classID: 212
    script: {{fileID: 0}}
    flags: 2
  m_SampleRate: 12
  m_WrapMode: 0
  m_Bounds:
    m_Center: {{x: 0, y: 0, z: 0}}
    m_Extent: {{x: 0, y: 0, z: 0}}
  m_ClipBindingConstant:
    genericBindings:
    - serializedVersion: 2
      path: 0
      attribute: 0
      script: {{fileID: 0}}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
    pptrCurveMapping:
{chr(10).join(mapping_lines)}
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {{fileID: 0}}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: {stop_time:.7f}
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: 1
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves: []
  m_EulerEditorCurves: []
  m_HasGenericRootTransform: 0
  m_HasMotionFloatCurves: 0
  m_Events: []
"""
    path.write_text(text, encoding="utf-8")
    write_meta_like(SOURCE_CONTROLLER_META.parent / "EngineerIdle_HD.anim.meta", meta_path, anim_guid, 7400000)
    return path


def make_controller(style: AvatarStyle, idle_guid: str, walk_guid: str, controller_guid: str) -> Path:
    ANIM_DIR.mkdir(parents=True, exist_ok=True)
    path = ANIM_DIR / f"{style.key}.controller"
    old_idle_guid = read_guid(ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerIdle_HD.anim.meta")
    old_walk_guid = read_guid(ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerWalk_HD.anim.meta")
    text = SOURCE_CONTROLLER.read_text(encoding="utf-8")
    text = re.sub(r"m_Name: EngineerCon_HD", f"m_Name: {style.key}", text, count=1)
    text = re.sub(r"m_Name: EngineerWalk_HD", f"m_Name: {style.key}_Walk", text, count=1)
    text = re.sub(r"m_Name: EngineerIdle_HD", f"m_Name: {style.key}_Idle", text, count=1)
    text = text.replace(f"guid: {old_walk_guid}, type: 2", f"guid: {walk_guid}, type: 2")
    text = text.replace(f"guid: {old_idle_guid}, type: 2", f"guid: {idle_guid}, type: 2")
    path.write_text(text, encoding="utf-8")
    write_meta_like(SOURCE_CONTROLLER_META, path.with_suffix(path.suffix + ".meta"), controller_guid, 9100000)
    return path


def make_prefab(style: AvatarStyle, sheet_guid: str, first_sprite_id: int, controller_guid: str, prefab_guid: str) -> Path:
    PREFAB_DIR.mkdir(parents=True, exist_ok=True)
    path = PREFAB_DIR / f"{style.key}.prefab"
    old_sheet_guid = read_guid(ROOT / "Assets" / "Characters_HD.png.meta")
    old_controller_guid = read_guid(ROOT / "Assets" / "Animation" / "EngineerAni" / "EngineerCon_HD.controller.meta")
    text = SOURCE_PREFAB.read_text(encoding="utf-8")
    text = text.replace("m_Name: Engineer_HD", f"m_Name: Avatar_{style.key}", 1)
    text = re.sub(r"m_Sprite: \{fileID: [-0-9]+, guid: [0-9a-f]+, type: 3\}", f"m_Sprite: {{fileID: {first_sprite_id}, guid: {sheet_guid}, type: 3}}", text, count=1)
    text = text.replace(old_sheet_guid, sheet_guid)
    text = text.replace(old_controller_guid, controller_guid)
    path.write_text(text, encoding="utf-8")
    write_meta_like(SOURCE_PREFAB_META, path.with_suffix(path.suffix + ".meta"), prefab_guid, 100100000)
    return path


def main() -> None:
    AVATAR_DIR.mkdir(parents=True, exist_ok=True)
    ANIM_DIR.mkdir(parents=True, exist_ok=True)
    PREFAB_DIR.mkdir(parents=True, exist_ok=True)

    sheet_guid = existing_or_new_guid(SHEET_META_PATH)
    entries = sprite_entries()
    entries_by_name = {str(entry["name"]): entry for entry in entries}

    make_sheet()
    make_sheet_meta(sheet_guid, entries)

    for style in AVATARS:
        idle_meta = ANIM_DIR / f"{style.key}_Idle.anim.meta"
        walk_meta = ANIM_DIR / f"{style.key}_Walk.anim.meta"
        controller_meta = ANIM_DIR / f"{style.key}.controller.meta"
        prefab_meta = PREFAB_DIR / f"{style.key}.prefab.meta"

        idle_guid = existing_or_new_guid(idle_meta)
        walk_guid = existing_or_new_guid(walk_meta)
        controller_guid = existing_or_new_guid(controller_meta)
        prefab_guid = existing_or_new_guid(prefab_meta)

        make_anim_clip(style, "Idle", sheet_guid, entries_by_name, idle_guid)
        make_anim_clip(style, "Walk", sheet_guid, entries_by_name, walk_guid)
        make_controller(style, idle_guid, walk_guid, controller_guid)

        first_sprite = entries_by_name[sprite_name(style, "Idle", 0)]
        make_prefab(style, sheet_guid, int(first_sprite["internal_id"]), controller_guid, prefab_guid)

    print(f"Wrote {SHEET_PATH.relative_to(ROOT)}")
    print(f"Wrote {len(AVATARS)} avatar controllers and prefabs under {AVATAR_DIR.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
