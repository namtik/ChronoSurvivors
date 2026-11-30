using System.Collections.Generic;
using UnityEngine;

// 키로 화면 문장을 조회하는 문장 표
public static class Loc
{
    private const string ResourcePath = "Localization/strings";

    private static Dictionary<string, string> _table;

    public static string T(string key) => T(key, key);

    public static string T(string key, string fallback)
    {
        EnsureLoaded();
        return _table.TryGetValue(key, out string text) && !string.IsNullOrEmpty(text) ? text : fallback;
    }

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    public static string Name(CharacterData c) => c == null ? "" : T($"character.{c.name}.name", c.DisplayName);
    public static string Desc(CharacterData c) => c == null ? "" : T($"character.{c.name}.desc", c.Description);
    public static string Name(WeaponData w) => w == null ? "" : T($"weapon.{w.name}.name", w.WeaponName);
    public static string Name(UpgradeData u) => u == null ? "" : T($"upgrade.{u.name}.name", u.DisplayName);
    public static string Desc(UpgradeData u) => u == null ? "" : T($"upgrade.{u.name}.desc", u.Description);
    public static string Name(TimeAbility a) => a == null ? "" : T($"ability.{a.name}.name", a.DisplayName);
    public static string Desc(TimeAbility a) => a == null ? "" : T($"ability.{a.name}.desc", a.Description);

    private static void EnsureLoaded()
    {
        if (_table != null) return;
        _table = new Dictionary<string, string>();

        TextAsset file = Resources.Load<TextAsset>(ResourcePath);
        if (file == null)
        {
            Debug.LogWarning("Loc: text table not found at Resources/" + ResourcePath);
            return;
        }

        foreach (string raw in file.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;

            string[] cols = line.Split('\t');
            if (cols.Length < 2) continue;
            _table[cols[0].Trim()] = cols[1].Replace("\\n", "\n").Trim();
        }
    }
}
