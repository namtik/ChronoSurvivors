"""
PixelLab 에서 만든 캐릭터 애니메이션 시트(256x256 칸, 3열 격자)를 게임용 스프라이트 시트로 변환한다.

- 흰 배경 제거, 정확히 절반(128px)으로 축소, 프레임마다 발 높이를 맞춘 뒤 64x64 칸에 배치
- 프레임 선택과 보정(눈 복원)은 아래 CHARACTERS 설정을 따른다
- 결과: Assets/Art/Characters/<이름>Sheet.png (+ 잘린 스프라이트 meta), 시계 바늘 칼날 PNG

실행: python Tools/ArtGen/build_character_sheets.py   (프로젝트 루트에서)
원본: Tools/ArtGen/source/*.png
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from generate_chrono_art import write_texture, folder_meta  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Tools", "ArtGen", "source")
OUT = os.path.join(ROOT, "Assets", "Art", "Characters")

CELL = 64          # 게임용 프레임 크기 (절반 축소 후)
FEET_Y = 56        # 프레임 안에서 발바닥 위치 (위에서부터). 중심(32)이 몸통 가운데쯤 오도록
PPU = 36           # 키 약 50px -> 약 1.4 유닛

ORANGE = lambda q: q[3] > 0 and q[0] > 200 and 120 < q[1] < 200 and q[2] < 80
GOLD = lambda q: q[3] > 0 and q[0] > 180 and q[1] > 140 and q[2] < 90
CYAN = lambda q: q[3] > 0 and q[2] > 200 and q[1] > 180 and q[0] < 150


def load_cells(name):
    """3열 격자 시트에서 내용이 있는 256x256 칸을 순서대로 꺼냄 (흰 배경은 투명 처리)"""
    im = Image.open(os.path.join(SRC, name)).convert("RGBA")
    cells = []
    for r in range(im.height // 256):
        for c in range(im.width // 256):
            cell = im.crop((c * 256, r * 256, c * 256 + 256, r * 256 + 256))
            px = cell.load()
            for y in range(256):
                for x in range(256):
                    q = px[x, y]
                    if q[0] > 245 and q[1] > 245 and q[2] > 245:
                        px[x, y] = (0, 0, 0, 0)
            if cell.getbbox():
                cells.append(cell)
    return cells


def points(img, pred, y0=0, y1=256):
    return [(x, y) for y in range(y0, y1) for x in range(256) if pred(img.getpixel((x, y)))]


def restore_mage_eyes(src, dst):
    """메이지: 후드 금색 테두리 위치를 기준으로 src 의 하늘색 눈을 dst 에 옮겨 그림"""
    top = lambda im: min(y for _, y in points(im, GOLD))
    dy = top(dst) - top(src)
    out = dst.copy()
    for x, y in points(src, CYAN):
        out.putpixel((x, y + dy), src.getpixel((x, y)))
    return out


def restore_mouse_eyes(src, dst):
    """생쥐: 머리 위 고글 위치를 기준으로 src 의 눈 영역을 dst 에 덮어씀"""
    def goggles(im):
        top = im.getbbox()[1]
        pts = points(im, ORANGE, top, top + 30)
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        return min(xs), min(ys), max(xs), max(ys)

    sg = goggles(src)
    dark = points(src, lambda q: q[3] > 0 and sum(q[:3]) < 150, sg[3] + 3, sg[3] + 16)
    dark = [p for p in dark if sg[0] - 2 <= p[0] <= sg[2] + 4]
    box = (min(p[0] for p in dark) - 1, min(p[1] for p in dark) - 1,
           max(p[0] for p in dark) + 2, max(p[1] for p in dark) + 2)
    tg = goggles(dst)
    out = dst.copy()
    out.alpha_composite(src.crop(box), (box[0] + tg[2] - sg[2], box[1] + tg[3] - sg[3]))
    return out


def to_game_frame(cell):
    """256 칸 -> 절반 축소 -> 발을 FEET_Y 에 맞춘 64x64 프레임"""
    half = cell.resize((128, 128), Image.NEAREST)
    b = half.getbbox()
    frame = Image.new("RGBA", (CELL, CELL))
    # 가로는 칸 중심(64)을 프레임 중심(32)에, 세로는 발바닥을 FEET_Y 에
    frame.alpha_composite(half, (CELL // 2 - 64, FEET_Y - b[3]))
    return frame


# 캐릭터별 프레임 선택. (원본 칸 번호, 재생 시간) 0번 칸은 PixelLab 에 올린 원본 이미지
CHARACTERS = {
    "ChronoMage": {
        "idle": ("chrono_mage_idle_sheet.png", [(1, 0.22), (2, 0.22), (6, 0.22), (3, 0.12)]),  # 눈 깜빡임
        "run": ("chrono_mage_run_sheet.png", [(i, 0.1) for i in range(1, 7)]),
        "fix_run": {4: ("mage", 3)},  # 4번 칸은 눈이 사라져서 바로 앞 3번 칸의 눈을 옮김
    },
    "GunslingerCat": {
        "idle": ("gunslinger_cat_idle_sheet.png", [(0, 0.18), (1, 0.18), (2, 0.18), (3, 0.18)]),
        "run": ("gunslinger_cat_run_sheet.png", [(i, 0.1) for i in range(1, 7)]),
    },
    "RapidMouse": {
        "idle": ("rapid_mouse_idle_sheet.png", [(1, 0.18), (2, 0.11), (3, 0.18), (4, 0.18), (5, 0.18), (6, 0.18)]),
        "run": ("rapid_mouse_run_sheet.png", [(i, 0.1) for i in range(1, 7)]),
        "fix_idle": {1: ("mouse", 6), 3: ("mouse", 6), 4: ("mouse", 6)},  # 눈 감은 칸에 6번 칸의 눈 (2번은 깜빡임으로 유지)
    },
}


def build(name, cfg):
    sheets = {}
    durations = {}
    for anim in ("idle", "run"):
        sheet_file, picks = cfg[anim]
        cells = load_cells(sheet_file)
        fixes = cfg.get("fix_" + anim, {})
        frames = []
        for idx, dur in picks:
            cell = cells[idx]
            if idx in fixes:
                kind, src = fixes[idx]
                cell = (restore_mage_eyes if kind == "mage" else restore_mouse_eyes)(cells[src], cell)
            frames.append(to_game_frame(cell))
        sheets[anim] = frames
        durations[anim] = [d for _, d in picks]

    all_frames = [("Idle", f) for f in sheets["idle"]] + [("Run", f) for f in sheets["run"]]
    sheet = Image.new("RGBA", (CELL * len(all_frames), CELL))
    rects, counters = [], {"Idle": 0, "Run": 0}
    for i, (kind, f) in enumerate(all_frames):
        sheet.alpha_composite(f, (i * CELL, 0))
        rects.append((f"{name} {kind} {counters[kind]}", i * CELL, 0, CELL, CELL))
        counters[kind] += 1
    guid = write_texture(os.path.join(OUT, name + "Sheet.png"), sheet, rects, ppu=PPU)
    return guid, [r[0] for r in rects], durations


def build_blade():
    """시계 바늘 칼날: 정확히 4분의 1 로 축소 (회전 무기라 도트 굵기 차이가 잘 드러나지 않음)"""
    cell = load_cells("clock_blade_256.png")[0]
    b = cell.getbbox()
    blade = cell.crop(b)
    blade = blade.resize((blade.width // 4, blade.height // 4), Image.NEAREST)
    canvas = Image.new("RGBA", (blade.width + 2, blade.height + 2))
    canvas.alpha_composite(blade, (1, 1))
    out = os.path.join(ROOT, "Assets", "Art", "Items")
    return write_texture(os.path.join(out, "ClockBlade.png"), canvas, None, ppu=36)


def build_guns():
    """손에 드는 총: 칼날처럼 정확히 4분의 1 로 축소. 총구는 오른쪽을 향해야 함"""
    out = os.path.join(ROOT, "Assets", "Art", "Items")
    result = {}
    for src, name in [("revolver_256.png", "Revolver"), ("smg_256.png", "SMG")]:
        cell = load_cells(src)[0]
        gun = cell.crop(cell.getbbox())
        gun = gun.resize((gun.width // 4, gun.height // 4), Image.NEAREST)
        canvas = Image.new("RGBA", (gun.width + 2, gun.height + 2))
        canvas.alpha_composite(gun, (1, 1))
        result[name] = write_texture(os.path.join(out, name + ".png"), canvas, None, ppu=36)
    return result


def main():
    os.makedirs(OUT, exist_ok=True)
    folder_meta(OUT)
    result = {}
    for name, cfg in CHARACTERS.items():
        result[name] = build(name, cfg)
        print(name, result[name][0], len(result[name][1]), "frames")
    print("ClockBlade", build_blade())
    print("Guns", build_guns())
    return result


if __name__ == "__main__":
    main()


# ---------------- 투사체 (직접 그림, 위쪽을 향함) ----------------
PROJ_PALETTE = {
    ".": (0, 0, 0, 0),
    "K": (0x31, 0x09, 0x36, 255),  # 외곽선
    "W": (0xff, 0xff, 0xf4, 255),  # 가장 밝은 심
    "C": (0x7f, 0xf6, 0xff, 255),  # 하늘색 마력
    "c": (0x3a, 0xa8, 0xd8, 255),  # 진한 하늘색
    "B": (0x3b, 0x2f, 0x7a, 255),  # 남색 테
    "Y": (0xfa, 0xdf, 0x4e, 255),  # 밝은 황동
    "G": (0xed, 0xa1, 0x32, 255),  # 황동
    "g": (0xd1, 0x66, 0x1c, 255),  # 어두운 황동
    "T": (0x5f, 0xe3, 0xf0, 255),  # 청록 빛
    "t": (0x2f, 0x8a, 0x99, 255),  # 어두운 청록
}
PROJECTILES = {
    # 메이지: 꼬리가 달린 하늘색 마법탄
    "BoltMagic": [
        "..KKK..",
        ".KCWCK.",
        "KCWWWCK",
        "KcCWCcK",
        ".KcCcK.",
        ".KcCcK.",
        "..KcK..",
        "..KBK..",
        "...K...",
    ],
    # 고양이: 굵은 황동 탄환
    "BulletRevolver": [
        ".KK.",
        "KYGK",
        "KYGK",
        "KGgK",
        "KGgK",
        "KggK",
        ".KK.",
    ],
    # 생쥐: 청록 빛이 도는 작은 탄
    "BulletSMG": [
        ".K.",
        "KTK",
        "KTK",
        "KtK",
        ".K.",
    ],
}


def build_projectiles():
    out = os.path.join(ROOT, "Assets", "Art", "Items")
    result = {}
    for name, rows in PROJECTILES.items():
        img = Image.new("RGBA", (len(rows[0]), len(rows)))
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                img.putpixel((x, y), PROJ_PALETTE[ch])
        # 탄은 작아서 PPU를 낮춰 화면에서 잘 보이게 (마법탄 약 0.35 유닛, 총알 약 0.3 유닛)
        ppu = {"BoltMagic": 20, "BulletRevolver": 22, "BulletSMG": 20}[name]
        result[name] = write_texture(os.path.join(out, name + ".png"), img, None, ppu=ppu)
    return result


if __name__ == "__main__":
    print("Projectiles", build_projectiles())


# ---------------- 적과 경험치 보석 ----------------
# 적 프레임: (원본 시트, 칸 번호들). 0번 칸은 PixelLab 에 올린 원본 이미지
ENEMY_WALK = ("clockwork_ghoul_walk_sheet.png", [1, 2, 3, 4, 5, 6])
ENEMY_DEATH = ("clockwork_ghoul_death_sheet.png", [1, 2, 3, 4])
ENEMY_PPU = 42      # 플레이어(36)보다 촘촘하게 -> 플레이어 키의 약 80%
ENEMY_CELL_W = 96   # 쓰러지는 프레임이 옆으로 넓어서 가로 칸을 넓힘


def to_enemy_frame(cell):
    """256 칸 -> 절반 축소 -> 발을 FEET_Y 에 맞춘 96x64 프레임 (가로 중심 유지)"""
    half = cell.resize((128, 128), Image.NEAREST)
    b = half.getbbox()
    frame = Image.new("RGBA", (ENEMY_CELL_W, CELL))
    frame.alpha_composite(half, (ENEMY_CELL_W // 2 - 64, FEET_Y - b[3]))
    return frame


def build_enemy_and_gem():
    frames = []
    for kind, (sheet_file, picks) in [("Run", ENEMY_WALK), ("Death", ENEMY_DEATH)]:
        cells = load_cells(sheet_file)
        frames += [(f"ClockworkGhoul {kind} {n}", to_enemy_frame(cells[i])) for n, i in enumerate(picks)]

    sheet = Image.new("RGBA", (ENEMY_CELL_W * len(frames), CELL))
    rects = []
    for i, (name, f) in enumerate(frames):
        sheet.alpha_composite(f, (i * ENEMY_CELL_W, 0))
        rects.append((name, i * ENEMY_CELL_W, 0, ENEMY_CELL_W, CELL))
    g_enemy = write_texture(os.path.join(OUT, "ClockworkGhoulSheet.png"), sheet, rects, ppu=ENEMY_PPU)

    gem = load_cells("time_crystal_256.png")[0]
    gem = gem.crop(gem.getbbox())
    gem = gem.resize((gem.width // 4, gem.height // 4), Image.NEAREST)
    canvas = Image.new("RGBA", (gem.width + 2, gem.height + 2))
    canvas.alpha_composite(gem, (1, 1))
    g_gem = write_texture(os.path.join(ROOT, "Assets", "Art", "Items", "TimeCrystal.png"), canvas, None, ppu=30)
    return g_enemy, [r[0] for r in rects], g_gem


if __name__ == "__main__":
    print("EnemyAndGem", build_enemy_and_gem())
