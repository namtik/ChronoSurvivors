"""
Chrono Survivors pixel art generator.

Undead Survivor 에셋과 같은 규격(18px 그리드, 18 PPU, Point 필터)으로
플레이어 캐릭터 시트와 '시간의 폐허' 바닥 타일을 생성하고 Unity .meta 파일까지 만든다.
이미 .meta가 있으면 guid를 유지하므로 다시 실행해도 씬/프리팹 참조가 깨지지 않는다.

실행: python Tools/ArtGen/generate_chrono_art.py   (프로젝트 루트에서, Pillow 필요)
"""
import os
import random
import re
import uuid
import zlib

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_CHAR = os.path.join(ROOT, "Assets", "Art", "Characters")
OUT_TILE = os.path.join(ROOT, "Assets", "Art", "Tiles")
PPU = 18


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# ---------------------------------------------------------------- character
CHAR_PALETTE = {
    ".": (0, 0, 0, 0),
    "K": hexc("1a1430"),  # outline
    "H": hexc("3b2f7a"),  # cloak
    "h": hexc("2a2158"),  # cloak shadow
    "L": hexc("5a4aa8"),  # cloak light
    "G": hexc("e8b84a"),  # gold trim
    "S": hexc("120c24"),  # face shadow
    "E": hexc("7ff6ff"),  # glowing eyes
    "B": hexc("2b1d14"),  # boots
    "W": hexc("c99a3c"),  # brass belt
    "C": hexc("f4ecd0"),  # clock face
}

BODY = [
    "......KKKKK.......",
    ".....KHHHHHK......",
    "....KHLLHHHHK.....",
    "....KHLHHHHHHK....",
    "...KHLHSSSSHHK....",
    "...KHHSSESSEHK....",
    "...KHHSSSSSSHK....",
    "...KGHHSSSSHHGK...",
    "..KGGHHHHHHHHGGK..",
    "..KHLHHHHHHHHHHKKK",
    "..KHLHHHHHHHHhHKCK",
    "..KHLHHWWWWHHhHKKK",
    "..KHHHHHHHHHHhHK..",
    "..KHHHHHHHHHhhHK..",
    "..KGHHHHHHHHhhGK..",
    "..KGGGGGGGGGGGGK..",
]

LEGS = {
    "idle": ["...KhhhKKKhhhK....", "...KBBK...KBBK....", "...KBBK...KBBK....", "...KKKK...KKKK...."],
    "runA": ["...KhhhKKhhhK.....", "..KBBK....KBBK....", ".KBBK......KBK....", ".KKK.......KKK...."],
    "runB": ["....KhhhhhhK......", "....KBBKBBK.......", ".....KBBBK........", ".....KKKK........."],
    "runC": ["...KhhhKKhhhK.....", "...KBK...KBBK.....", "...KBK....KBBK....", "...KKK.....KKKK..."],
}


def char_frame(legs, bob):
    rows = [r.ljust(18, ".")[:18] for r in BODY + LEGS[legs]]
    if bob:  # 몸 전체를 1px 아래로 (발 위치는 유지)
        rows = ["." * 18] + rows[:15] + rows[16:]
    img = Image.new("RGBA", (18, 20))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            img.putpixel((x, y), CHAR_PALETTE[ch])
    return img


# ---------------------------------------------------------------- tiles
STONE = hexc("3a3f5c")
STONE_L = hexc("4a5175")
STONE_D = hexc("2b2f45")
STONE_DD = hexc("22253a")
GAP = hexc("1b1d2c")
BRASS = hexc("c9a04a")
BRASS_D = hexc("8a6a2c")
BRASS_L = hexc("f0d27a")
RUNE = hexc("5fe3f0")
RUNE_D = hexc("2f8a99")


def slab(rng):
    t = Image.new("RGBA", (PPU, PPU), STONE)
    for y in range(PPU):
        for x in range(PPU):
            r = rng.random()
            if r < 0.12:
                t.putpixel((x, y), STONE_D)
            elif r < 0.18:
                t.putpixel((x, y), STONE_L)
    for i in range(PPU):  # 경사 테두리: 위/왼쪽 밝게, 아래/오른쪽 어둡게, 가장자리 줄눈
        t.putpixel((i, 1), STONE_L)
        t.putpixel((1, i), STONE_L)
        t.putpixel((i, PPU - 2), STONE_DD)
        t.putpixel((PPU - 2, i), STONE_DD)
        t.putpixel((i, 0), GAP)
        t.putpixel((0, i), GAP)
        t.putpixel((i, PPU - 1), GAP)
        t.putpixel((PPU - 1, i), GAP)
    return t


def plot_circle(t, cx, cy, r, color, steps=64):
    import math
    for i in range(steps):
        a = 2 * math.pi * i / steps
        t.putpixel((int(round(cx + r * math.cos(a))), int(round(cy + r * math.sin(a)))), color)


def tile_cracked(rng):
    t = slab(rng)
    x, y = 4, 3
    for _ in range(12):
        t.putpixel((x, y), GAP)
        if rng.random() < 0.6:
            t.putpixel((min(x + 1, PPU - 3), y), STONE_DD)
        x = max(2, min(PPU - 3, x + rng.choice([0, 1, 1])))
        y = max(2, min(PPU - 3, y + 1))
    return t


def tile_gear(rng):
    import math
    t = slab(rng)
    c = 8.5
    for y in range(PPU):
        for x in range(PPU):
            d = math.hypot(x - c, y - c)
            ang = math.atan2(y - c, x - c)
            tooth = (math.cos(ang * 8) > 0.3)
            if d <= 4.2 or (tooth and d <= 5.6):
                t.putpixel((x, y), BRASS)
            if 4.2 < d <= 4.9 and not tooth:
                t.putpixel((x, y), BRASS_D)
            if d <= 1.6:
                t.putpixel((x, y), STONE_DD)
            elif 2.6 <= d <= 3.2:
                t.putpixel((x, y), BRASS_D)
    t.putpixel((7, 6), BRASS_L)
    t.putpixel((6, 7), BRASS_L)
    return t


def tile_clock(rng):
    import math
    t = slab(rng)
    plot_circle(t, 8.5, 8.5, 6, BRASS_D)
    plot_circle(t, 8.5, 8.5, 5, STONE_DD, steps=48)
    for i in range(12):
        a = 2 * math.pi * i / 12
        t.putpixel((int(round(8.5 + 4.4 * math.cos(a))), int(round(8.5 + 4.4 * math.sin(a)))),
                   BRASS_L if i % 3 == 0 else BRASS)
    for k in range(4):  # 시침
        t.putpixel((8, 8 - k), BRASS_L)
    for k in range(4):  # 분침
        t.putpixel((8 + k, 8 + k // 2), BRASS)
    t.putpixel((8, 8), BRASS_L)
    return t


def tile_rune(rng):
    t = slab(rng)
    hourglass = [
        ".RRRRRRR.",
        "..R...R..",
        "...R.R...",
        "....R....",
        "...R.R...",
        "..R...R..",
        ".RRRRRRR.",
    ]
    ox, oy = 4, 5
    for y, row in enumerate(hourglass):
        for x, ch in enumerate(row):
            if ch == "R":
                t.putpixel((ox + x, oy + y), RUNE)
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    px, py = ox + x + dx, oy + y + dy
                    if 2 <= px < PPU - 2 and 2 <= py < PPU - 2 and t.getpixel((px, py)) != RUNE:
                        t.putpixel((px, py), RUNE_D)
    return t


def tile_rubble(rng):
    t = slab(rng)
    for _ in range(4):
        x, y = rng.randint(3, PPU - 5), rng.randint(3, PPU - 5)
        t.putpixel((x, y), STONE_L)
        t.putpixel((x + 1, y), STONE_D)
        t.putpixel((x, y + 1), STONE_DD)
    return t


TILE_DEFS = [
    ("Floor", lambda r: slab(r), 82),
    ("Cracked", tile_cracked, 7),
    ("Rubble", tile_rubble, 5),
    ("Gear", tile_gear, 2),
    ("Clock", tile_clock, 2),
    ("Rune", tile_rune, 2),
]


# ---------------------------------------------------------------- unity meta
META_HEAD = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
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
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMasterTextureLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: {filter_mode}
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {sprite_mode}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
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
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites:{sprites}
    outline: []
    physicsShape: []
    bones: []
    spriteID: {sheet_id}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable:{name_table}
  spritePackingTag:
  pSDRemoveMatte: 0
  pSDShowRemoveMatteOption: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

SPRITE_ENTRY = """
    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []"""


def internal_id(name):
    # 이름 기반의 고정 ID (재생성해도 같은 값 -> 참조 유지)
    v = zlib.crc32(name.encode("utf-8"))
    return v - (1 << 32) if v >= (1 << 31) else v


def existing_guid(meta_path):
    if os.path.exists(meta_path):
        m = re.search(r"guid: (\w+)", open(meta_path, encoding="utf-8").read())
        if m:
            return m.group(1)
    return uuid.uuid4().hex


def write_texture(path, image, frames=None, ppu=PPU, filter_mode=0):
    """frames: [(name, x, y_top, w, h)] (y_top은 이미지 위쪽 기준). None이면 단일 스프라이트."""
    image.save(path)
    meta_path = path + ".meta"
    guid = existing_guid(meta_path)
    sprites, table = " []", " {}"
    if frames:
        H = image.size[1]
        sprites = "".join(
            SPRITE_ENTRY.format(name=n, x=x, y=H - y - h, w=w, h=h,
                                sid=uuid.uuid5(uuid.NAMESPACE_URL, guid + n).hex, iid=internal_id(n))
            for n, x, y, w, h in frames)
        table = "".join(f"\n      {n}: {internal_id(n)}" for n, *_ in frames)
    meta = META_HEAD.format(guid=guid, sprite_mode=2 if frames else 1, ppu=ppu, filter_mode=filter_mode,
                            sprites=sprites, name_table=table,
                            sheet_id=uuid.uuid5(uuid.NAMESPACE_URL, guid).hex)
    with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(meta)
    return guid


def folder_meta(path):
    meta = path + ".meta"
    if not os.path.exists(meta):
        with open(meta, "w", encoding="utf-8", newline="\n") as f:
            f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\n"
                    "DefaultImporter:\n  externalObjects: {}\n  userData: \n"
                    "  assetBundleName: \n  assetBundleVariant: \n")


def main():
    for d in (os.path.join(ROOT, "Assets", "Art"), OUT_CHAR, OUT_TILE):
        os.makedirs(d, exist_ok=True)
        folder_meta(d)

    # 플레이어 시트: Idle 0-1, Run 0-3 (18x20, 1px 간격)
    char_frames = [("Idle 0", "idle", False), ("Idle 1", "idle", True),
                   ("Run 0", "runA", False), ("Run 1", "runB", True),
                   ("Run 2", "runC", False), ("Run 3", "runB", True)]
    sheet = Image.new("RGBA", (len(char_frames) * 19 - 1, 20))
    rects = []
    for i, (name, legs, bob) in enumerate(char_frames):
        sheet.paste(char_frame(legs, bob), (i * 19, 0))
        rects.append((name, i * 19, 0, 18, 20))
    g_char = write_texture(os.path.join(OUT_CHAR, "ChronoMage.png"), sheet, rects)

    # 타일셋 (Tile Palette 용, 18x18, 1px 간격)
    tiles = []
    for name, fn, _ in TILE_DEFS:
        tiles.append((name, fn(random.Random(name))))
    tileset = Image.new("RGBA", (len(tiles) * 19 - 1, PPU))
    trects = []
    for i, (name, img) in enumerate(tiles):
        tileset.paste(img, (i * 19, 0))
        trects.append((name, i * 19, 0, PPU, PPU))
    g_tiles = write_texture(os.path.join(OUT_TILE, "ChronoRuinsTiles.png"), tileset, trects)

    # 런타임 바닥 청크: 16x16 타일을 가중치 랜덤으로 배치 (InfiniteGround에서 사용)
    rng = random.Random(1234)
    weights = [w for *_, w in TILE_DEFS]
    variants = {name: [fn(random.Random(f"{name}{k}")) for k in range(4)] for name, fn, _ in TILE_DEFS}
    chunk = Image.new("RGBA", (16 * PPU, 16 * PPU))
    for ty in range(16):
        for tx in range(16):
            name = rng.choices([n for n, *_ in TILE_DEFS], weights)[0]
            chunk.paste(rng.choice(variants[name]), (tx * PPU, ty * PPU))
    g_chunk = write_texture(os.path.join(OUT_TILE, "ChronoRuinsGround.png"), chunk)

    print("ChronoMage.png", g_char)
    print("ChronoRuinsTiles.png", g_tiles)
    print("ChronoRuinsGround.png", g_chunk)
    for name, *_ in rects:
        print(f"  {name}: {internal_id(name)}")


if __name__ == "__main__":
    main()
