"""PixelLab UI 생성으로 패널, 버튼 테두리 후보를 만든다.

사용: python generate_ui.py <이름> <가로> <세로> "<설명>" [...]
결과: source/ui/<이름>/candidate_XX.png 와 4배로 키운 sheet.png
"""
import base64
import io
import os
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image, ImageDraw

from generate_icons import find_images, request

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "source", "ui")
PALETTE = "deep navy blue, brass gold, dark bronze outline, small cyan accents"


def generate(name, width, height, description):
    import time

    started = request("POST", "/generate-ui-v2", {
        "description": description,
        "image_size": {"width": width, "height": height},
        "color_palette": PALETTE,
        "no_background": True,
    })
    job_id = started["background_job_id"]
    while True:
        time.sleep(6)
        job = request("GET", f"/background-jobs/{job_id}")
        if job.get("status") == "completed":
            break
        if job.get("status") == "failed":
            print(name, "failed:", str(job)[:400])
            return

    folder = os.path.join(OUT, name)
    os.makedirs(folder, exist_ok=True)
    tiles, seen = [], set()
    for b64 in find_images(job.get("last_response")):
        im = Image.open(io.BytesIO(base64.b64decode(b64))).convert("RGBA")
        if im.tobytes() in seen:
            continue
        seen.add(im.tobytes())
        im.save(os.path.join(folder, f"candidate_{len(tiles):02d}.png"))
        tiles.append(im)

    scale = 4
    cols = min(4, max(1, len(tiles)))
    cw, ch = width * scale + 16, height * scale + 24
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cw, rows * ch), (60, 60, 72, 255))
    draw = ImageDraw.Draw(sheet)
    for i, im in enumerate(tiles):
        x, y = (i % cols) * cw, (i // cols) * ch
        sheet.alpha_composite(im.resize((im.width * scale, im.height * scale), Image.NEAREST), (x + 8, y + 18))
        draw.text((x + 6, y + 3), f"{i:02d}", fill=(255, 220, 90, 255))
    sheet.save(os.path.join(folder, "sheet.png"))
    print(name, "saved", len(tiles), "candidates ->", folder)


if __name__ == "__main__":
    args = sys.argv[1:]
    jobs = [(args[i], int(args[i + 1]), int(args[i + 2]), args[i + 3]) for i in range(0, len(args), 4)]
    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(lambda j: generate(*j), jobs))
