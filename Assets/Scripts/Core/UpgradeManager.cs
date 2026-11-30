using System.Collections.Generic;
using UnityEngine;

// 경험치, 레벨, 레벨업 강화 선택 관리
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Tooltip("비어 있으면 Resources/Upgrades 폴더의 UpgradeData를 모두 로드")]
    [SerializeField] private List<UpgradeData> _upgrades = new List<UpgradeData>();
    [SerializeField] private int _choiceCount = 3;

    public int Level { get; private set; } = 1;
    public int Exp { get; private set; }
    public int ExpToNext => 4 + Level * 3;

    private int _pendingLevelUps;
    private readonly Dictionary<UpgradeData, int> _levels = new Dictionary<UpgradeData, int>();
    private readonly List<UpgradeData> _choices = new List<UpgradeData>();

    public IReadOnlyList<UpgradeData> Choices => _choices;
    public IReadOnlyDictionary<UpgradeData, int> AcquiredUpgrades => _levels;
    public int ChoosingLevel => Level - _pendingLevelUps + 1;

    public const int RerollsPerRun = 2;
    public int RerollsLeft { get; private set; } = RerollsPerRun;
    public int RerollsMax { get; private set; } = RerollsPerRun;

    public void AddRerolls(int count)
    {
        RerollsMax += count;
        RerollsLeft += count;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (_upgrades.Count == 0)
            _upgrades.AddRange(Resources.LoadAll<UpgradeData>("Upgrades"));
    }

    public int GetLevel(UpgradeData upgrade) => _levels.TryGetValue(upgrade, out int lv) ? lv : 0;

    public void AddExp(int amount)
    {
        Exp += amount;
        while (Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            _pendingLevelUps++;
        }

        if (_pendingLevelUps > 0 && GameManager.IsPlaying)
            OpenLevelUp();
    }

    private void OpenLevelUp()
    {
        RollChoices();
        if (_choices.Count == 0)
        {
            _pendingLevelUps = 0;
            return;
        }
        GameManager.Instance.ChangeState(GameState.LevelUp);

        GameAssets assets = GameAssets.Instance;
        if (assets != null)
        {
            AudioManager.Play(assets.LevelUp, 0.7f, 0.2f, 0f);
            if (PlayerController.Instance != null)
                VfxManager.Spawn(assets.LevelUpRing, PlayerController.Instance.transform.position,
                    new Color(1f, 0.85f, 0.4f, 0.9f), 0.5f, 4f, 0.6f, 0f, unscaled: true, follow: PlayerController.Instance.transform);
            if (PlayerController.Instance != null)
                VfxManager.PlayBurst(assets.LevelUpBurst, PlayerController.Instance.transform.position);
        }
    }

    private void RollChoices()
    {
        _choices.Clear();
        PlayerController player = PlayerController.Instance;
        var pool = new List<UpgradeData>();
        foreach (UpgradeData u in _upgrades)
        {
            if (u != null && GetLevel(u) < u.MaxLevel && u.IsAvailableFor(player)) pool.Add(u);
        }

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        for (int i = 0; i < Mathf.Min(_choiceCount, pool.Count); i++)
            _choices.Add(pool[i]);
    }

    // 레벨업 선택지를 다시 뽑음 (판마다 횟수 제한)
    public bool Reroll()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.LevelUp || RerollsLeft <= 0) return false;
        RerollsLeft--;
        RollChoices();
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.UiClick, 0.6f, 0.05f);
        return true;
    }

    public UpgradeData Find(string assetName) => _upgrades.Find(u => u != null && u.name == assetName);
    public UpgradeData FindByType(UpgradeType type) => _upgrades.Find(u => u != null && u.Type == type);

    // 강화를 한 단계 올렸을 때 바뀌는 대표 수치 (화면 표시용)
    public bool DescribeChange(UpgradeData u, out string label, out string before, out string after)
    {
        int lv = GetLevel(u);
        float v = u.Value;
        label = Loc.T("upstat." + u.Type, "");
        string Pct(float x) => $"{x * 100f:0}%";
        string Plus(float x, string fmt) => "+" + x.ToString(fmt);

        switch (u.Type)
        {
            case UpgradeType.WeaponDamage:
            case UpgradeType.WeaponFireRate:
            case UpgradeType.MoveSpeed:
            case UpgradeType.TimeGaugeRegen:
            case UpgradeType.ExpGain:
            case UpgradeType.CritChance:
            case UpgradeType.BoltSize:
            case UpgradeType.LongBarrel:
                before = "+" + Pct(lv * v); after = "+" + Pct((lv + 1) * v); break;
            case UpgradeType.Armor:
            case UpgradeType.AbilityCost:
                before = "-" + Pct(lv * v); after = "-" + Pct((lv + 1) * v); break;
            case UpgradeType.ProjectileCount:
            case UpgradeType.Pierce:
            case UpgradeType.BurstShot:
            case UpgradeType.BulletHell:
                before = Plus(lv * v, "0"); after = Plus((lv + 1) * v, "0"); break;
            case UpgradeType.MaxHP:
                before = Plus(lv * v, "0"); after = Plus((lv + 1) * v, "0"); break;
            case UpgradeType.MagnetRange:
            case UpgradeType.Knockback:
                before = Plus(lv * v, "0.##"); after = Plus((lv + 1) * v, "0.##"); break;
            case UpgradeType.HpRegen:
                before = (lv * v).ToString("0.0"); after = ((lv + 1) * v).ToString("0.0"); break;
            case UpgradeType.TimeStopDuration:
            case UpgradeType.SlowOnHit:
                before = Loc.F("upstat.seconds", lv * v); after = Loc.F("upstat.seconds", (lv + 1) * v); break;
            case UpgradeType.OrbitWeapon:
                before = lv.ToString(); after = (lv + 1).ToString(); break;
            case UpgradeType.ExplodeEvery:
                before = lv == 0 ? Loc.T("upstat.none") : Loc.F("upstat.shots", Mathf.Max(2, 6 - lv));
                after = Loc.F("upstat.shots", Mathf.Max(2, 6 - (lv + 1)));
                break;
            case UpgradeType.AbilityPower:
                before = $"Lv.{lv}"; after = $"Lv.{lv + 1}"; break;
            default:
                before = after = "";
                return false;
        }
        return !string.IsNullOrEmpty(label);
    }

    public void Choose(int index)
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.LevelUp) return;
        if (index < 0 || index >= _choices.Count) return;

        Apply(_choices[index]);
        _pendingLevelUps--;

        if (_pendingLevelUps > 0)
        {
            RollChoices();
            if (_choices.Count > 0) return;
            _pendingLevelUps = 0;
        }

        _choices.Clear();
        GameManager.Instance.ChangeState(GameState.Playing);
    }

    private void Apply(UpgradeData u)
    {
        int level = GetLevel(u) + 1;
        _levels[u] = level;

        PlayerController player = PlayerController.Instance;
        Weapon weapon = player != null ? player.EquippedWeapon : null;
        TimeCoreSystem timeCore = TimeCoreSystem.Instance;

        switch (u.Type)
        {
            case UpgradeType.WeaponDamage:
                if (weapon != null) weapon.DamageMultiplier += u.Value;
                break;
            case UpgradeType.WeaponFireRate:
                if (weapon != null) weapon.FireRateMultiplier += u.Value;
                break;
            case UpgradeType.ProjectileCount:
                if (weapon != null) weapon.ExtraProjectiles += Mathf.RoundToInt(u.Value);
                break;
            case UpgradeType.MoveSpeed:
                if (player != null) player.MoveSpeedMultiplier += u.Value;
                break;
            case UpgradeType.MaxHP:
                if (player != null) player.IncreaseMaxHP(u.Value);
                break;
            case UpgradeType.MagnetRange:
                if (player != null) player.MagnetRadius += u.Value;
                break;
            case UpgradeType.TimeGaugeRegen:
                if (timeCore != null) timeCore.RegenMultiplier += u.Value;
                break;
            case UpgradeType.TimeStopDuration:
                if (timeCore != null) timeCore.DurationBonus += u.Value;
                break;
            case UpgradeType.OrbitWeapon:
                if (player != null)
                {
                    if (!player.TryGetComponent(out OrbitWeapon orbit))
                        orbit = player.gameObject.AddComponent<OrbitWeapon>();
                    orbit.Configure(level, u.Value, u.WorldSprite != null ? u.WorldSprite : u.Icon);
                }
                break;
            case UpgradeType.HpRegen:
                if (player != null) player.HpRegen += u.Value;
                break;
            case UpgradeType.Armor:
                if (player != null) player.DamageReduction += u.Value;
                break;
            case UpgradeType.ExpGain:
                if (player != null) player.ExpMultiplier += u.Value;
                break;
            case UpgradeType.AbilityCost:
                if (timeCore != null) timeCore.CostMultiplier = Mathf.Max(0.3f, timeCore.CostMultiplier - u.Value);
                break;

            case UpgradeType.Pierce:
                if (weapon != null) weapon.Pierce += Mathf.RoundToInt(u.Value);
                break;
            case UpgradeType.CritChance:
                if (weapon != null) { weapon.CritChance += u.Value; weapon.CritMultiplier = 2f + 0.25f * (level - 1); }
                break;
            case UpgradeType.BurstShot:
                if (weapon != null) weapon.BurstShots += Mathf.RoundToInt(u.Value);
                break;
            case UpgradeType.Knockback:
                if (weapon != null) { weapon.Knockback += u.Value; weapon.DamageMultiplier += 0.1f; }
                break;
            case UpgradeType.SlowOnHit:
                if (weapon != null) weapon.SlowOnHit += u.Value;
                break;
            case UpgradeType.ExplodeEvery:
                if (weapon != null) { weapon.ExplodeEvery = Mathf.Max(2, 6 - level); weapon.ExplosionRadius += u.Value; }
                break;
            case UpgradeType.BoltSize:
                if (weapon != null) { weapon.HitRadiusMultiplier += u.Value; weapon.DamageMultiplier += 0.1f; }
                break;
            case UpgradeType.BulletHell:
                if (weapon != null) { weapon.ExtraProjectiles += Mathf.RoundToInt(u.Value); weapon.SpreadMultiplier += 0.25f; }
                break;
            case UpgradeType.LongBarrel:
                if (weapon != null)
                {
                    weapon.SpeedMultiplier += u.Value;
                    weapon.LifetimeMultiplier += u.Value;
                    weapon.JitterMultiplier = Mathf.Max(0.2f, weapon.JitterMultiplier - 0.2f);
                }
                break;

            case UpgradeType.AbilityPower:
                if (timeCore != null) timeCore.AbilityPowerLevel = level;
                break;
        }

        Debug.Log($"Upgrade: {u.DisplayName} Lv.{level}");
    }

    public int DebugApplyAllAvailable()
    {
        int count = 0;
        PlayerController player = PlayerController.Instance;
        foreach (UpgradeData u in _upgrades)
        {
            if (u == null || !u.IsAvailableFor(player)) continue;
            while (GetLevel(u) < u.MaxLevel) { Apply(u); count++; }
        }
        return count;
    }

    public void ResetProgress()
    {
        Level = 1;
        Exp = 0;
        _pendingLevelUps = 0;
        _levels.Clear();
        _choices.Clear();
        RerollsLeft = RerollsPerRun;
        RerollsMax = RerollsPerRun;

        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            player.ResetModifiers();
            if (player.EquippedWeapon != null) player.EquippedWeapon.ResetModifiers();
            if (player.TryGetComponent(out OrbitWeapon orbit)) Destroy(orbit);
        }
        if (TimeCoreSystem.Instance != null) TimeCoreSystem.Instance.ResetModifiers();
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.LevelUp) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) Choose(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) Choose(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) Choose(2);
    }
}
