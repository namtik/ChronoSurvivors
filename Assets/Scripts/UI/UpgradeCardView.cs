using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 레벨업 강화 카드 한 장 (메달, 단계 배지, 분류, 이름, 단계 칸, 수치 변화, 설명)
public class UpgradeCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float AppearTime = 0.25f;
    private const float Stagger = 0.07f;

    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _content;
    [SerializeField] private Image _glow;
    [SerializeField] private Image _card;
    [SerializeField] private Sprite _cardSprite;
    [SerializeField] private Sprite _cardHoverSprite;
    [SerializeField] private UIMedallion _medal;
    [SerializeField] private Image _badgeBg;
    [SerializeField] private TMP_Text _badge;
    [SerializeField] private TMP_Text _category;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private UIPips _pips;
    [SerializeField] private GameObject _statRow;
    [SerializeField] private TMP_Text _statLabel;
    [SerializeField] private TMP_Text _statLine;
    [SerializeField] private RectTransform _desc;
    [SerializeField] private TMP_Text _descText;
    [SerializeField] private TMP_Text _number;

    private int _index;
    private bool _hover;
    private float _descTopWithStat, _descTopNoStat;

    private void Awake()
    {
        _descTopWithStat = _desc.offsetMax.y;
        _descTopNoStat = _descTopWithStat + 52f;
        _button.onClick.AddListener(() =>
        {
            if (_group.alpha < 0.99f) return;
            UIStyle.Click();
            UpgradeManager.Instance.Choose(_index);
        });
    }

    public void OnPointerEnter(PointerEventData e) => _hover = true;
    public void OnPointerExit(PointerEventData e) => _hover = false;

    public void Set(UpgradeData u, int index, float shownFor, UpgradeManager upgrades)
    {
        _index = index;
        float appear = Mathf.Clamp01((shownFor - index * Stagger) / AppearTime);
        float ease = 1f - Mathf.Pow(1f - appear, 3f);
        _group.alpha = ease;
        bool hover = _hover && appear >= 1f;
        _content.anchoredPosition = new Vector2(0f, -(1f - ease) * 80f);
        _content.localScale = Vector3.one * (hover ? 1.04f : 1f);

        UIStyle.Category(u, out string catKey, out Color catColor);
        _glow.enabled = hover;
        _glow.color = new Color(catColor.r, catColor.g, catColor.b, 0.45f);
        _card.sprite = hover ? _cardHoverSprite : _cardSprite;

        int current = upgrades.GetLevel(u);
        _medal.Set(u.Icon, catColor);
        _badge.text = current == 0 ? Loc.T("levelup.new") : Loc.F("levelup.next", current, current + 1);
        _badgeBg.color = new Color(catColor.r * 0.6f, catColor.g * 0.6f, catColor.b * 0.6f, 0.95f);
        _category.text = Loc.T(catKey);
        _category.color = Color.Lerp(catColor, Color.white, 0.35f);
        _name.text = Loc.Name(u);
        _pips.Set(current, current + 1, u.MaxLevel, catColor);

        bool hasStat = upgrades.DescribeChange(u, out string label, out string before, out string after);
        _statRow.SetActive(hasStat);
        if (hasStat)
        {
            string up = UIStyle.Tint(after, UIStyle.StatUp);
            _statLabel.text = label;
            _statLine.text = current == 0 ? up : $"{before}  >  {up}";
        }
        _desc.offsetMax = new Vector2(_desc.offsetMax.x, hasStat ? _descTopWithStat : _descTopNoStat);
        _descText.text = Loc.Desc(u);
        _number.text = (index + 1).ToString();
    }
}
