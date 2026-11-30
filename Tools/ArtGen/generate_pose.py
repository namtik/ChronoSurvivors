"""PixelLab 이미지 편집으로 캐릭터 자세를 바꾸고, 그 그림으로 애니메이션을 만든다.

자세 편집: python generate_pose.py edit <이름> <원본 파일(source 기준)> <후보 수> "<설명>"
애니메이션: python generate_pose.py anim <이름> <첫 프레임 파일(결과 폴더 기준)> <프레임 수> "<동작 설명>" [loop]
  loop 를 붙이면 마지막 프레임을 첫 프레임과 같게 지정해 원래 자세로 돌아오게 함
결과: source/poses/<이름>/
"""
import os
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image

from generate_enemy import b64_png, save_all, wait
from generate_icons import request

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "source")
OUT = os.path.join(SOURCE, "poses")


def edit(name, src, index, description):
    im = Image.open(os.path.join(SOURCE, src)).convert("RGBA")
    started = request("POST", "/edit-images-v2", {
        "method": "edit_with_text",
        "edit_images": [{"image": b64_png(im), "width": im.width, "height": im.height}],
        "image_size": {"width": im.width, "height": im.height},
        "description": description, "no_background": True, "seed": 2000 + index,
    })
    job = wait(started["background_job_id"])
    if job.get("status") != "completed":
        print(name, index, "failed:", str(job)[:300])
        return
    print(name, "edit", index, "saved", save_all(os.path.join(OUT, name), f"base{index}", job))


def anim(name, first, frames, action, loop=False):
    im = Image.open(os.path.join(OUT, name, first)).convert("RGBA")
    body = {"first_frame": b64_png(im), "action": action, "frame_count": frames, "no_background": True}
    if loop:
        body["last_frame"] = b64_png(im)
    started = request("POST", "/animate-with-text-v3", body)
    job = wait(started["background_job_id"])
    if job.get("status") != "completed":
        print(name, action, "failed:", str(job)[:300])
        return
    tag = "".join(ch for ch in action.split(",")[0].lower() if ch.isalnum() or ch == " ").strip().replace(" ", "_")[:24]
    print(name, "anim", tag, "saved", save_all(os.path.join(OUT, name, "anim_" + tag), "frame", job))


if __name__ == "__main__":
    mode = sys.argv[1]
    if mode == "edit":
        name, src, count, desc = sys.argv[2], sys.argv[3], int(sys.argv[4]), sys.argv[5]
        with ThreadPoolExecutor(max_workers=4) as pool:
            list(pool.map(lambda i: edit(name, src, i, desc), range(count)))
    elif mode == "anim":
        anim(sys.argv[2], sys.argv[3], int(sys.argv[4]), sys.argv[5], len(sys.argv) > 6 and sys.argv[6] == "loop")
