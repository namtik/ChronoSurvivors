using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 레벨업 강화 선택 화면 (현재 빌드 줄, 카드 3장, 다시 뽑기)
public class LevelUpView : MonoBehaviour
{
    [SerializeField] private UIIconSlot _ownedTemplate;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private UpgradeCardView _cardTemplate;
    [SerializeField] private Button _reroll;
    [SerializeField] private TMP_Text _rerollLabel;

    private UIPool<UIIconSlot> _owned;
    private UIPool<UpgradeCardView> _cards;
    private string _signature;
    private float _shownAt;

    private void Awake()
    {
        _owned = new UIPool<UIIconSlot>(_ownedTemplate);
        _cards = new UIPool<UpgradeCardView>(_cardTemplate);
        _reroll.onClick.AddListener(() => { UIStyle.Click(); UpgradeManager.Instance.Reroll(); });
    }

    private void Update()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades == null) return;

        List<(Sprite icon, string level)> icons = UIStyle.OwnedIcons();
        IReadOnlyList<UIIconSlot> slots = _owned.Show(icons.Count);
        for (int i = 0; i < icons.Count; i++) slots[i].Set(icons[i].icon, icons[i].level);

        string sig = upgrades.ChoosingLevel.ToString();
        foreach (UpgradeData u in upgrades.Choices) sig += u.name;
        if (sig != _signature) { _signature = sig; _shownAt = Time.unscaledTime; }

        _title.text = Loc.F("levelup.title", upgrades.ChoosingLevel);
        IReadOnlyList<UpgradeData> choices = upgrades.Choices;
        IReadOnlyList<UpgradeCardView> cards = _cards.Show(choices.Count);
        for (int i = 0; i < choices.Count; i++) cards[i].Set(choices[i], i, Time.unscaledTime - _shownAt, upgrades);

        _reroll.interactable = upgrades.RerollsLeft > 0;
        _rerollLabel.text = Loc.F("levelup.reroll", upgrades.RerollsLeft, upgrades.RerollsMax);
    }
}
