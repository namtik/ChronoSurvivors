using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 오버와 승리 결과 화면 (기록, 피해 기록, 빌드)
public class ResultsView : MonoBehaviour
{
    [SerializeField] private TMP_Text _unlocked;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _characterName;
    [SerializeField] private TMP_Text _survived;
    [SerializeField] private TMP_Text _level;
    [SerializeField] private TMP_Text _kills;
    [SerializeField] private TMP_Text _bosses;
    [SerializeField] private GameObject _bestTime;
    [SerializeField] private GameObject _bestLevel;
    [SerializeField] private GameObject _bestKills;
    [SerializeField] private TMP_Text _reward;
    [SerializeField] private Button _retry;
    [SerializeField] private Button _menu;
    [SerializeField] private Button _quit;
    [SerializeField] private DamageRowView _damageTemplate;
    [SerializeField] private GameObject _damageEmpty;
    [SerializeField] private GameObject _totalRow;
    [SerializeField] private TMP_Text _total;

    private UIPool<DamageRowView> _rows;

    private void Awake()
    {
        _rows = new UIPool<DamageRowView>(_damageTemplate);
        _retry.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.StartGame(); });
        _menu.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.ReturnToTitle(); });
        _quit.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.QuitGame(); });
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        RunResult result = MetaProgress.LastResult;

        List<AchievementDef> unlocks = result.NewAchievements;
        _unlocked.gameObject.SetActive(unlocks != null && unlocks.Count > 0);
        if (unlocks != null && unlocks.Count > 0)
        {
            var names = new List<string>();
            foreach (AchievementDef a in unlocks) names.Add(Loc.Name(UIStyle.FindCharacter(a.UnlockCharacter)));
            _unlocked.text = Loc.F("over.unlocked", string.Join(", ", names));
        }

        _title.text = Loc.T(gm.CurrentState == GameState.Victory ? "over.victory" : "over.title");
        CharacterData c = gm.SelectedCharacter;
        _portrait.sprite = c != null && c.IdleFrames != null && c.IdleFrames.Length > 0 ? c.IdleFrames[0] : null;
        _characterName.text = Loc.Name(c);
        _survived.text = UIStyle.Clock(gm.ElapsedTime);
        _level.text = (UpgradeManager.Instance != null ? UpgradeManager.Instance.Level : 1).ToString();
        _kills.text = gm.Kills.ToString();
        _bosses.text = gm.BossKills.ToString();
        _bestTime.SetActive(result.NewBestTime);
        _bestLevel.SetActive(result.NewBestLevel);
        _bestKills.SetActive(result.NewBestKills);
        _reward.text = $"+{result.Shards}";

        DrawDamage();
    }

    private void DrawDamage()
    {
        var rows = new List<(Sprite icon, string name, float value)>();
        UpgradeManager upgrades = UpgradeManager.Instance;
        PlayerController player = PlayerController.Instance;
        WeaponData weapon = player != null && player.EquippedWeapon != null ? player.EquippedWeapon.Data : null;
        Add(rows, weapon != null ? weapon.Icon : null, weapon != null ? Loc.Name(weapon) : "", DamageSource.Weapon);
        AddUpgrade(rows, upgrades, "Upgrade_OrbitBlades", DamageSource.OrbitBlades);
        AddUpgrade(rows, upgrades, "Upgrade_Mage_Burst", DamageSource.Explosion);
        AddUpgrade(rows, upgrades, "Upgrade_Ability_Shockwave", DamageSource.Shockwave);
        rows.Sort((p, q) => q.value.CompareTo(p.value));

        _damageEmpty.SetActive(rows.Count == 0);
        _totalRow.SetActive(rows.Count > 0);
        IReadOnlyList<DamageRowView> views = _rows.Show(rows.Count);
        float total = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            total += rows[i].value;
            views[i].Set(rows[i].icon, rows[i].name, rows[i].value, rows[0].value);
        }
        _total.text = total.ToString("N0");
        _totalRow.transform.SetAsLastSibling();
    }

    private static void Add(List<(Sprite, string, float)> rows, Sprite icon, string name, DamageSource source)
    {
        float v = DamageStats.Get(source);
        if (v >= 1f) rows.Add((icon, name, v));
    }

    private static void AddUpgrade(List<(Sprite, string, float)> rows, UpgradeManager upgrades, string assetName, DamageSource source)
    {
        UpgradeData u = upgrades != null ? upgrades.Find(assetName) : null;
        Add(rows, u != null ? u.Icon : null, u != null ? Loc.Name(u) : assetName, source);
    }
}
