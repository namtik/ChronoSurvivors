"""
Kenney 에셋(CC0) 중 게임에 쓰는 파일만 골라 Assets/ThirdParty/Kenney 로 가져오고 Unity .meta 를 만든다.

사용법 (프로젝트 루트에서):
    python Tools/ArtGen/import_kenney.py <zip 들을 압축 해제한 폴더>
해제 폴더 안에 desert-shooter-pack_1.0, pixel-ui-pack, particle-pack, crosshair-pack 폴더가 있어야 한다.
이미 .meta 가 있으면 guid 를 유지한다.
"""
import os
import shutil
import sys
import uuid

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from generate_chrono_art import write_texture, existing_guid, folder_meta  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEST = os.path.join(ROOT, "Assets", "ThirdParty", "Kenney")


def ensure_dir(path):
    os.makedirs(path, exist_ok=True)
    # Assets 아래 모든 상위 폴더에 폴더 meta 생성
    rel = os.path.relpath(path, os.path.join(ROOT, "Assets"))
    cur = os.path.join(ROOT, "Assets")
    for part in rel.split(os.sep):
        cur = os.path.join(cur, part)
        folder_meta(cur)


def sliced_sheet(src, dst, cell, names, ppu):
    """packed 타일맵을 cell 크기로 잘라 이름을 붙인다. names[row][col], None 이면 건너뜀."""
    img = Image.open(src).convert("RGBA")
    frames = []
    for r, row in enumerate(names):
        for c, name in enumerate(row):
            if name:
                frames.append((name, c * cell, r * cell, cell, cell))
    return write_texture(dst, img, frames, ppu=ppu)


def single_texture(src, dst, ppu, scale=1, filter_mode=0):
    img = Image.open(src).convert("RGBA")
    if scale != 1:
        img = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
    return write_texture(dst, img, None, ppu=ppu, filter_mode=filter_mode)


def copy_audio(src, dst):
    shutil.copyfile(src, dst)
    meta = dst + ".meta"
    if not os.path.exists(meta):
        with open(meta, "w", encoding="utf-8", newline="\n") as f:
            f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n")


def main(src_root):
    desert = os.path.join(src_root, "desert-shooter-pack_1.0")
    ui = os.path.join(src_root, "pixel-ui-pack")
    particles = os.path.join(src_root, "particle-pack", "PNG (Transparent)")

    # ---- Desert Shooter: 캐릭터, 무기/조준점, 적 (24px, PPU 24)
    d_out = os.path.join(DEST, "DesertShooter")
    ensure_dir(d_out)
    animals = ["Cat", "Bear", "Mouse", "Rabbit"]
    sliced_sheet(os.path.join(desert, "PNG", "Players", "Tilemap", "tilemap_packed.png"),
                 os.path.join(d_out, "Players.png"), 24,
                 [[f"{a} 0", f"{a} 1", f"{a} 2", f"{a} Dead"] for a in animals], 24)
    sliced_sheet(os.path.join(desert, "PNG", "Weapons", "Tilemap", "tilemap_packed.png"),
                 os.path.join(d_out, "Weapons.png"), 24,
                 [[f"Gold {i}" for i in range(10)],
                  [f"Teal {i}" for i in range(10)],
                  [f"Crosshair {i}" for i in range(10)],
                  [None] * 10], 24)
    sliced_sheet(os.path.join(desert, "PNG", "Enemies", "Tilemap", "tilemap_packed.png"),
                 os.path.join(d_out, "Enemies.png"), 24,
                 [[f"{e} 0", f"{e} 1", f"{e} 2", f"{e} Dead"] for e in ["Slime", "Bat", "Sprout", "Brute"]], 24)

    s_out = os.path.join(d_out, "Sounds")
    ensure_dir(s_out)
    for name in sorted(os.listdir(os.path.join(desert, "Sounds"))):
        if name.endswith(".ogg"):
            copy_audio(os.path.join(desert, "Sounds", name), os.path.join(s_out, name))

    # ---- Pixel UI: Ancient 9-slice (1080p 기준에서 보이도록 4배 확대)
    u_out = os.path.join(DEST, "PixelUI")
    ensure_dir(u_out)
    for name in ["grey", "grey_pressed", "grey_inlay", "brown", "brown_pressed", "tan", "tan_inlay"]:
        single_texture(os.path.join(ui, "9-Slice", "Ancient", f"{name}.png"),
                       os.path.join(u_out, f"ancient_{name}.png"), ppu=100, scale=4)

    # ---- Particles: 부드러운 이펙트이므로 Bilinear 필터
    p_out = os.path.join(DEST, "Particles")
    ensure_dir(p_out)
    for name in ["magic_03", "smoke_04", "star_06", "light_02", "circle_05"]:
        single_texture(os.path.join(particles, f"{name}.png"), os.path.join(p_out, f"{name}.png"),
                       ppu=256, filter_mode=1)

    # ---- Crosshair: 흰색 외곽선 조준점 (어두운 바닥에서도 잘 보임)
    c_out = os.path.join(DEST, "Crosshair")
    ensure_dir(c_out)
    single_texture(os.path.join(src_root, "crosshair-pack", "PNG", "Outline", "crosshair-007.png"),
                   os.path.join(c_out, "crosshair_007.png"), ppu=100, filter_mode=1)

    # ---- 라이선스 사본
    with open(os.path.join(DEST, "LICENSE-Kenney.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("Assets in this folder are by Kenney (www.kenney.nl), licensed CC0 1.0.\n"
                "Desert Shooter Pack, Pixel UI Pack, Particle Pack, Crosshair Pack.\n")
    lic_meta = os.path.join(DEST, "LICENSE-Kenney.txt.meta")
    if not os.path.exists(lic_meta):
        with open(lic_meta, "w", encoding="utf-8", newline="\n") as f:
            f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                    "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")

    for rel in ["DesertShooter/Players.png", "DesertShooter/Weapons.png", "DesertShooter/Enemies.png"]:
        print(rel, existing_guid(os.path.join(DEST, rel) + ".meta"))


if __name__ == "__main__":
    main(sys.argv[1])
