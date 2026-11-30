using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 영구 강화 카드 한 장
public class MetaCardView : MonoBehaviour
{
    [SerializeField] private UIMedallion _medal;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private UIPips _pips;
    [SerializeField] private TMP_Text _statLabel;
    [SerializeField] private TMP_Text _statLine;
    [SerializeField] private Button _buy;
    [SerializeField] private TMP_Text _buyLabel;

    private MetaUpgradeDef _def;

    private void Awake()
    {
        _buy.onClick.AddListener(() =>
        {
            UIStyle.Click();
            if (MetaProgress.Buy(_def) && GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.LevelUp, 0.6f, 0.1f);
        });
    }

    public void Set(MetaUpgradeDef def)
    {
        _def = def;
        int level = MetaProgress.GetLevel(def.Stat);
        bool maxed = level >= def.MaxLevel;
        bool canBuy = MetaProgress.CanBuy(def, out int cost);
        Color accent = maxed ? new Color(1f, 0.8f, 0.35f) : new Color(0.45f, 0.75f, 1f);

        UpgradeData icon = def.Stat == MetaStat.Reroll || UpgradeManager.Instance == null ? null : UpgradeManager.Instance.FindByType(def.IconFrom);
        _medal.Set(icon != null ? icon.Icon : null, accent, def.Stat == MetaStat.Reroll ? "R" : null);
        _name.text = Loc.T("meta." + def.Stat);
        _pips.Set(level, level, def.MaxLevel, accent);
        _statLabel.text = Loc.T("metastat." + def.Stat);
        string now = UIStyle.MetaValue(def, level);
        _statLine.text = maxed ? now : $"{now}  >  {UIStyle.Tint(UIStyle.MetaValue(def, level + 1), UIStyle.StatUp)}";
        _buy.interactable = canBuy;
        _buyLabel.text = maxed ? Loc.T("meta.max") : Loc.F("meta.buy", cost);
    }
}
