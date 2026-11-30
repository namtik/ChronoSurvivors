using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 플레이 중 HUD (경험치, 시간, 처치, 목표, 체력과 게이지, 빌드 아이콘, 보스, 피해 숫자, 조준점, 경고 효과)
public class HudView : MonoBehaviour
{
    private const float LowHpThreshold = 0.3f;

    [SerializeField] private UIBar _exp;
    [SerializeField] private TMP_Text _level;
    [SerializeField] private TMP_Text _timer;
    [SerializeField] private TMP_Text _kills;
    [SerializeField] private TMP_Text _objective;
    [SerializeField] private Image _portrait;
    [SerializeField] private UIBar _hp;
    [SerializeField] private UIBar _time;
    [SerializeField] private UIIconSlot _ownedTemplate;
    [SerializeField] private GameObject _bossGroup;
    [SerializeField] private TMP_Text _bossName;
    [SerializeField] private UIBar _bossBar;
    [Header("Playing only")]
    [SerializeField] private GameObject _playOnly;
    [SerializeField] private Image _vignette;
    [SerializeField] private Image _stopTint;
    [SerializeField] private TMP_Text _stopBanner;
    [SerializeField] private TMP_Text _bossWarning;
    [SerializeField] private TMP_Text _numberTemplate;
    [SerializeField] private UIBar _playerHp;
    [SerializeField] private Image _crosshair;

    private UIPool<UIIconSlot> _owned;
    private UIPool<TMP_Text> _numbers;
    private RectTransform _rect;
    private float _numberSize, _critSize;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _owned = new UIPool<UIIconSlot>(_ownedTemplate);
        _numbers = new UIPool<TMP_Text>(_numberTemplate);
        _numberSize = _numberTemplate.fontSize;
        _critSize = _numberSize * 1.25f;
    }

    public void SetPlaying(bool playing)
    {
        if (_playOnly.activeSelf != playing) _playOnly.SetActive(playing);
    }

    private void LateUpdate()
    {
        GameManager gm = GameManager.Instance;
        PlayerController player = PlayerController.Instance;
        UpgradeManager upgrades = UpgradeManager.Instance;
        TimeCoreSystem timeCore = TimeCoreSystem.Instance;
        if (gm == null) return;

        if (upgrades != null)
        {
            _exp.Set((float)upgrades.Exp / upgrades.ExpToNext, UIStyle.Exp);
            _level.text = $"Lv.{upgrades.Level}";
        }
        _timer.text = UIStyle.Clock(gm.ElapsedTime);
        _kills.text = Loc.F("hud.kills", gm.Kills);
        DrawObjective(gm);

        CharacterData c = gm.SelectedCharacter;
        _portrait.sprite = c != null && c.IdleFrames != null && c.IdleFrames.Length > 0 ? c.IdleFrames[0] : null;
        if (player != null)
            _hp.Set(player.CurrentHP / player.MaxHP, UIStyle.Hp, $"{Loc.T("stat.hp")} {player.CurrentHP:0} / {player.MaxHP:0}");
        if (timeCore != null) DrawGauge(timeCore);

        List<(Sprite icon, string level)> icons = UIStyle.OwnedIcons();
        IReadOnlyList<UIIconSlot> slots = _owned.Show(icons.Count);
        for (int i = 0; i < icons.Count; i++) slots[i].Set(icons[i].icon, icons[i].level);

        BossDirector boss = BossDirector.Instance;
        bool bossAlive = boss != null && boss.BossAlive;
        _bossGroup.SetActive(bossAlive);
        if (bossAlive)
        {
            _bossName.text = Loc.T($"boss.name.{boss.BossWave}");
            _bossBar.Set(boss.BossHp / boss.BossMaxHp, UIStyle.Boss);
        }

        if (!_playOnly.activeSelf) return;
        DrawLowHp(player);
        DrawTimeStop(timeCore);
        DrawBossWarning(boss);
        DrawNumbers();
        DrawPlayerHp(player);
        DrawCrosshair(player);
    }

    private void DrawGauge(TimeCoreSystem t)
    {
        float ratio = t.TimeGauge / t.MaxTimeGauge;
        if (t.IsAbilityActive)
        {
            _time.Set(ratio, UIStyle.TimeActive, Loc.F("hud.ability_left", Loc.Name(t.ActiveAbility), t.StopRemaining));
            _time.SetMarker(-1f);
            return;
        }
        bool ready = t.TimeGauge >= t.CurrentCost;
        string text = ready ? Loc.F("hud.ability_ready", Loc.Name(t.CurrentAbility)) : Loc.F("hud.time", t.TimeGauge, t.MaxTimeGauge);
        _time.Set(ratio, ready ? UIStyle.Time : UIStyle.Time * 0.7f, text);
        _time.SetMarker(t.CurrentCost / t.MaxTimeGauge);
    }

    private void DrawObjective(GameManager gm)
    {
        BossDirector boss = BossDirector.Instance;
        if (boss != null && boss.BossAlive)
        {
            _objective.text = Loc.T("hud.boss_fight");
            _objective.color = new Color(1f, 0.55f, 0.5f);
            return;
        }
        float next = boss != null ? boss.NextBossTime : -1f;
        bool toBoss = next > 0f;
        int left = Mathf.Max(0, Mathf.CeilToInt((toBoss ? next : GameManager.RunDuration) - gm.ElapsedTime));
        _objective.text = Loc.F(toBoss ? "hud.next_boss" : "hud.survive", left / 60, left % 60);
        _objective.color = new Color(1f, 0.85f, 0.45f);
    }

    private void DrawLowHp(PlayerController player)
    {
        float ratio = player != null && player.MaxHP > 0f ? player.CurrentHP / player.MaxHP : 1f;
        bool on = ratio < LowHpThreshold && player.CurrentHP > 0f;
        _vignette.enabled = on;
        if (!on) return;
        float danger = 1f - ratio / LowHpThreshold;
        float a = (0.6f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f)) * (0.55f + 0.45f * danger);
        _vignette.color = new Color(0.8f, 0.05f, 0.05f, a);
    }

    private void DrawTimeStop(TimeCoreSystem t)
    {
        bool on = t != null && t.IsAbilityActive;
        _stopTint.enabled = on;
        _stopBanner.gameObject.SetActive(on);
        if (!on) return;
        Color tint = t.ActiveAbility.Tint;
        _stopTint.color = new Color(tint.r, tint.g, tint.b, 0.12f);
        _stopBanner.color = Color.Lerp(tint, Color.white, 0.4f);
        _stopBanner.text = Loc.F("hud.ability_left", Loc.Name(t.ActiveAbility), t.StopRemaining);
    }

    private void DrawBossWarning(BossDirector boss)
    {
        bool on = boss != null && boss.WarningLeft > 0f;
        _bossWarning.gameObject.SetActive(on);
        if (!on) return;
        float blink = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
        _bossWarning.color = new Color(1f, 0.4f, 0.35f, blink);
        _bossWarning.text = Loc.F("boss.warning", Loc.T($"boss.name.{boss.BossWave}"));
    }

    private void DrawNumbers()
    {
        GameFeel feel = GameFeel.Instance;
        Camera cam = Camera.main;
        int count = feel != null && cam != null ? feel.Numbers.Count : 0;
        IReadOnlyList<TMP_Text> texts = _numbers.Show(count);
        for (int i = 0; i < count; i++)
        {
            GameFeel.DamageText n = feel.Numbers[i];
            float t = n.Age / GameFeel.NumberLifetime;
            TMP_Text text = texts[i];
            text.rectTransform.anchoredPosition = ToCanvas(cam, n.Position + new Vector3(0f, t * 0.8f, 0f));
            text.text = Mathf.RoundToInt(n.Value).ToString();
            text.fontSize = n.Critical ? _critSize : _numberSize;
            Color c = n.Critical ? UIStyle.Crit : Color.white;
            c.a = 1f - t * t;
            text.color = c;
        }
    }

    private void DrawPlayerHp(PlayerController player)
    {
        Camera cam = Camera.main;
        bool on = player != null && cam != null;
        _playerHp.gameObject.SetActive(on);
        if (!on) return;
        ((RectTransform)_playerHp.transform).anchoredPosition = ToCanvas(cam, player.transform.position + new Vector3(0f, -0.85f, 0f));
        _playerHp.Set(player.CurrentHP / player.MaxHP, UIStyle.Hp);
    }

    private void DrawCrosshair(PlayerController player)
    {
        Camera cam = Camera.main;
        if (GameSettings.AutoAim)
        {
            Weapon weapon = player != null ? player.EquippedWeapon : null;
            bool on = weapon != null && cam != null && EnemyTargetingSystem.HasTarget && EnemyTargetingSystem.TargetDistance <= weapon.Range;
            _crosshair.enabled = on;
            if (!on) return;
            _crosshair.rectTransform.anchoredPosition = ToCanvas(cam, EnemyTargetingSystem.TargetPosition);
            _crosshair.rectTransform.sizeDelta = new Vector2(56f, 56f);
            _crosshair.color = new Color(1f, 0.55f, 0.45f, 0.9f);
            return;
        }
        _crosshair.enabled = true;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, Input.mousePosition, null, out Vector2 local);
        _crosshair.rectTransform.anchoredPosition = local;
        _crosshair.rectTransform.sizeDelta = new Vector2(44f, 44f);
        _crosshair.color = Color.white;
    }

    private Vector2 ToCanvas(Camera cam, Vector3 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, cam.WorldToScreenPoint(world), null, out Vector2 local);
        return local;
    }
}
