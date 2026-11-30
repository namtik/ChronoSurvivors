using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 캐릭터 선택 왼쪽 목록의 한 칸
public class RosterSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _content;
    [SerializeField] private Image _card;
    [SerializeField] private Image _glow;
    [SerializeField] private UIMedallion _medal;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private Image _keyBg;
    [SerializeField] private TMP_Text _key;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Sprite _cardSprite;
    [SerializeField] private Sprite _cardSelectedSprite;

    private CharacterData _character;
    private bool _hover;

    private void Awake()
    {
        _button.onClick.AddListener(() =>
        {
            if (_character == null || !MetaProgress.IsUnlocked(_character)) return;
            UIStyle.Click();
            GameManager.Instance.SelectCharacter(_character);
        });
    }

    public void OnPointerEnter(PointerEventData e) => _hover = true;
    public void OnPointerExit(PointerEventData e) => _hover = false;

    public void Set(CharacterData c, int index, bool selected)
    {
        _character = c;
        bool locked = !MetaProgress.IsUnlocked(c);
        Color accent = UIStyle.AccentOf(c);

        _content.anchoredPosition = new Vector2(selected ? 16f : _hover && !locked ? 6f : 0f, 0f);
        _group.alpha = locked ? 0.55f : selected || _hover ? 1f : 0.8f;
        _card.sprite = selected ? _cardSelectedSprite : _cardSprite;
        _glow.enabled = selected;
        _glow.color = new Color(accent.r, accent.g, accent.b, 0.18f);

        Sprite portrait = c.IdleFrames != null && c.IdleFrames.Length > 0 ? c.IdleFrames[0] : null;
        _medal.Set(portrait, accent);
        _name.text = Loc.Name(c);
        _sub.text = locked && MetaProgress.TryGetLock(c, out AchievementDef lockDef) ? Loc.F("select.locked", UIStyle.AchievementText(lockDef))
            : c.StartingWeapon != null ? Loc.Name(c.StartingWeapon) : "";
        _keyBg.color = new Color(accent.r * 0.45f, accent.g * 0.45f, accent.b * 0.5f, 1f);
        _key.text = (index + 1).ToString();
    }
}
