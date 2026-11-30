"""PixelLab 으로 적 캐릭터의 기본 그림과 애니메이션을 만든다.

기본 그림: python generate_enemy.py base <이름> <후보 수> "<설명>"
애니메이션: python generate_enemy.py anim <이름> <기본 그림 파일> <프레임 수> "<동작 설명>"
결과: source/enemies/<이름>/
"""
import base64
import io
import os
import sys
import time
from concurrent.futures import ThreadPoolExecutor

from PIL import Image

from generate_icons import find_images, request

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "source")
OUT = os.path.join(SOURCE, "enemies")
STYLE_FILES = ["clockwork_ghoul_256.png", "pocket_watch_256.png", "time_crystal_256.png"]
STYLE_DESCRIPTION = "chunky pixel art game enemy, dark outline, brass and dark wood with cyan time-magic glow, clockwork horror theme"


def b64_png(image):
    buf = io.BytesIO()
    image.save(buf, "PNG")
    return {"type": "base64", "base64": base64.b64encode(buf.getvalue()).decode(), "format": "png"}


def wait(job_id):
    while True:
        time.sleep(5)
        job = request("GET", f"/background-jobs/{job_id}")
        if job.get("status") in ("completed", "failed"):
            return job


def save_all(folder, prefix, job):
    os.makedirs(folder, exist_ok=True)
    images = find_images(job.get("last_response"))
    for i, b64 in enumerate(images):
        Image.open(io.BytesIO(base64.b64decode(b64))).convert("RGBA").save(os.path.join(folder, f"{prefix}_{i:02d}.png"))
    return len(images)


def base(name, index, description):
    styles = []
    for f in STYLE_FILES:
        im = Image.open(os.path.join(SOURCE, f)).convert("RGBA")
        styles.append({"image": b64_png(im), "width": im.width, "height": im.height})
    started = request("POST", "/generate-with-style-v2", {
        "style_images": styles, "description": description,
        "style_description": STYLE_DESCRIPTION, "no_background": True, "seed": 1000 + index,
    })
    job = wait(started["background_job_id"])
    if job.get("status") != "completed":
        print(name, index, "failed:", str(job)[:300])
        return
    n = save_all(os.path.join(OUT, name), f"base{index}", job)
    print(name, "base", index, "saved", n)


def anim(name, base_file, frames, action):
    first = Image.open(os.path.join(OUT, name, base_file)).convert("RGBA")
    started = request("POST", "/animate-with-text-v3", {
        "first_frame": b64_png(first), "action": action, "frame_count": frames, "no_background": True,
    })
    job = wait(started["background_job_id"])
    if job.get("status") != "completed":
        print(name, action, "failed:", str(job)[:300])
        return
    tag = "".join(ch for ch in action.split(",")[0].lower() if ch.isalnum() or ch == " ").strip().replace(" ", "_")[:24]
    n = save_all(os.path.join(OUT, name, "anim_" + tag), "frame", job)
    print(name, "anim", tag, "saved", n)


if __name__ == "__main__":
    mode = sys.argv[1]
    if mode == "base":
        name, count, desc = sys.argv[2], int(sys.argv[3]), sys.argv[4]
        with ThreadPoolExecutor(max_workers=4) as pool:
            list(pool.map(lambda i: base(name, i, desc), range(count)))
    elif mode == "anim":
        anim(sys.argv[2], sys.argv[3], int(sys.argv[4]), sys.argv[5])
