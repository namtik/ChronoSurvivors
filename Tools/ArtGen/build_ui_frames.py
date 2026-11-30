"""고른 PixelLab UI 후보를 9-slice 텍스처로 조립해 Assets/Art/UI 로 가져온다.

모서리(corner)는 원본 그대로, 변과 가운데는 장식 없는 한 줄(sample)을 이어 붙여
어떤 크기로 늘려도 장식이 늘어나지 않게 만든다. 결과는 SCALE 배로 키워 저장한다.
"""
import os

from PIL import Image, ImageEnhance

from generate_chrono_art import folder_meta, write_texture

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "source", "ui")
OUT = os.path.join(ROOT, "Assets", "Art", "UI")
SCALE = 3
MIDDLE = 2  # 변과 가운데에 남길 픽셀 수

# 이름: (후보 파일, 모서리 크기, 변 샘플 x, 변 샘플 y)  좌표는 투명 여백을 잘라낸 뒤 기준
FRAMES = {
    "ChronoPanel": ("panel/candidate_00.png", 13, 15, 26),
    "ChronoCard": ("panel/candidate_07.png", 21, 26, 33),
    "ChronoButton": ("button/candidate_00.png", 7, 27, 12),
}


def nine_slice(image, corner, sx, sy):
    image = image.crop(image.getbbox())
    w, h = image.size

    row = Image.new("RGBA", (corner * 2 + MIDDLE, h))
    row.paste(image.crop((0, 0, corner, h)), (0, 0))
    for i in range(MIDDLE):
        row.paste(image.crop((sx, 0, sx + 1, h)), (corner + i, 0))
    row.paste(image.crop((w - corner, 0, w, h)), (corner + MIDDLE, 0))

    out = Image.new("RGBA", (row.width, corner * 2 + MIDDLE))
    out.paste(row.crop((0, 0, row.width, corner)), (0, 0))
    for i in range(MIDDLE):
        out.paste(row.crop((0, sy, row.width, sy + 1)), (0, corner + i))
    out.paste(row.crop((0, h - corner, row.width, h)), (0, corner + MIDDLE))
    return out


def tone(image, brightness):
    rgb = ImageEnhance.Brightness(image.convert("RGB")).enhance(brightness)
    result = rgb.convert("RGBA")
    result.putalpha(image.getchannel("A"))
    return result


def save(name, image):
    big = image.resize((image.width * SCALE, image.height * SCALE), Image.NEAREST)
    guid = write_texture(os.path.join(OUT, name + ".png"), big, None, ppu=100)
    print(f"{name}: {big.size} guid={guid}")
    return guid


def main():
    os.makedirs(OUT, exist_ok=True)
    folder_meta(OUT)
    built = {}
    for name, (file, corner, sx, sy) in FRAMES.items():
        built[name] = nine_slice(Image.open(os.path.join(SRC, file)).convert("RGBA"), corner, sx, sy)
        print(f"{name}: border {corner * SCALE}px")

    save("ChronoPanel", built["ChronoPanel"])
    save("ChronoInlay", tone(built["ChronoPanel"], 0.7))
    save("ChronoCard", built["ChronoCard"])
    save("ChronoCardHover", tone(built["ChronoCard"], 1.25))
    save("ChronoButton", built["ChronoButton"])
    save("ChronoButtonHover", tone(built["ChronoButton"], 1.2))
    save("ChronoButtonPressed", tone(built["ChronoButton"], 0.72))


if __name__ == "__main__":
    main()
