using System.Collections.Generic;
using UnityEngine;

// UI 공용 색과 문구 계산 (화면 스크립트들이 함께 사용)
public static class UIStyle
{
    public static readonly Color PanelText = new Color(0.95f, 0.9f, 0.78f);
    public static readonly Color SubText = new Color(0.68f, 0.74f, 0.86f);
    public static readonly Color Gold = new Color(1f, 0.83f, 0.45f);
    public static readonly Color Hp = new Color(0.86f, 0.27f, 0.27f);
    public static readonly Color Exp = new Color(0.32f, 0.8f, 1f);
    public static readonly Color Time = new Color(0.42f, 0.62f, 1f);
    public static readonly Color TimeActive = new Color(1f, 0.84f, 0.32f);
    public static readonly Color Boss = new Color(0.72f, 0.38f, 0.95f);
    public static readonly Color Crit = new Color(1f, 0.85f, 0.3f);
    public static readonly Color StatUp = new Color(0.45f, 0.95f, 0.5f);
    public static readonly Color Speed = new Color(0.4f, 0.75f, 0.45f);
    public static readonly Color Damage = new Color(0.9f, 0.55f, 0.25f);
    public static readonly Color Rate = new Color(0.85f, 0.75f, 0.3f);
    public static readonly Color DiscFill = new Color(0.07f, 0.08f, 0.14f, 1f);

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    public static string Tint(string text, Color c) => $"<color=#{Hex(c)}>{text}</color>";
    public static string OnOff(bool value) => Loc.T(value ? "common.on" : "common.off");
    public static string Clock(float seconds) { int s = Mathf.FloorToInt(seconds); return $"{s / 60:00}:{s % 60:00}"; }

    public static float ShotsPerSecond(WeaponData w) => 1f / Mathf.Max(0.02f, w.FireRate) * Mathf.Max(1, w.ProjectilesPerShot);

    public static Color AccentOf(CharacterData c) => c != null && c.TimeAbility != null ? c.TimeAbility.Tint : Gold;

    public static void Click()
    {
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.UiClick, 0.5f, 0.05f, 0f);
    }

    public static void Category(UpgradeData u, out string key, out Color color)
    {
        if (u.RequiredWeapon != null) { key = "cat.unique"; color = new Color(0.66f, 0.45f, 0.95f); return; }
        if (u.RequiredAbility != null) { key = "cat.ability"; color = u.RequiredAbility.Tint; return; }

        switch (u.Type)
        {
            case UpgradeType.WeaponDamage:
            case UpgradeType.WeaponFireRate:
            case UpgradeType.ProjectileCount:
                key = "cat.weapon"; color = new Color(0.86f, 0.36f, 0.3f); break;
            case UpgradeType.MoveSpeed:
            case UpgradeType.MaxHP:
            case UpgradeType.MagnetRange:
            case UpgradeType.HpRegen:
            case UpgradeType.Armor:
            case UpgradeType.ExpGain:
                key = "cat.survival"; color = new Color(0.36f, 0.7f, 0.42f); break;
            case UpgradeType.TimeGaugeRegen:
            case UpgradeType.TimeStopDuration:
            case UpgradeType.AbilityCost:
                key = "cat.time"; color = new Color(0.36f, 0.58f, 0.95f); break;
            default:
                key = "cat.newweapon"; color = new Color(0.95f, 0.74f, 0.28f); break;
        }
    }

    public static string MetaValue(MetaUpgradeDef def, int level)
    {
        float v = def.PerLevel * level;
        switch (def.Stat)
        {
            case MetaStat.MaxHP: return $"+{v:0}";
            case MetaStat.Magnet: return $"+{v:0.0}";
            case MetaStat.Reroll: return $"+{v:0}";
            case MetaStat.Armor: return $"-{v * 100f:0}%";
            default: return $"+{v * 100f:0}%";
        }
    }

    public static string AchievementText(AchievementDef a)
    {
        int target = a.Goal == AchievementGoal.SurviveSeconds ? a.Target / 60 : a.Target;
        return Loc.F("ach." + a.Goal, target);
    }

    public static CharacterData FindCharacter(string id)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return null;
        foreach (CharacterData c in gm.Characters) if (c != null && c.name == id) return c;
        return null;
    }

    public static int IndexOf(IReadOnlyList<CharacterData> list, CharacterData c)
    {
        for (int i = 0; i < list.Count; i++) if (list[i] == c) return i;
        return -1;
    }

    // 장착 무기 아이콘 + 얻은 강화 아이콘과 레벨 (HUD, 레벨업 화면 공용)
    public static List<(Sprite icon, string level)> OwnedIcons()
    {
        var list = new List<(Sprite, string)>();
        PlayerController player = PlayerController.Instance;
        WeaponData weapon = player != null && player.EquippedWeapon != null ? player.EquippedWeapon.Data : null;
        if (weapon != null && weapon.Icon != null) list.Add((weapon.Icon, null));
        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades != null)
            foreach (KeyValuePair<UpgradeData, int> pair in upgrades.AcquiredUpgrades) list.Add((pair.Key.Icon, pair.Value.ToString()));
        return list;
    }
}
