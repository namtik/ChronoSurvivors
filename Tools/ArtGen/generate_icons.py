"""PixelLab 스타일 참조 생성으로 강화 아이콘 후보를 만든다.

사용: python generate_icons.py <아이콘키> "<설명>" [...]  또는  python generate_icons.py --list <탭 구분 목록 파일>
API 토큰은 환경 변수 PIXELLAB_API_KEY 에서 읽는다.
결과: source/icons/<아이콘키>/candidate_XX.png 와 한눈에 보는 sheet.png
"""
import base64
import io
import json
import os
import sys
import time
import urllib.request

from PIL import Image, ImageDraw

API = "https://api.pixellab.ai/v2"
HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "source")
OUT = os.path.join(SOURCE, "icons")
ICON_SIZE = 64
STYLE_FILES = ["time_crystal_256.png", "pocket_watch_256.png", "clock_blade_256.png", "revolver_256.png"]
STYLE_DESCRIPTION = ("chunky pixel art game item icon, dark outline, warm brass and deep navy palette with cyan time-magic glow, "
                     "single centered object, clockwork and time theme")


def request(method, path, body=None):
    token = os.environ.get("PIXELLAB_API_KEY")
    if not token:
        sys.exit("PIXELLAB_API_KEY is not set")
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(API + path, data=data, method=method,
                                 headers={"Authorization": "Bearer " + token, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return json.loads(r.read().decode())


def style_image(name):
    im = Image.open(os.path.join(SOURCE, name)).convert("RGBA").resize((ICON_SIZE, ICON_SIZE), Image.NEAREST)
    buf = io.BytesIO()
    im.save(buf, "PNG")
    return {"image": {"type": "base64", "base64": base64.b64encode(buf.getvalue()).decode(), "format": "png"},
            "width": ICON_SIZE, "height": ICON_SIZE}


def find_images(node):
    if isinstance(node, dict):
        if node.get("type") == "base64" and "base64" in node:
            return [node["base64"]]
        found = []
        for v in node.values():
            found += find_images(v)
        return found
    if isinstance(node, list):
        found = []
        for v in node:
            found += find_images(v)
        return found
    return []


def generate(key, description):
    body = {"style_images": [style_image(f) for f in STYLE_FILES], "description": description,
            "style_description": STYLE_DESCRIPTION, "no_background": True}
    started = request("POST", "/generate-with-style-v2", body)
    print(key, "usage:", started.get("usage"), "job:", started.get("background_job_id"))
    job_id = started["background_job_id"]

    while True:
        time.sleep(6)
        job = request("GET", f"/background-jobs/{job_id}")
        if job.get("status") == "completed":
            break
        if job.get("status") == "failed":
            print(key, "failed:", json.dumps(job)[:500])
            return

    images = find_images(job.get("last_response"))
    if not images:
        print(key, "no images, response keys:", list((job.get("last_response") or {}).keys()))
        return

    folder = os.path.join(OUT, key)
    os.makedirs(folder, exist_ok=True)
    tiles = []
    seen = set()
    for b64 in images:
        im = Image.open(io.BytesIO(base64.b64decode(b64))).convert("RGBA")
        if im.tobytes() in seen:
            continue
        seen.add(im.tobytes())
        im.save(os.path.join(folder, f"candidate_{len(tiles):02d}.png"))
        tiles.append(im)

    cell = 4 * ICON_SIZE
    cols = 4
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (40, 40, 52, 255))
    draw = ImageDraw.Draw(sheet)
    for i, im in enumerate(tiles):
        big = im.resize((im.width * 3, im.height * 3), Image.NEAREST)
        x, y = (i % cols) * cell, (i // cols) * cell
        sheet.alpha_composite(big, (x + (cell - big.width) // 2, y + (cell - big.height) // 2))
        draw.text((x + 6, y + 4), f"{i:02d}", fill=(255, 220, 90, 255))
    sheet.save(os.path.join(folder, "sheet.png"))
    print(key, "saved", len(tiles), "candidates ->", folder)


if __name__ == "__main__":
    from concurrent.futures import ThreadPoolExecutor

    args = sys.argv[1:]
    if len(args) == 2 and args[0] == "--list":
        jobs = [line.split("\t", 1) for line in open(args[1], encoding="utf-8").read().splitlines() if "\t" in line]
    else:
        jobs = list(zip(args[0::2], args[1::2]))

    def run(job):
        try:
            generate(job[0].strip(), job[1].strip())
        except Exception as e:
            print(job[0], "error:", e)

    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(run, jobs))
