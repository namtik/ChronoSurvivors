using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 영구 강화로 올리는 능력치 종류
public enum MetaStat { MaxHP, Damage, MoveSpeed, ExpGain, Magnet, GaugeRegen, Armor, Reroll }

// 영구 강화 한 종류의 정의 (단계당 효과와 가격)
public readonly struct MetaUpgradeDef
{
    public readonly MetaStat Stat;
    public readonly UpgradeType IconFrom; // 아이콘을 빌려올 레벨업 강화 종류
    public readonly float PerLevel;
    public readonly int MaxLevel;
    public readonly int BaseCost;

    public MetaUpgradeDef(MetaStat stat, UpgradeType iconFrom, float perLevel, int maxLevel, int baseCost)
    {
        Stat = stat; IconFrom = iconFrom; PerLevel = perLevel; MaxLevel = maxLevel; BaseCost = baseCost;
    }

    public int CostFor(int level) => BaseCost * (level + 1);
}

// 업적 조건 종류
public enum AchievementGoal { SurviveSeconds, BossKills, KillsInRun }

// 조건을 달성하면 캐릭터를 해금하는 업적
public readonly struct AchievementDef
{
    public readonly string Id;
    public readonly AchievementGoal Goal;
    public readonly int Target;
    public readonly string UnlockCharacter;

    public AchievementDef(string id, AchievementGoal goal, int target, string unlockCharacter)
    {
        Id = id; Goal = goal; Target = target; UnlockCharacter = unlockCharacter;
    }
}

// 캐릭터별 최고 기록
[Serializable]
public class CharacterRecord
{
    public string Id;
    public float BestTime;
    public int BestKills;
    public int BestLevel;
    public int Runs;
    public int Wins;
}

[Serializable]
public class MetaLevel
{
    public string Key;
    public int Level;
}

// 저장 파일 내용
[Serializable]
public class SaveData
{
    public int Version = 3;
    public int Shards;
    public int TotalShards;
    public List<MetaLevel> Upgrades = new List<MetaLevel>();
    public List<string> Achievements = new List<string>();
    public List<CharacterRecord> Records = new List<CharacterRecord>();
}

// 한 판이 끝났을 때의 보상, 신기록, 새로 달성한 업적 (결과 화면 표시용)
public struct RunResult
{
    public int Shards;
    public bool NewBestTime;
    public bool NewBestKills;
    public bool NewBestLevel;
    public List<AchievementDef> NewAchievements;
}

// 크로노 조각으로 사는 영구 강화, 업적으로 여는 캐릭터, 캐릭터 기록을 JSON 파일로 저장
public static class MetaProgress
{
    public static readonly MetaUpgradeDef[] Upgrades =
    {
        new MetaUpgradeDef(MetaStat.MaxHP, UpgradeType.MaxHP, 10f, 5, 30),
        new MetaUpgradeDef(MetaStat.Damage, UpgradeType.WeaponDamage, 0.05f, 5, 40),
        new MetaUpgradeDef(MetaStat.MoveSpeed, UpgradeType.MoveSpeed, 0.03f, 5, 30),
        new MetaUpgradeDef(MetaStat.ExpGain, UpgradeType.ExpGain, 0.05f, 5, 35),
        new MetaUpgradeDef(MetaStat.Magnet, UpgradeType.MagnetRange, 0.3f, 3, 25),
        new MetaUpgradeDef(MetaStat.GaugeRegen, UpgradeType.TimeGaugeRegen, 0.05f, 5, 35),
        new MetaUpgradeDef(MetaStat.Armor, UpgradeType.Armor, 0.03f, 5, 45),
        new MetaUpgradeDef(MetaStat.Reroll, UpgradeType.ExpGain, 1f, 2, 80),
    };

    public static readonly AchievementDef[] Achievements =
    {
        new AchievementDef("survive_5min", AchievementGoal.SurviveSeconds, 300, "GunslingerCat"),
        new AchievementDef("first_boss", AchievementGoal.BossKills, 1, "RapidMouse"),
    };

    private const string FileName = "save.json";
    private static SaveData _data;

    public static RunResult LastResult { get; private set; }

    // 실행 인자 -savefile 경로가 있으면 그 파일을 사용. 자동 테스트와 벤치마크는 임시 파일을 사용해 실제 저장을 건드리지 않음
    public static string SavePath
    {
        get
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-savefile");
            if (i >= 0 && i + 1 < args.Length) return args[i + 1];
            if (SmokeTest.Requested || Benchmark.Requested) return Path.Combine(Application.temporaryCachePath, "save_test.json");
            return Path.Combine(Application.persistentDataPath, FileName);
        }
    }

    public static SaveData Data
    {
        get
        {
            if (_data == null) Load();
            return _data;
        }
    }

    public static int Shards => Data.Shards;

    public static void Load()
    {
        _data = null;
        try
        {
            if (File.Exists(SavePath)) _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Meta] save load failed: {e.Message}");
        }
        if (_data == null) _data = new SaveData();
        if (_data.Upgrades == null) _data.Upgrades = new List<MetaLevel>();
        if (_data.Achievements == null) _data.Achievements = new List<string>();
        if (_data.Records == null) _data.Records = new List<CharacterRecord>();
    }

    public static void Save()
    {
        try
        {
            string path = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(Data, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Meta] save failed: {e.Message}");
        }
    }

    // 테스트용: 저장 내용을 비움
    public static void ResetAll()
    {
        _data = new SaveData();
        Save();
    }

    // 테스트용: 모든 업적 달성
    public static void CompleteAllAchievements()
    {
        foreach (AchievementDef a in Achievements)
            if (!Data.Achievements.Contains(a.Id)) Data.Achievements.Add(a.Id);
        Save();
    }

    // ---- 영구 강화 ----

    public static int GetLevel(MetaStat stat)
    {
        string key = stat.ToString();
        foreach (MetaLevel m in Data.Upgrades) if (m.Key == key) return m.Level;
        return 0;
    }

    public static float Total(MetaStat stat) => GetLevel(stat) * Def(stat).PerLevel;

    public static MetaUpgradeDef Def(MetaStat stat)
    {
        foreach (MetaUpgradeDef d in Upgrades) if (d.Stat == stat) return d;
        return default;
    }

    public static bool CanBuy(MetaUpgradeDef def, out int cost)
    {
        int level = GetLevel(def.Stat);
        cost = def.CostFor(level);
        return level < def.MaxLevel && Data.Shards >= cost;
    }

    public static bool Buy(MetaUpgradeDef def)
    {
        if (!CanBuy(def, out int cost)) return false;
        Data.Shards -= cost;
        string key = def.Stat.ToString();
        MetaLevel entry = Data.Upgrades.Find(m => m.Key == key);
        if (entry == null) Data.Upgrades.Add(entry = new MetaLevel { Key = key });
        entry.Level++;
        Save();
        return true;
    }

    // 지금까지 산 영구 강화에 쓴 조각 합계
    public static int SpentShards()
    {
        int spent = 0;
        foreach (MetaUpgradeDef d in Upgrades)
            for (int lv = 0; lv < GetLevel(d.Stat); lv++) spent += d.CostFor(lv);
        return spent;
    }

    // 산 영구 강화를 모두 되돌리고 조각을 돌려받음
    public static int RefundAll()
    {
        int refund = SpentShards();
        Data.Upgrades.Clear();
        Data.Shards += refund;
        Save();
        return refund;
    }

    public static void AddShards(int amount)
    {
        Data.Shards += amount;
        Data.TotalShards += amount;
        Save();
    }

    // 판 시작 시 영구 강화를 플레이어, 무기, 시간 능력에 적용
    public static void ApplyToRun()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            float hp = Total(MetaStat.MaxHP);
            if (hp > 0f) player.IncreaseMaxHP(hp);
            player.MoveSpeedMultiplier += Total(MetaStat.MoveSpeed);
            player.ExpMultiplier += Total(MetaStat.ExpGain);
            player.MagnetRadius += Total(MetaStat.Magnet);
            player.DamageReduction += Total(MetaStat.Armor);
            if (player.EquippedWeapon != null) player.EquippedWeapon.DamageMultiplier += Total(MetaStat.Damage);
        }
        if (TimeCoreSystem.Instance != null) TimeCoreSystem.Instance.RegenMultiplier += Total(MetaStat.GaugeRegen);
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.AddRerolls(Mathf.RoundToInt(Total(MetaStat.Reroll)));
    }

    // ---- 업적과 캐릭터 해금 ----

    public static bool IsAchieved(AchievementDef a) => Data.Achievements.Contains(a.Id);

    public static bool TryGetLock(CharacterData c, out AchievementDef lockedBy)
    {
        foreach (AchievementDef a in Achievements)
        {
            if (c == null || a.UnlockCharacter != c.name) continue;
            lockedBy = a;
            return !IsAchieved(a);
        }
        lockedBy = default;
        return false;
    }

    // 업적으로 잠긴 캐릭터가 아니면 처음부터 사용 가능
    public static bool IsUnlocked(CharacterData c) => c != null && !TryGetLock(c, out _);

    private static bool Meets(AchievementDef a, float seconds, int kills, int bosses)
    {
        switch (a.Goal)
        {
            case AchievementGoal.SurviveSeconds: return seconds >= a.Target;
            case AchievementGoal.BossKills: return bosses >= a.Target;
            case AchievementGoal.KillsInRun: return kills >= a.Target;
            default: return false;
        }
    }

    // ---- 기록 ----

    public static CharacterRecord RecordOf(CharacterData c)
    {
        if (c == null) return null;
        return Data.Records.Find(r => r.Id == c.name);
    }

    // 판 결과로 받는 조각 수
    public static int RewardFor(float seconds, int kills, int bosses, bool victory)
    {
        return Mathf.FloorToInt(seconds / 6f + kills * 0.2f + bosses * 40f + (victory ? 100f : 0f));
    }

    // 판이 끝났을 때 보상 지급, 기록 갱신, 업적 확인
    public static RunResult RecordRun(CharacterData c, float seconds, int kills, int level, int bosses, bool victory)
    {
        var result = new RunResult { Shards = RewardFor(seconds, kills, bosses, victory), NewAchievements = new List<AchievementDef>() };
        if (c != null)
        {
            CharacterRecord r = RecordOf(c);
            if (r == null) Data.Records.Add(r = new CharacterRecord { Id = c.name });
            result.NewBestTime = r.Runs > 0 && seconds > r.BestTime;
            result.NewBestKills = r.Runs > 0 && kills > r.BestKills;
            result.NewBestLevel = r.Runs > 0 && level > r.BestLevel;
            r.BestTime = Mathf.Max(r.BestTime, seconds);
            r.BestKills = Mathf.Max(r.BestKills, kills);
            r.BestLevel = Mathf.Max(r.BestLevel, level);
            r.Runs++;
            if (victory) r.Wins++;
        }
        foreach (AchievementDef a in Achievements)
        {
            if (IsAchieved(a) || !Meets(a, seconds, kills, bosses)) continue;
            Data.Achievements.Add(a.Id);
            result.NewAchievements.Add(a);
            Debug.Log($"[Meta] achievement {a.Id} unlocks {a.UnlockCharacter}");
        }
        Data.Shards += result.Shards;
        Data.TotalShards += result.Shards;
        Save();
        LastResult = result;
        Debug.Log($"[Meta] run recorded shards=+{result.Shards} total={Data.Shards}");
        return result;
    }
}
