using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 시간 게이지와 시간 능력 실행, 옵저버에 시간 배율 전달
public class TimeCoreSystem : MonoBehaviour
{
    public static TimeCoreSystem Instance { get; private set; }

    private readonly List<ITimeControllable> _observers = new List<ITimeControllable>();

    [Header("Settings")]
    [SerializeField] private float _maxTimeGauge = 100f;
    [SerializeField] private float _gaugeRegenPerSecond = 5f;
    [Tooltip("캐릭터에 능력이 지정되지 않았을 때 쓰는 기본 능력 (없으면 시간 정지를 생성)")]
    [SerializeField] private TimeAbility _defaultAbility;

    [Header("Status")]
    [SerializeField] private float _currentTimeGauge;
    [SerializeField] private float _currentTimeScale = 1.0f;

    public float CurrentTimeScale => _currentTimeScale;
    public float TimeGauge => _currentTimeGauge;
    public float MaxTimeGauge => _maxTimeGauge;
    public bool IsAbilityActive => ActiveAbility != null;
    public TimeAbility ActiveAbility { get; private set; }
    public float StopRemaining { get; private set; } // 남은 능력 시간(초)

    public TimeAbility CurrentAbility
    {
        get
        {
            CharacterData c = PlayerController.Instance != null ? PlayerController.Instance.Character : null;
            if (c != null && c.TimeAbility != null) return c.TimeAbility;
            if (_defaultAbility == null) _defaultAbility = ScriptableObject.CreateInstance<TimeStopAbility>();
            return _defaultAbility;
        }
    }

    public float CurrentCost => CurrentAbility.Cost * CostMultiplier;
    public float TimeStopCost => CurrentCost; // 이전 이름 호환

    public float RegenMultiplier { get; set; } = 1f;
    public float DurationBonus { get; set; } = 0f;
    public float CostMultiplier { get; set; } = 1f;
    public int AbilityPowerLevel { get; set; } = 0;

    public void ResetModifiers()
    {
        RegenMultiplier = 1f;
        DurationBonus = 0f;
        CostMultiplier = 1f;
        AbilityPowerLevel = 0;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        _currentTimeGauge = _maxTimeGauge;
    }

    private void Update()
    {
        if (GameManager.IsPlaying && !IsAbilityActive && _currentTimeGauge < _maxTimeGauge)
        {
            _currentTimeGauge = Mathf.Min(_maxTimeGauge, _currentTimeGauge + Time.unscaledDeltaTime * _gaugeRegenPerSecond * RegenMultiplier);
        }
    }

    public void RegisterObserver(ITimeControllable observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void RemoveObserver(ITimeControllable observer)
    {
        _observers.Remove(observer);
    }

    public void ActivateAbility()
    {
        PlayerController player = PlayerController.Instance;
        if (IsAbilityActive || player == null || _currentTimeGauge < CurrentCost) return;
        StartCoroutine(AbilityRoutine(CurrentAbility, player));
    }

    private IEnumerator AbilityRoutine(TimeAbility ability, PlayerController player)
    {
        ActiveAbility = ability;
        _currentTimeGauge -= CurrentCost;
        Debug.Log($">>> Time ability: {ability.name}");

        var ctx = new TimeAbilityContext
        {
            Core = this,
            Player = player,
            Duration = ability.Duration + DurationBonus,
            PowerLevel = AbilityPowerLevel,
        };
        yield return ability.Run(ctx);

        SetTimeScale(1f);
        StopRemaining = 0f;
        ActiveAbility = null;
    }

    public IEnumerator WaitAbilityTime(float duration)
    {
        float remaining = duration;
        while (remaining > 0f)
        {
            if (GameManager.IsPlaying) remaining -= Time.unscaledDeltaTime;
            StopRemaining = Mathf.Max(0f, remaining);
            yield return null;
        }
        StopRemaining = 0f;
    }

    public void SetTimeScale(float scale)
    {
        float prev = _currentTimeScale;
        _currentTimeScale = Mathf.Max(0f, scale);
        if (Mathf.Approximately(prev, _currentTimeScale)) return;

        bool wasStopped = prev <= 0.001f, isStopped = _currentTimeScale <= 0.001f;
        for (int i = _observers.Count - 1; i >= 0; i--)
        {
            ITimeControllable o = _observers[i];
            if (o == null) continue;
            if (isStopped && !wasStopped) o.OnTimePause();
            else if (!isStopped && wasStopped) o.OnTimeResume();
            o.OnTimeScaleChanged(_currentTimeScale);
        }
    }

    public void ResetGauge()
    {
        StopAllCoroutines();
        if (IsAbilityActive)
        {
            Weapon weapon = PlayerController.Instance != null ? PlayerController.Instance.EquippedWeapon : null;
            if (weapon != null) weapon.AbilityDamageMultiplier = 1f;
            ActiveAbility = null;
        }
        SetTimeScale(1f);
        StopRemaining = 0f;
        _currentTimeGauge = _maxTimeGauge;
    }
}
