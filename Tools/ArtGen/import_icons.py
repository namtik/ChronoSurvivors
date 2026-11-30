"""고른 아이콘 후보를 Assets/Art/Icons 로 가져오고 강화/무기 데이터의 Icon 에 연결한다."""
import os
import re

from PIL import Image

from generate_chrono_art import folder_meta, write_texture

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "source", "icons")
OUT = os.path.join(ROOT, "Assets", "Art", "Icons")
SINGLE_SPRITE_ID = 21300000

PICKS = {
    "Upgrade_OrbitBlades": 13, "Upgrade_Damage": 0, "Upgrade_FireRate": 5, "Upgrade_MultiShot": 3,
    "Upgrade_MoveSpeed": 14, "Upgrade_MaxHP": 4, "Upgrade_Magnet": 0, "Upgrade_ChronoFlow": 1,
    "Upgrade_ExtendedStop": 1, "Upgrade_Regen": 0, "Upgrade_Armor": 5, "Upgrade_Growth": 0,
    "Upgrade_TimeEfficiency": 1, "Upgrade_Mage_Rift": 5, "Upgrade_Mage_Burst": 11, "Upgrade_Mage_Arcane": 8,
    "Upgrade_Cat_Headshot": 12, "Upgrade_Cat_Fan": 0, "Upgrade_Cat_BigIron": 13, "Upgrade_Mouse_Pierce": 11,
    "Upgrade_Mouse_BulletHell": 0, "Upgrade_Mouse_LongBarrel": 3, "Upgrade_Ability_Shatter": 9,
    "Upgrade_Ability_Focus": 2, "Upgrade_Ability_Shockwave": 3,
    "Weapon_BaseWeapon": 10, "Weapon_Revolver": 8, "Weapon_SMG": 1,
}

DATA = {
    "Weapon_BaseWeapon": os.path.join(ROOT, "Assets", "BaseWeapon.asset"),
    "Weapon_Revolver": os.path.join(ROOT, "Assets", "Resources", "Weapons", "Revolver.asset"),
    "Weapon_SMG": os.path.join(ROOT, "Assets", "Resources", "Weapons", "SMG.asset"),
}


def data_path(key):
    return DATA.get(key) or os.path.join(ROOT, "Assets", "Resources", "Upgrades", key + ".asset")


def link_icon(asset, guid):
    ref = f"{{fileID: {SINGLE_SPRITE_ID}, guid: {guid}, type: 3}}"
    text = open(asset, encoding="utf-8").read()
    if re.search(r"^  Icon: .*$", text, re.M):
        text = re.sub(r"^  Icon: .*$", f"  Icon: {ref}", text, count=1, flags=re.M)
    else:
        text = text.rstrip("\n") + f"\n  Icon: {ref}\n"
    with open(asset, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def main():
    os.makedirs(OUT, exist_ok=True)
    folder_meta(OUT)
    for key, index in PICKS.items():
        image = Image.open(os.path.join(SRC, key, f"candidate_{index:02d}.png")).convert("RGBA")
        guid = write_texture(os.path.join(OUT, key + ".png"), image, None, ppu=image.width)
        link_icon(data_path(key), guid)
        print(key, index, guid)


if __name__ == "__main__":
    main()
