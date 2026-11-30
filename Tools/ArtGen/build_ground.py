"""
Cainos Pixel Art Top Down 의 석판 타일 조각(3x3, 3x1, 1x3, 1x1)을 무작위로 빈틈없이 채워
무한 바닥용 청크 이미지를 만든다. 조각마다 테두리가 있어 청크를 이어 붙여도 경계가 보이지 않는다.

실행: python Tools/ArtGen/build_ground.py   (프로젝트 루트에서)
주의: Asset Store 에셋에서 만든 이미지이므로 공개 저장소에 올리지 말 것
"""
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from generate_chrono_art import write_texture  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TILESET = os.path.join(ROOT, "Assets", "Cainos", "Pixel Art Top Down - Basic", "Texture", "TX Tileset Stone Ground.png")
OUT = os.path.join(ROOT, "Assets", "Art", "Tiles", "CainosGroundChunk.png")

T = 32          # Cainos 타일 크기 (PPU 32 -> 1 유닛)
N = 16          # 청크 한 변의 타일 수 (16 유닛)
SEED = 7


def main():
    ts = Image.open(TILESET).convert("RGBA")
    piece = lambda c, r, w, h: ts.crop((c * T, r * T, (c + w) * T, (r + h) * T))
    # (그림, 가로 칸, 세로 칸, 등장 가중치)
    pieces = [(piece(0, 0, 3, 3), 3, 3, 3), (piece(3, 0, 1, 3), 1, 3, 2),
              (piece(0, 3, 3, 1), 3, 1, 2), (piece(3, 3, 1, 1), 1, 1, 1)]

    rng = random.Random(SEED)
    used = [[False] * N for _ in range(N)]
    img = Image.new("RGBA", (N * T, N * T))
    for y in range(N):
        for x in range(N):
            if used[y][x]:
                continue
            options = [(p, w, h) for p, w, h, weight in pieces for _ in range(weight)
                       if x + w <= N and y + h <= N
                       and all(not used[yy][xx] for yy in range(y, y + h) for xx in range(x, x + w))]
            p, w, h = rng.choice(options)
            img.alpha_composite(p, (x * T, y * T))
            for yy in range(y, y + h):
                for xx in range(x, x + w):
                    used[yy][xx] = True

    print("CainosGroundChunk", write_texture(OUT, img, None, ppu=T))


if __name__ == "__main__":
    main()
