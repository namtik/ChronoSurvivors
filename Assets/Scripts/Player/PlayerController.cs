using System.Collections.Generic;
using UnityEngine;

// 플레이어 이동, 체력, 피격, 되감기 기록
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour, ITimeControllable
{
    public static PlayerController Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _maxHP = 100f;
    [SerializeField] private float _hitRadius = 0.4f; // 적 접촉 판정 반경
    [SerializeField] private float _magnetRadius = 1.5f; // 경험치 보석이 끌려오기 시작하는 반경
    [SerializeField] private float _pickupRadius = 0.5f; // 경험치 보석 획득 반경
    private float _currentHP;
    private float _baseMaxHP;
    private float _baseMagnetRadius;

    [Header("Animation")]
    [SerializeField] private Sprite[] _idleFrames;
    [SerializeField] private Sprite[] _runFrames;
    [SerializeField] private float _animFps = 8f;
    private float[] _idleDurations;
    private float[] _runDurations;
    private float _animTime;
    private bool _wasRunning;

    [Header("Components")]
    [SerializeField] private Weapon _equippedWeapon;
    private Rigidbody2D _rb;
    private SpriteRenderer _sprite;
    private Vector2 _moveInput;
    private Vector2 _lastMoveDir = Vector2.right; // 조준할 적이 없을 때 무기가 향할 방향
    private Vector3 _spawnPosition;

    private float _hurtFlash;
    private float _invulnerable;
    private float _nextHurtShake;

    // 되감기용 위치와 체력 기록
    public struct Snapshot
    {
        public Vector3 Position;
        public float HP;
    }
    private const float SnapshotInterval = 0.1f;
    private const int SnapshotCapacity = 60;
    private readonly Snapshot[] _history = new Snapshot[SnapshotCapacity];
    private int _historyHead, _historyCount;
    private float _snapshotTimer;
    private float _expRemainder;

    public CharacterData Character { get; private set; }
    public float CurrentHP => _currentHP;
    public float MaxHP => _maxHP;
    public float HitRadius => _hitRadius;
    public bool IsDead => _currentHP <= 0f;
    public float PickupRadius => _pickupRadius;
    public Weapon EquippedWeapon => _equippedWeapon;
    public Sprite CurrentSprite => _sprite != null ? _sprite.sprite : null;
    public bool FacingLeft => _sprite != null && _sprite.flipX;
    // 무기를 쥐는 손 위치
    public Vector2 HandOffset { get; private set; } = new Vector2(0.35f, -0.2f);
    public Vector2 MainHandOffset => new Vector2(FacingLeft ? -HandOffset.x : HandOffset.x, HandOffset.y);
    public Vector2 OffHandOffset => new Vector2(-MainHandOffset.x, HandOffset.y);
    public Vector2 HandBob { get; private set; } // 걸음과 숨쉬기에 맞춘 손 흔들림
    public float HandOrbitRadius { get; private set; }

    private Sprite[] _shootFrames;
    private float[] _shootDurations;
    private float _shootTime = -1f; // 사격 동작 경과 시간. 음수면 재생 안 함
    public bool IsInvulnerable => _invulnerable > 0f;

    public float MoveSpeedMultiplier { get; set; } = 1f;
    public bool Invincible { get; set; }        // 벤치마크용 피해 무시
    public float HpRegen { get; set; }          // 초당 체력 회복
    public float DamageReduction { get; set; }  // 받는 피해 감소율
    public float ExpMultiplier { get; set; } = 1f;
    public float MagnetRadius
    {
        get => _magnetRadius;
        set => _magnetRadius = Mathf.Max(0f, value);
    }

    public void IncreaseMaxHP(float amount)
    {
        _maxHP += amount;
        _currentHP = Mathf.Min(_maxHP, _currentHP + amount);
    }

    public void ResetModifiers()
    {
        MoveSpeedMultiplier = 1f;
        HpRegen = 0f;
        DamageReduction = 0f;
        ExpMultiplier = 1f;
        _expRemainder = 0f;
        _maxHP = _baseMaxHP;
        _magnetRadius = _baseMagnetRadius;
        _currentHP = Mathf.Min(_currentHP, _maxHP);
    }

    public void ApplyCharacter(CharacterData data)
    {
        if (data == null) return;
        Character = data;

        if (data.IdleFrames != null && data.IdleFrames.Length > 0) _idleFrames = data.IdleFrames;
        if (data.RunFrames != null && data.RunFrames.Length > 0) _runFrames = data.RunFrames;
        _animFps = data.AnimFps;
        _idleDurations = data.IdleFrameDurations;
        _runDurations = data.RunFrameDurations;
        HandOffset = data.HandOffset;
        HandOrbitRadius = data.HandOrbitRadius;
        _shootFrames = data.ShootFrames;
        _shootDurations = data.ShootFrameDurations;
        _shootTime = -1f;
        if (_equippedWeapon != null)
        {
            _equippedWeapon.HandOffsetProvider = this;
            _equippedWeapon.WeaponInSprite = data.WeaponInSprite;
            _equippedWeapon.MuzzleOffset = data.MuzzleOffset;
            _equippedWeapon.Fired -= OnWeaponFired;
            _equippedWeapon.Fired += OnWeaponFired;
        }
        _moveSpeed = data.MoveSpeed;
        _maxHP = _baseMaxHP = data.MaxHP;
        _currentHP = _maxHP;

        if (_sprite != null && _idleFrames != null && _idleFrames.Length > 0) _sprite.sprite = _idleFrames[0];
        if (_equippedWeapon != null && data.StartingWeapon != null) _equippedWeapon.SetData(data.StartingWeapon);
        if (_equippedWeapon != null) _equippedWeapon.SetHand(data.HandColor, data.HandOutline, data.HandSleeve, data.HandTrim);
    }

    private void Awake()
    {
        Instance = this;

        if (!TryGetComponent(out _rb))
            _rb = gameObject.AddComponent<Rigidbody2D>();

        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (_equippedWeapon == null)
            _equippedWeapon = GetComponent<Weapon>();

        _sprite = GetComponent<SpriteRenderer>();
        if (!TryGetComponent(out ChronoWatchVisual _)) gameObject.AddComponent<ChronoWatchVisual>();
        _spawnPosition = transform.position;
        _baseMaxHP = _maxHP;
        _baseMagnetRadius = _magnetRadius;
        _currentHP = _maxHP;
    }

    private void Start()
    {
        if (TimeCoreSystem.Instance != null)
            TimeCoreSystem.Instance.RegisterObserver(this);

        Camera cam = Camera.main;
        if (cam != null && !cam.TryGetComponent(out CameraFollow _))
            cam.gameObject.AddComponent<CameraFollow>();
    }

    private void OnDestroy()
    {
        if (TimeCoreSystem.Instance != null)
            TimeCoreSystem.Instance.RemoveObserver(this);

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        UpdateAnimation();
        UpdateColor();

        if (!GameManager.IsPlaying)
        {
            _moveInput = Vector2.zero;
            return;
        }

        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        _moveInput = new Vector2(x, y).normalized;

        if (Input.GetKeyDown(KeyCode.Q) && TimeCoreSystem.Instance != null)
            TimeCoreSystem.Instance.ActivateAbility();

        if (HpRegen > 0f) _currentHP = Mathf.Min(_maxHP, _currentHP + HpRegen * Time.deltaTime);
        _invulnerable = Mathf.Max(0f, _invulnerable - Time.deltaTime);
        RecordHistory();

        if (_moveInput.sqrMagnitude > 0.01f) _lastMoveDir = _moveInput;
        UpdateAttack();
    }

    private void UpdateAttack()
    {
        if (_equippedWeapon == null) return;

        Vector2 aim;
        bool fire;
        if (GameSettings.AutoAim)
        {
            fire = EnemyTargetingSystem.HasTarget && EnemyTargetingSystem.TargetDistance <= _equippedWeapon.Range;
            aim = fire ? EnemyTargetingSystem.TargetPosition - (Vector2)transform.position : _lastMoveDir;
        }
        else
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector2 mousePos = cam.ScreenToWorldPoint(Input.mousePosition);
            aim = mousePos - (Vector2)transform.position;
            fire = true;
        }

        if (_sprite != null && Mathf.Abs(aim.x) > 0.05f) _sprite.flipX = aim.x < 0f;
        _equippedWeapon.Aim(aim);
        if (fire) _equippedWeapon.Fire(aim);
    }

    private void UpdateAnimation()
    {
        if (_sprite == null) return;

        bool running = _moveInput.sqrMagnitude > 0.01f;
        if (running != _wasRunning) { _animTime = 0f; _wasRunning = running; }
        Sprite[] frames = running ? _runFrames : _idleFrames;
        float[] durations = running ? _runDurations : _idleDurations;
        if (frames == null || frames.Length == 0) return;

        _animTime += Time.deltaTime;
        if (TryShootFrame(out Sprite shoot))
        {
            _sprite.sprite = shoot;
            return;
        }
        HandBob = running
            ? new Vector2(0f, Mathf.Abs(Mathf.Sin(_animTime * 10f)) * 0.04f)
            : new Vector2(0f, Mathf.Sin(_animTime * 2.5f) * 0.012f);
        int index = FrameIndex(frames.Length, durations);
        if (frames[index] != null) _sprite.sprite = frames[index];
    }

    private void OnWeaponFired()
    {
        if (_shootFrames != null && _shootFrames.Length > 0) _shootTime = 0f;
    }

    // 쏜 직후 짧은 사격 동작 프레임
    private bool TryShootFrame(out Sprite frame)
    {
        frame = null;
        if (_shootTime < 0f || _shootFrames == null || _shootFrames.Length == 0) return false;

        _shootTime += Time.deltaTime;
        float t = _shootTime;
        for (int i = 0; i < _shootFrames.Length; i++)
        {
            float d = _shootDurations != null && i < _shootDurations.Length ? _shootDurations[i] : 0.08f;
            if (t < d)
            {
                frame = _shootFrames[i];
                return frame != null;
            }
            t -= d;
        }
        _shootTime = -1f;
        return false;
    }

    private int FrameIndex(int count, float[] durations)
    {
        if (durations == null || durations.Length != count)
            return (int)(_animTime * _animFps) % count;

        float total = 0f;
        foreach (float d in durations) total += Mathf.Max(0.01f, d);
        float t = _animTime % total;
        for (int i = 0; i < count; i++)
        {
            t -= Mathf.Max(0.01f, durations[i]);
            if (t < 0f) return i;
        }
        return count - 1;
    }

    private void UpdateColor()
    {
        if (_sprite == null) return;
        _hurtFlash = Mathf.Max(0f, _hurtFlash - Time.deltaTime);

        TimeCoreSystem core = TimeCoreSystem.Instance;
        Color baseColor = core != null && core.IsAbilityActive ? core.ActiveAbility.Tint : Color.white;
        Color c = _hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f) : baseColor;
        if (_invulnerable > 0f) c.a = Mathf.PingPong(Time.time * 8f, 1f) * 0.6f + 0.4f;
        _sprite.color = c;
    }

    private void FixedUpdate()
    {
        _rb.linearVelocity = GameManager.IsPlaying ? _moveInput * (_moveSpeed * MoveSpeedMultiplier) : Vector2.zero;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || Invincible || amount <= 0f || _invulnerable > 0f) return;

        _currentHP = Mathf.Max(0f, _currentHP - amount * (1f - Mathf.Clamp(DamageReduction, 0f, 0.6f)));
        _hurtFlash = 0.1f;
        if (Time.time >= _nextHurtShake)
        {
            GameFeel.Shake(0.12f, 0.15f);
            _nextHurtShake = Time.time + 0.4f;
        }

        GameAssets assets = GameAssets.Instance;
        if (assets != null) AudioManager.Play(assets.PlayerHurt, 0.6f, 0.3f);

        if (IsDead && GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    public void ResetPlayer()
    {
        _currentHP = _maxHP;
        _moveInput = Vector2.zero;
        _hurtFlash = 0f;
        _invulnerable = 0f;
        _historyCount = 0;
        _rb.linearVelocity = Vector2.zero;
        _rb.position = _spawnPosition;
        transform.position = _spawnPosition;
    }

    public int ScaleExp(int amount)
    {
        float total = amount * ExpMultiplier + _expRemainder;
        int whole = Mathf.FloorToInt(total);
        _expRemainder = total - whole;
        return whole;
    }

    public void SetInvulnerable(float seconds) => _invulnerable = Mathf.Max(_invulnerable, seconds);

    public Snapshot CurrentSnapshot() => new Snapshot { Position = transform.position, HP = _currentHP };

    private void RecordHistory()
    {
        _snapshotTimer -= Time.deltaTime;
        if (_snapshotTimer > 0f) return;
        _snapshotTimer = SnapshotInterval;

        _history[_historyHead] = CurrentSnapshot();
        _historyHead = (_historyHead + 1) % SnapshotCapacity;
        _historyCount = Mathf.Min(_historyCount + 1, SnapshotCapacity);
    }

    public List<Snapshot> GetHistory(float seconds)
    {
        int count = Mathf.Min(_historyCount, Mathf.CeilToInt(seconds / SnapshotInterval));
        var list = new List<Snapshot>(count);
        for (int i = 1; i <= count; i++)
            list.Add(_history[(_historyHead - i + SnapshotCapacity) % SnapshotCapacity]);
        return list;
    }

    public void RewindTo(Snapshot past)
    {
        _rb.position = past.Position;
        transform.position = past.Position;
        _currentHP = Mathf.Clamp(Mathf.Max(_currentHP, past.HP), 0f, _maxHP);
        _historyCount = 0;
    }

    public void OnTimePause() { }
    public void OnTimeResume() { }
    public void OnTimeScaleChanged(float scale) { }
}
