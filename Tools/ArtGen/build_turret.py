"""PixelLab 으로 만든 뻐꾸기 시계 포탑 프레임을 게임용 시트로 만든다 (적 탄 그림 포함)."""
import glob
import os

from PIL import Image, ImageDraw

from generate_chrono_art import internal_id, write_texture

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "source", "enemies", "cuckoo_turret")
OUT = os.path.join(ROOT, "Assets", "Art", "Characters")

CELL_W, CELL_H = 128, 112
FEET_Y = 108
PPU = 56  # 구울(42)보다 촘촘하게 -> 화면에서 약 1.8 유닛 높이

# (이름, 애니메이션 폴더, 사용할 프레임 번호)
ANIMS = [
    ("Idle", "anim_idle", [0, 1, 2, 3]),
    ("Attack", "anim_attack", [1, 2]),
    ("Death", "anim_death", [1, 2, 3, 4, 5, 6, 7, 8]),
]


def to_frame(path):
    half = Image.open(path).convert("RGBA").resize((128, 128), Image.NEAREST)
    b = half.getbbox()
    frame = Image.new("RGBA", (CELL_W, CELL_H))
    frame.alpha_composite(half, (CELL_W // 2 - 64, FEET_Y - b[3]))
    return frame


def bullet():
    size = 12
    img = Image.new("RGBA", (size, size))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, size - 1, size - 1], fill=(16, 40, 60, 255))
    d.ellipse([1, 1, size - 2, size - 2], fill=(40, 200, 230, 255))
    d.ellipse([3, 3, size - 5, size - 5], fill=(160, 250, 255, 255))
    d.point([(4, 4), (5, 4), (4, 5)], fill=(255, 255, 255, 255))
    return img


def main():
    frames = []
    for kind, folder, picks in ANIMS:
        files = sorted(glob.glob(os.path.join(glob.escape(os.path.join(SRC, folder)), "frame_*.png")))
        frames += [(f"CuckooTurret {kind} {n}", to_frame(files[i])) for n, i in enumerate(picks)]

    orb = bullet()
    sheet = Image.new("RGBA", (CELL_W * len(frames) + orb.width, CELL_H))
    rects = []
    for i, (name, f) in enumerate(frames):
        sheet.alpha_composite(f, (i * CELL_W, 0))
        rects.append((name, i * CELL_W, 0, CELL_W, CELL_H))
    sheet.alpha_composite(orb, (CELL_W * len(frames), 0))
    rects.append(("EnemyBullet", CELL_W * len(frames), 0, orb.width, orb.height))

    guid = write_texture(os.path.join(OUT, "CuckooTurretSheet.png"), sheet, rects, ppu=PPU)
    print("guid", guid)
    for name, *_ in rects:
        print(f"{name}\t{internal_id(name)}")


if __name__ == "__main__":
    main()
