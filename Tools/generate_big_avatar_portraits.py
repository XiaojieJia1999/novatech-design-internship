from __future__ import annotations

from pathlib import Path
from collections import deque

from PIL import Image, ImageFilter

from generate_avatar_pack_assets import (
    AVATARS,
    existing_or_new_guid,
    stable_internal_id,
    stable_sprite_id,
)


ROOT = Path(__file__).resolve().parents[1]
SOURCE_PATH = ROOT / "Tools" / "avatar_sources" / "InternEngineerBig_AI_Source.png"
OUT_DIR = ROOT / "Assets" / "Resources" / "Avatars" / "BigPortraits"
SHEET_PATH = OUT_DIR / "InternEngineerBig.png"
SHEET_META_PATH = OUT_DIR / "InternEngineerBig.png.meta"

CELL_W = 420
CELL_H = 560
PPU = 100


def remove_green_screen(source: Image.Image) -> Image.Image:
    image = source.convert("RGBA")
    pixels = image.load()
    width, height = image.size

    for y in range(height):
        for x in range(width):
            r, g, b, a = pixels[x, y]
            green_strength = g - max(r, b)
            if g > 140 and green_strength > 26:
                if green_strength > 72:
                    pixels[x, y] = (r, g, b, 0)
                else:
                    alpha = max(0, min(a, int((72 - green_strength) / 46 * 255)))
                    pixels[x, y] = (r, g, b, alpha)
            elif a > 0 and green_strength > 12:
                pixels[x, y] = (r, min(g, (r + b) // 2 + 12), b, a)

    alpha = image.getchannel("A").filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.35))
    alpha = alpha.point(lambda value: 0 if value < 38 else value)
    cleaned = Image.new("RGBA", image.size, (0, 0, 0, 0))
    cleaned.alpha_composite(image)
    cleaned.putalpha(alpha)
    cleaned_pixels = cleaned.load()
    for y in range(height):
        for x in range(width):
            r, g, b, a = cleaned_pixels[x, y]
            if a > 0 and g > max(r, b) + 6:
                cleaned_pixels[x, y] = (r, min(g, (r + b) // 2 + 4), b, a)
    return cleaned


def keep_largest_alpha_component(image: Image.Image) -> Image.Image:
    width, height = image.size
    alpha = image.getchannel("A")
    alpha_bytes = alpha.tobytes()
    mask = bytearray(1 if value > 10 else 0 for value in alpha_bytes)
    visited = bytearray(width * height)
    best_component: list[int] = []

    for start in range(width * height):
        if visited[start] or not mask[start]:
            continue

        component: list[int] = []
        queue: deque[int] = deque([start])
        visited[start] = 1

        while queue:
            index = queue.pop()
            component.append(index)
            x = index % width

            neighbors = []
            if x > 0:
                neighbors.append(index - 1)
            if x < width - 1:
                neighbors.append(index + 1)
            if index >= width:
                neighbors.append(index - width)
            if index < width * (height - 1):
                neighbors.append(index + width)

            for neighbor in neighbors:
                if not visited[neighbor] and mask[neighbor]:
                    visited[neighbor] = 1
                    queue.append(neighbor)

        if len(component) > len(best_component):
            best_component = component

    if not best_component:
        return image

    new_alpha = bytearray(width * height)
    for index in best_component:
        new_alpha[index] = alpha_bytes[index]

    result = image.copy()
    result.putalpha(Image.frombytes("L", (width, height), bytes(new_alpha)))
    return result


def alpha_bbox(image: Image.Image) -> tuple[int, int, int, int]:
    bbox = image.getchannel("A").getbbox()
    if bbox is None:
        return (0, 0, image.width, image.height)
    return bbox


def expand_bbox(
    bbox: tuple[int, int, int, int],
    image_size: tuple[int, int],
    pad_x: int,
    pad_y: int,
) -> tuple[int, int, int, int]:
    left, top, right, bottom = bbox
    width, height = image_size
    return (
        max(0, left - pad_x),
        max(0, top - pad_y),
        min(width, right + pad_x),
        min(height, bottom + pad_y),
    )


def fit_character(character: Image.Image) -> Image.Image:
    bbox = expand_bbox(alpha_bbox(character), character.size, 18, 10)
    cropped = character.crop(bbox)

    scale = min((CELL_W - 22) / cropped.width, (CELL_H - 6) / cropped.height)
    target_size = (
        max(1, int(cropped.width * scale)),
        max(1, int(cropped.height * scale)),
    )
    resized = cropped.resize(target_size, Image.Resampling.LANCZOS)

    cell = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    x = (CELL_W - resized.width) // 2
    y = CELL_H - resized.height
    cell.alpha_composite(resized, (x, y))
    return cell


def make_sheet() -> None:
    if not SOURCE_PATH.exists():
        raise FileNotFoundError(f"Missing source portrait sheet: {SOURCE_PATH}")

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    source = remove_green_screen(Image.open(SOURCE_PATH))
    sheet = Image.new("RGBA", (len(AVATARS) * CELL_W, CELL_H), (0, 0, 0, 0))

    source_w, source_h = source.size
    for index, _style in enumerate(AVATARS):
        left = round(index * source_w / len(AVATARS))
        right = round((index + 1) * source_w / len(AVATARS))
        section = keep_largest_alpha_component(source.crop((left, 0, right, source_h)))
        cell = fit_character(section)
        sheet.alpha_composite(cell, (index * CELL_W, 0))

    sheet.save(SHEET_PATH)


def sprite_entries() -> list[dict[str, object]]:
    entries = []
    for index, style in enumerate(AVATARS):
        name = f"Big_{style.key}"
        entries.append(
            {
                "name": name,
                "internal_id": stable_internal_id(name),
                "sprite_id": stable_sprite_id(name),
                "x": index * CELL_W,
                "y": 0,
                "width": CELL_W,
                "height": CELL_H,
            }
        )
    return entries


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
  alignment: 9
  spritePivot: {{x: 0.5, y: 0.08}}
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
      pivot: {{x: 0.5, y: 0.08}}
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


def main() -> None:
    sheet_guid = existing_or_new_guid(SHEET_META_PATH)
    entries = sprite_entries()
    make_sheet()
    make_sheet_meta(sheet_guid, entries)
    print(f"Wrote {SHEET_PATH.relative_to(ROOT)} from {SOURCE_PATH.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
