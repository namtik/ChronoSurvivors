"""새 자세로 다시 만든 캐릭터 프레임을 게임용 시트로 만든다.

기존 시트와 같은 이름(Idle/Run)을 써서 캐릭터 데이터의 참조가 그대로 유지된다.
몸 중심은 칸 중심에 둔다(좌우 반전 시 자연스럽게 반대쪽을 향함).
"""
import glob
import os

from PIL import Image

from build_character_sheets import restore_mage_eyes
from generate_chrono_art import internal_id, write_texture

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "source", "poses")
OUT = os.path.join(ROOT, "Assets", "Art", "Characters")

CELL_H = 64
FEET_Y = 56

# 시트 이름: (포즈 폴더, 칸 가로, PPU, {애니메이션: (폴더, [(프레임 번호, 재생 시간)])}, 눈 복원)
# PPU 는 새 그림의 키를 기존 캐릭터 키에 맞춘 값
# 눈 복원: {애니메이션: {눈이 사라진 프레임 번호: 눈을 가져올 프레임 번호}}
CHARACTERS = {
    "GunslingerCat": ("cat_nohands", 64, 34, {
        "Idle": ("anim_idle", [(i, 0.18) for i in range(1, 5)]),
        "Run": ("anim_run", [(i, 0.1) for i in range(1, 7)]),
    }, {}),
    "RapidMouse": ("mouse_nohands", 64, 38, {
        "Idle": ("anim_idle", [(i, 0.18) for i in range(1, 5)]),
        "Run": ("anim_run", [(i, 0.1) for i in range(1, 7)]),
    }, {}),
    "ChronoMage": ("mage_nohands", 64, 35, {
        "Idle": ("anim_idle", [(i, 0.2) for i in range(1, 5)]),
        "Run": ("anim_run", [(i, 0.1) for i in range(1, 7)]),
    }, {"Idle": {2: 1}, "Run": {4: 3, 5: 3}}),
}


def frames_in(folder):
    return sorted(glob.glob(os.path.join(glob.escape(folder), "frame_*.png")))


def to_frame(image, cell_w):
    half = image.resize((128, 128), Image.NEAREST)
    b = half.getbbox()
    frame = Image.new("RGBA", (cell_w, CELL_H))
    frame.alpha_composite(half, (cell_w // 2 - 64, FEET_Y - b[3]))
    return frame


def muzzle(frame, ppu):
    """가장 오른쪽 불투명 픽셀(총구)을 칸 중심 기준 유닛 좌표로"""
    px = frame.load()
    for x in range(frame.width - 1, -1, -1):
        ys = [y for y in range(frame.height) if px[x, y][3] > 0]
        if ys:
            y = sum(ys) / len(ys)
            return round((x + 0.5 - frame.width / 2) / ppu, 3), round((frame.height / 2 - y) / ppu, 3)
    return 0.0, 0.0


def build(name, pose, cell_w, ppu, anims, eye_fixes):
    entries = []
    durations = {}
    for kind, (folder, picks) in anims.items():
        files = frames_in(os.path.join(SRC, pose, folder))
        fixes = eye_fixes.get(kind, {})
        for n, (i, d) in enumerate(picks):
            image = Image.open(files[i]).convert("RGBA")
            if i in fixes:
                image = restore_mage_eyes(Image.open(files[fixes[i]]).convert("RGBA"), image)
            entries.append((f"{name} {kind} {n}", to_frame(image, cell_w)))
        durations[kind] = [d for _, d in picks]

    sheet = Image.new("RGBA", (cell_w * len(entries), CELL_H))
    rects = []
    for i, (n, f) in enumerate(entries):
        sheet.alpha_composite(f, (i * cell_w, 0))
        rects.append((n, i * cell_w, 0, cell_w, CELL_H))
    guid = write_texture(os.path.join(OUT, name + "Sheet.png"), sheet, rects, ppu=ppu)

    print(name, "guid", guid)
    print("  rightmost", muzzle(entries[0][1], ppu))
    for kind, d in durations.items():
        print(" ", kind, d)
    for n, *_ in rects:
        print(f"  {n}\t{internal_id(n)}")


if __name__ == "__main__":
    for name, (pose, cell_w, ppu, anims, eye_fixes) in CHARACTERS.items():
        build(name, pose, cell_w, ppu, anims, eye_fixes)
