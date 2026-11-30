using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 캐릭터 선택 화면: 왼쪽 목록, 가운데 진열, 오른쪽 상세
public class CharacterSelectView : MonoBehaviour
{
    private const float PortraitFps = 6f;

    [SerializeField] private RosterSlotView _slotTemplate;
    [Header("Showcase")]
    [SerializeField] private TMP_Text _showName;
    [SerializeField] private Image _glow;
    [SerializeField] private Image _baseGlow;
    [SerializeField] private Image _baseRing;
    [SerializeField] private Image _character;
    [SerializeField] private UIMedallion _weaponChip;
    [Header("Detail")]
    [SerializeField] private TMP_Text _desc;
    [SerializeField] private TMP_Text _record;
    [SerializeField] private UIStatRow _hp;
    [SerializeField] private UIStatRow _speed;
    [SerializeField] private GameObject _weaponBlock;
    [SerializeField] private TMP_Text _weaponHeader;
    [SerializeField] private UIStatRow _damage;
    [SerializeField] private UIStatRow _rate;
    [SerializeField] private GameObject _abilityBlock;
    [SerializeField] private Image _abilityBg;
    [SerializeField] private Image _abilityStripe;
    [SerializeField] private TMP_Text _abilityHeader;
    [SerializeField] private TMP_Text _abilityDesc;
    [SerializeField] private Button _start;
    [SerializeField] private Button _back;

    private UIPool<RosterSlotView> _slots;
    private Vector2 _characterBase;

    private void Awake()
    {
        _slots = new UIPool<RosterSlotView>(_slotTemplate);
        _characterBase = _character.rectTransform.anchoredPosition;
        _start.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.StartGame(); });
        _back.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.CloseSelect(); });
    }

    public void HandleKeys()
    {
        GameManager gm = GameManager.Instance;
        for (int i = 0; i < gm.Characters.Count && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) gm.SelectCharacter(gm.Characters[i]);
        int step = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.S) ? 1
            : Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.W) ? -1 : 0;
        if (step == 0 || gm.Characters.Count == 0) return;
        int count = gm.Characters.Count, cur = Mathf.Max(0, UIStyle.IndexOf(gm.Characters, gm.SelectedCharacter));
        for (int n = 1; n < count; n++)
        {
            CharacterData next = gm.Characters[((cur + step * n) % count + count) % count];
            if (!MetaProgress.IsUnlocked(next)) continue;
            gm.SelectCharacter(next);
            break;
        }
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        IReadOnlyList<CharacterData> list = gm.Characters;
        if (list.Count == 0) return;
        CharacterData sel = gm.SelectedCharacter != null ? gm.SelectedCharacter : list[0];
        Color accent = UIStyle.AccentOf(sel);

        IReadOnlyList<RosterSlotView> slots = _slots.Show(list.Count);
        for (int i = 0; i < list.Count; i++) slots[i].Set(list[i], i, list[i] == sel);

        DrawShowcase(sel, accent);
        DrawDetail(sel, list, accent);
    }

    private void DrawShowcase(CharacterData c, Color accent)
    {
        _showName.text = Loc.Name(c);
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 2.5f);
        _glow.color = new Color(accent.r, accent.g, accent.b, 0.35f * pulse);
        _baseGlow.color = new Color(accent.r, accent.g, accent.b, 0.55f * pulse);
        _baseRing.color = new Color(accent.r, accent.g, accent.b, 0.6f * pulse);

        if (c.IdleFrames != null && c.IdleFrames.Length > 0)
            _character.sprite = c.IdleFrames[Mathf.FloorToInt(Time.unscaledTime * PortraitFps) % c.IdleFrames.Length];
        _character.rectTransform.anchoredPosition = _characterBase + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2f) * 4f);

        WeaponData w = c.StartingWeapon;
        bool chip = w != null && w.HeldSprite != null;
        _weaponChip.gameObject.SetActive(chip);
        if (chip) _weaponChip.Set(w.HeldSprite, accent);
    }

    private void DrawDetail(CharacterData c, IReadOnlyList<CharacterData> list, Color accent)
    {
        float maxHp = 1f, maxSpeed = 1f, maxDmg = 1f, maxRate = 1f;
        foreach (CharacterData o in list)
        {
            maxHp = Mathf.Max(maxHp, o.MaxHP);
            maxSpeed = Mathf.Max(maxSpeed, o.MoveSpeed);
            if (o.StartingWeapon == null) continue;
            maxDmg = Mathf.Max(maxDmg, o.StartingWeapon.BaseDamage);
            maxRate = Mathf.Max(maxRate, UIStyle.ShotsPerSecond(o.StartingWeapon));
        }

        _desc.text = Loc.Desc(c);
        CharacterRecord record = MetaProgress.RecordOf(c);
        _record.text = record == null || record.Runs == 0 ? Loc.T("select.record_none")
            : Loc.F("select.record_line", Mathf.FloorToInt(record.BestTime) / 60, Mathf.FloorToInt(record.BestTime) % 60, record.BestKills, record.Wins);
        _hp.Set(Loc.T("stat.hp"), c.MaxHP / maxHp, $"{c.MaxHP:0}", UIStyle.Hp);
        _speed.Set(Loc.T("stat.speed"), c.MoveSpeed / maxSpeed, $"{c.MoveSpeed:0.0}", UIStyle.Speed);

        WeaponData w = c.StartingWeapon;
        _weaponBlock.SetActive(w != null);
        if (w != null)
        {
            float rate = UIStyle.ShotsPerSecond(w);
            _weaponHeader.text = $"{Loc.T("select.weapon")}   {UIStyle.Tint(Loc.Name(w), UIStyle.Gold)}";
            _damage.Set(Loc.T("stat.damage"), w.BaseDamage / maxDmg, $"{w.BaseDamage:0}", UIStyle.Damage);
            _rate.Set(Loc.T("stat.rate"), rate / maxRate, $"{rate:0.0}", UIStyle.Rate);
        }

        _abilityBlock.SetActive(c.TimeAbility != null);
        if (c.TimeAbility != null)
        {
            _abilityBg.color = new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.3f, 0.6f);
            _abilityStripe.color = accent;
            _abilityHeader.text = $"{Loc.T("select.ability")}   {UIStyle.Tint(Loc.Name(c.TimeAbility), Color.Lerp(accent, Color.white, 0.35f))}";
            _abilityDesc.text = Loc.Desc(c.TimeAbility);
        }
    }
}
