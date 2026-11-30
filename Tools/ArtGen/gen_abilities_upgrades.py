"""
시간 능력 3종, 강화 에셋, 캐릭터 능력 연결, 번역 문구를 생성/갱신한다.
이미 있는 에셋은 guid 를 유지하고 내용만 다시 쓴다.

실행: python Tools/ArtGen/gen_abilities_upgrades.py   (프로젝트 루트에서)
"""
import os
import re
import uuid

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = lambda *p: os.path.join(ROOT, "Assets", *p)


def guid_of(path, kind="asset"):
    meta = path + ".meta"
    if not os.path.exists(meta):
        if kind == "script":
            body = f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n"
        elif kind == "folder":
            body = (f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n"
                    "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        else:
            body = (f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nNativeFormatImporter:\n  externalObjects: {{}}\n"
                    "  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        with open(meta, "w", encoding="utf-8", newline="\n") as f:
            f.write(body)
    return re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read()).group(1)


def header(script_guid, name, cls):
    return f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: Assembly-CSharp::{cls}
"""


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    guid_of(os.path.dirname(path), "folder")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    return guid_of(path)


ref = lambda g: f"{{fileID: 11400000, guid: {g}, type: 2}}" if g else "{fileID: 0}"
q = lambda s: "'" + s.replace("'", "''") + "'"
color = lambda r, g, b: f"{{r: {r}, g: {g}, b: {b}, a: 1}}"

# ---------------- 스크립트 meta ----------------
guid_of(A("Scripts", "Abilities"), "folder")
S = {n: guid_of(A("Scripts", "Abilities", n + ".cs"), "script")
     for n in ["TimeAbility", "TimeStopAbility", "DeadEyeAbility", "RewindAbility"]}
UPGRADE_SCRIPT = guid_of(A("Scripts", "Data", "UpgradeData.cs"), "script")

# ---------------- 시간 능력 ----------------
def ability(file, cls, name, desc, cost, duration, mode, tint, extra):
    body = header(S[cls], file, cls) + f"""  DisplayName: {q(name)}
  Description: {q(desc)}
  Cost: {cost}
  Duration: {duration}
  WatchMode: {mode}
  Tint: {tint}
""" + extra
    return write(A("Resources", "Abilities", file + ".asset"), body)

G_STOP = ability("TimeStop", "TimeStopAbility", "Time Stop", "Freeze every enemy.", 30, 3, 0, color(0.6, 0.8, 1),
                 "  ShatterBonusPerLevel: 0.4\n")
G_DEADEYE = ability("DeadEye", "DeadEyeAbility", "Dead Eye", "Slow enemies and hit harder.", 35, 4, 1, color(1, 0.85, 0.55),
                    "  SlowScale: 0.3\n  DamageBonus: 0.5\n  SlowScaleMultiplierPerLevel: 0.8\n  DamageBonusPerLevel: 0.25\n")
G_REWIND = ability("Rewind", "RewindAbility", "Rewind", "Return to where you were.", 40, 3, 2, color(0.6, 1, 1),
                   "  InvulnerableTime: 1\n  RewindAnimTime: 0.35\n  ShockwaveDamagePerLevel: 40\n  ShockwaveRadius: 2.6\n")

# ---------------- 캐릭터에 능력 연결 ----------------
for char, g in [("ChronoMage", G_STOP), ("GunslingerCat", G_DEADEYE), ("RapidMouse", G_REWIND)]:
    p = A("Resources", "Characters", char + ".asset")
    s = open(p, encoding="utf-8").read()
    s = re.sub(r"  TimeAbility: .*\n", "", s)
    s = s.rstrip("\n") + f"\n  TimeAbility: {ref(g)}\n"
    open(p, "w", encoding="utf-8", newline="\n").write(s)

# ---------------- 강화 ----------------
W_MAGE = guid_of(A("BaseWeapon.asset"))
W_CAT = guid_of(A("Resources", "Weapons", "Revolver.asset"))
W_MOUSE = guid_of(A("Resources", "Weapons", "SMG.asset"))

# (파일, 영어 이름, 영어 설명, 한국어 이름, 한국어 설명, 타입 번호, 값, 최대 레벨, 무기, 능력)
UPGRADES = [
    ("Upgrade_Regen", "Regeneration", "Recover 0.6 HP per second", "재생", "초당 체력 0.6 회복", 9, 0.6, 5, None, None),
    ("Upgrade_Armor", "Armor", "Damage taken -8%", "갑옷", "받는 피해 -8%", 10, 0.08, 5, None, None),
    ("Upgrade_Growth", "Growth", "EXP gain +15%", "성장", "경험치 획득 +15%", 11, 0.15, 5, None, None),
    ("Upgrade_TimeEfficiency", "Time Efficiency", "Time ability cost -10%", "시간 효율", "시간 능력 비용 -10%", 12, 0.1, 4, None, None),

    ("Upgrade_Mage_Rift", "Temporal Rift", "Bolts slow enemies for 0.8s", "시간 균열", "맞은 적이 0.8초 동안 느려진다", 17, 0.8, 5, W_MAGE, None),
    ("Upgrade_Mage_Burst", "Chrono Burst", "Every 5th bolt explodes.\\nInterval shortens per level.", "시간 폭발", "5번째 마법탄마다 폭발한다.\\n레벨마다 간격이 줄어든다.", 18, 0.25, 4, W_MAGE, None),
    ("Upgrade_Mage_Arcane", "Arcane Growth", "Bolt size +30%, damage +10%", "비전 확대", "마법탄 크기 +30%, 피해 +10%", 19, 0.3, 5, W_MAGE, None),

    ("Upgrade_Cat_Headshot", "Headshot", "Critical chance +12%\\n(crits deal double damage or more)", "헤드샷", "치명타 확률 +12%\\n(치명타는 2배 이상 피해)", 14, 0.12, 5, W_CAT, None),
    ("Upgrade_Cat_Fan", "Fan the Hammer", "Each shot fires 1 more follow-up shot", "연발 사격", "한 번 쏠 때 1발을 더 연사한다", 15, 1, 3, W_CAT, None),
    ("Upgrade_Cat_BigIron", "Big Iron", "Knock enemies back, damage +10%", "대구경", "맞은 적을 밀어내고, 피해 +10%", 16, 0.35, 5, W_CAT, None),

    ("Upgrade_Mouse_Pierce", "Piercing Rounds", "Bullets pierce 1 more enemy", "관통탄", "탄이 적 1명을 더 뚫고 지나간다", 13, 1, 4, W_MOUSE, None),
    ("Upgrade_Mouse_BulletHell", "Bullet Hell", "+2 bullets per shot, wider spread", "탄막", "한 번에 쏘는 탄 +2, 퍼짐 증가", 20, 2, 3, W_MOUSE, None),
    ("Upgrade_Mouse_LongBarrel", "Long Barrel", "Bullet speed and range +20%,\\nless spread", "긴 총열", "탄속과 사거리 +20%,\\n흔들림 감소", 21, 0.2, 4, W_MOUSE, None),

    ("Upgrade_Ability_Shatter", "Shatter", "Damage dealt during Time Stop +40%", "산산조각", "시간 정지 중 주는 피해 +40%", 22, 1, 4, None, G_STOP),
    ("Upgrade_Ability_Focus", "Focus", "Dead Eye damage +25%\\nand enemies slow down further", "집중", "데드아이 중 피해 +25%\\n적이 더 느려진다", 22, 1, 4, None, G_DEADEYE),
    ("Upgrade_Ability_Shockwave", "Time Shockwave", "Rewinding releases a shockwave\\n(40 damage per level)", "시간 충격파", "되감기 도착 지점에 충격파\\n(레벨당 피해 40)", 22, 1, 4, None, G_REWIND),
]

for f, en, en_d, ko, ko_d, t, v, mx, wpn, abl in UPGRADES:
    body = header(UPGRADE_SCRIPT, f, "UpgradeData") + f"""  DisplayName: {q(en)}
  Description: {q(en_d.replace(chr(92) + 'n', ' '))}
  Icon: {{fileID: 0}}
  Type: {t}
  Value: {v}
  MaxLevel: {mx}
  RequiredWeapon: {ref(wpn)}
  RequiredAbility: {ref(abl)}
"""
    write(A("Resources", "Upgrades", f + ".asset"), body)

# ---------------- 번역 문구 ----------------
ROWS = [
    ("ability.TimeStop.name", "Time Stop", "시간 정지"),
    ("ability.TimeStop.desc", "Freeze every enemy for 3s", "3초 동안 모든 적을 멈춘다"),
    ("ability.DeadEye.name", "Dead Eye", "데드아이"),
    ("ability.DeadEye.desc", "Slow enemies to 30% for 4s,\\nyour damage +50%", "4초간 적을 크게 늦추고\\n그동안 내 피해 +50%"),
    ("ability.Rewind.name", "Rewind", "되감기"),
    ("ability.Rewind.desc", "Return to your position and HP\\nfrom 3s ago", "3초 전 위치와 체력으로\\n되돌아간다"),
    ("select.ability", "Time Ability", "시간 능력"),
    ("hud.ability_ready", "Q  {0}", "Q  {0}"),
    ("hud.ability_left", "{0}  {1:0.0}s", "{0}  {1:0.0}초"),
    ("cat.unique", "Weapon Unique", "무기 전용"),
    ("cat.ability", "Ability", "능력 전용"),
    ("upgrade.Upgrade_ExtendedStop.name", "Extended Time", "시간 연장"),
    ("upgrade.Upgrade_ExtendedStop.desc", "Time ability duration +0.5s\\n(Rewind reaches further back)", "시간 능력 지속 +0.5초\\n(되감기는 더 먼 과거로)"),
]
for f, en, en_d, ko, ko_d, *_ in UPGRADES:
    ROWS.append((f"upgrade.{f}.name", en, ko))
    ROWS.append((f"upgrade.{f}.desc", en_d, ko_d))

loc = A("Resources", "Localization", "strings.txt")
lines = open(loc, encoding="utf-8").read().splitlines()
index = {l.split("\t")[0]: i for i, l in enumerate(lines) if "\t" in l}
for key, en, ko in ROWS:
    row = "\t".join((key, en, ko))
    if key in index:
        lines[index[key]] = row
    else:
        lines.append(row)
with open(loc, "w", encoding="utf-8", newline="\n") as fp:
    fp.write("\n".join(lines) + "\n")

print("abilities:", G_STOP, G_DEADEYE, G_REWIND)
print("upgrades:", len(UPGRADES), " strings total:", len(lines) - 1)
