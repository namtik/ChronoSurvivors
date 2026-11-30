using System.Collections;
using UnityEngine;

// 자동 조준 사격 무기 (WeaponData를 쓰는 Strategy 컨텍스트)
public class Weapon : MonoBehaviour
{
    [SerializeField] private WeaponData _data;
    private float _cooldownTimer;
    private Vector2 _aim = Vector2.right;
    private SpriteRenderer _held; // 손에 든 무기 표시
    private SpriteRenderer _paw;  // 손잡이를 쥔 손
    public static bool ShowHands = false; // 손과 팔 표시 여부. 끄면 총과 마법 빛만 보임
    private SpriteRenderer _glow; // 무기 없이 떠 있는 손 앞의 마법 빛
    private const float GlowDistance = 0.14f;
    private const int HeldSortingOrder = 1; // 캐릭터보다 항상 앞
    private const int PawSortingOrder = 2;
    private const float CharacterPixelsPerUnit = 36f;
    private const float RecoilDistance = 0.1f;
    private const float RecoilAngle = 14f;
    private const float RecoilRecovery = 9f; // 초당 반동 회복량
    private int _shotCounter;
    private float _recoil; // 0~1, 쏜 직후 1
    private bool _castArm; // 총 대신 조준 방향으로 팔을 내미는 캐릭터
    private const float ArmLength = 9f / CharacterPixelsPerUnit;

    public WeaponData Data => _data;

    // 캐릭터 그림에 무기가 그려져 있는 경우: 코드로 그리는 총과 손을 숨기고 그림 속 총구에서 발사
    public bool WeaponInSprite { get; set; }
    public Vector2 MuzzleOffset { get; set; }
    public event System.Action Fired;
    private float _aimDistance = 5f; // 몸 중심에서 조준 목표까지 거리
    private const float CloseTargetDistance = 1.3f;

    public PlayerController HandOffsetProvider { get; set; }
    private Vector3 HandPosition
    {
        get
        {
            PlayerController p = HandOffsetProvider;
            if (p == null) return transform.position + new Vector3(0f, -0.15f, 0f);
            Vector2 offset = p.HandOrbitRadius > 0f ? OrbitOffset(p) : p.MainHandOffset;
            return transform.position + (Vector3)(offset + p.HandBob);
        }
    }

    // 자동 조준 사거리
    public float Range => _data != null
        ? Mathf.Min(_data.ProjectileSpeed * SpeedMultiplier * _data.ProjectileLifetime * LifetimeMultiplier, 10f)
        : 0f;

    public float DamageMultiplier { get; set; } = 1f;
    public float FireRateMultiplier { get; set; } = 1f;
    public int ExtraProjectiles { get; set; }

    public int Pierce { get; set; }                         // 관통탄
    public float CritChance { get; set; }                   // 헤드샷
    public float CritMultiplier { get; set; } = 2f;
    public int BurstShots { get; set; }                     // 연발 사격 추가 횟수
    public float Knockback { get; set; }                    // 대구경
    public float SlowOnHit { get; set; }                    // 시간 균열
    public int ExplodeEvery { get; set; }                   // 시간 폭발 간격
    public float ExplosionRadius { get; set; } = 1.6f;
    public float HitRadiusMultiplier { get; set; } = 1f;    // 비전 확대
    public float SpeedMultiplier { get; set; } = 1f;        // 긴 총열
    public float LifetimeMultiplier { get; set; } = 1f;
    public float JitterMultiplier { get; set; } = 1f;
    public float SpreadMultiplier { get; set; } = 1f;       // 탄막

    // 시간 능력 중 피해 배율
    public float AbilityDamageMultiplier { get; set; } = 1f;

    public void SetData(WeaponData data)
    {
        _data = data;
        _cooldownTimer = 0f;
        UpdateHeldVisual();
    }

    public void ResetModifiers()
    {
        DamageMultiplier = 1f;
        FireRateMultiplier = 1f;
        ExtraProjectiles = 0;
        Pierce = 0;
        CritChance = 0f;
        CritMultiplier = 2f;
        BurstShots = 0;
        Knockback = 0f;
        SlowOnHit = 0f;
        ExplodeEvery = 0;
        ExplosionRadius = 1.6f;
        HitRadiusMultiplier = 1f;
        SpeedMultiplier = 1f;
        LifetimeMultiplier = 1f;
        JitterMultiplier = 1f;
        SpreadMultiplier = 1f;
        AbilityDamageMultiplier = 1f;
        _cooldownTimer = 0f;
        _shotCounter = 0;
        StopAllCoroutines();
    }

    private void Start()
    {
        UpdateHeldVisual();
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;
        _recoil = Mathf.MoveTowards(_recoil, 0f, RecoilRecovery * Time.deltaTime);
    }

    public void Aim(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        _aim = direction.normalized;

        float kick = _recoil * _recoil;
        Vector3 grip = HandPosition - (Vector3)(_aim * (RecoilDistance * kick));
        float angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg + RecoilAngle * kick * (_aim.x < 0f ? -1f : 1f);

        if (HoldingGun)
        {
            _held.transform.SetPositionAndRotation(grip + (Vector3)(_aim * _data.HoldDistance), Quaternion.Euler(0f, 0f, angle));
            _held.flipY = _aim.x < 0f;
            if (_paw != null && _paw.enabled) _paw.transform.SetPositionAndRotation(grip, Quaternion.identity);
        }
        else if (_castArm && _paw != null && _paw.enabled)
        {
            _paw.transform.SetPositionAndRotation(grip, Quaternion.Euler(0f, 0f, angle));
            _paw.flipY = _aim.x < 0f;
        }
        else
        {
            if (_paw != null && _paw.enabled) _paw.transform.SetPositionAndRotation(grip, Quaternion.identity);
            if (_glow != null && _glow.enabled)
            {
                _glow.transform.position = grip + (Vector3)(_aim * GlowDistance);
                _glow.transform.localScale = Vector3.one * (1f + kick * 0.8f);
            }
        }
    }

    // 몸 주위를 도는 손 위치. 위아래를 겨눌 때는 바라보는 쪽 옆으로 비켜서 얼굴을 가리지 않게 함
    private Vector2 OrbitOffset(PlayerController p)
    {
        const float sideBias = 0.32f, upScale = 0.5f, downScale = 0.9f;
        float side = p.FacingLeft ? -1f : 1f;
        float x = _aim.x * p.HandOrbitRadius + side * sideBias * (1f - Mathf.Abs(_aim.x));
        float y = p.HandOffset.y + _aim.y * p.HandOrbitRadius * (_aim.y > 0f ? upScale : downScale);
        return new Vector2(x, y);
    }

    private bool HoldingGun => _held != null && _held.enabled;

    private void RefreshPaw()
    {
        bool floating = !HoldingGun && !_castArm && HandOffsetProvider != null && HandOffsetProvider.HandOrbitRadius > 0f;
        if (_paw != null && _paw.sprite != null)
            _paw.enabled = ShowHands && !WeaponInSprite && (HoldingGun || _castArm || floating);
        if (floating && _glow == null)
        {
            var go = new GameObject("Hand Glow");
            go.transform.SetParent(transform, false);
            _glow = go.AddComponent<SpriteRenderer>();
            _glow.sortingOrder = PawSortingOrder + 1;
            _glow.sprite = CreateGlowSprite();
        }
        if (_glow != null) _glow.enabled = floating;
    }

    private Vector3 SpriteMuzzle
    {
        get
        {
            bool left = HandOffsetProvider != null && HandOffsetProvider.FacingLeft;
            Vector2 bob = HandOffsetProvider != null ? HandOffsetProvider.HandBob : Vector2.zero;
            return transform.position + new Vector3(left ? -MuzzleOffset.x : MuzzleOffset.x, MuzzleOffset.y + bob.y, 0f);
        }
    }

    // 캐릭터 색에 맞춘 손을 총 손잡이 위에 그림. 소매 색이 있으면 총 대신 조준 방향으로 내미는 팔을 그림
    public void SetHand(Color fill, Color outline, Color sleeve, Color trim)
    {
        _castArm = sleeve.a > 0f;
        if (fill.a <= 0f)
        {
            if (_paw != null) _paw.enabled = false;
            RefreshPaw();
            return;
        }
        if (_paw == null)
        {
            var go = new GameObject("Held Paw");
            go.transform.SetParent(transform, false);
            _paw = go.AddComponent<SpriteRenderer>();
            _paw.sortingOrder = PawSortingOrder;
        }
        if (_paw.sprite != null) Destroy(_paw.sprite.texture);
        _paw.sprite = _castArm ? CreateArmSprite(fill, outline, sleeve, trim) : CreatePawSprite(fill, outline);
        RefreshPaw();
    }

    // 오른쪽을 향한 소매와 손. 왼쪽 끝(어깨 쪽)을 기준점으로 조준 방향으로 회전
    private static Sprite CreateArmSprite(Color skin, Color outline, Color sleeve, Color trim)
    {
        string[] rows = { "oooooo...", "osssstooo", "osssstkho", "osssstkko", "oooooo..." };
        Color shade = Color.Lerp(sleeve, Color.black, 0.35f);
        Color highlight = Color.Lerp(skin, Color.white, 0.4f);
        int w = rows[0].Length, h = rows.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                Color col = c switch
                {
                    'o' => outline,
                    's' => y == 1 ? shade : sleeve,
                    't' => trim,
                    'k' => skin,
                    'h' => highlight,
                    _ => Color.clear,
                };
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f / w, 0.5f), CharacterPixelsPerUnit);
    }

    private static Sprite CreateGlowSprite()
    {
        string[] rows = { "..o..", ".oco.", "ocwco", ".oco.", "..o.." };
        var edge = new Color(0.2f, 0.75f, 0.95f, 0.55f);
        var core = new Color(0.55f, 0.95f, 1f, 0.95f);
        int w = rows[0].Length, h = rows.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[y][x];
                tex.SetPixel(x, y, c == 'o' ? edge : c == 'c' ? core : c == 'w' ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), CharacterPixelsPerUnit);
    }

    private static Sprite CreatePawSprite(Color fill, Color outline)
    {
        string[] rows = { ".oooo.", "ofhhfo", "offffo", "offffo", ".oooo." };
        Color highlight = Color.Lerp(fill, Color.white, 0.4f);
        int w = rows[0].Length, h = rows.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                tex.SetPixel(x, y, c == 'o' ? outline : c == 'f' ? fill : c == 'h' ? highlight : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), CharacterPixelsPerUnit);
    }

    public void Fire(Vector2 direction)
    {
        if (_data == null || _cooldownTimer > 0f) return;
        if (direction.sqrMagnitude < 0.0001f) return;
        Aim(direction);
        _aimDistance = direction.magnitude;

        FireVolley();
        if (BurstShots > 0) StartCoroutine(FollowUpShots(BurstShots));

        _cooldownTimer = Mathf.Max(0.02f, _data.FireRate / Mathf.Max(0.1f, FireRateMultiplier));
    }

    private IEnumerator FollowUpShots(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(0.09f);
            if (!GameManager.IsPlaying) yield break;
            FireVolley();
        }
    }

    private void FireVolley()
    {
        _shotCounter++;
        bool explosive = ExplodeEvery > 0 && _shotCounter % ExplodeEvery == 0;

        int count = Mathf.Max(1, _data.ProjectilesPerShot) + Mathf.Max(0, ExtraProjectiles);
        float spread = _data.SpreadAngle * SpreadMultiplier;
        float jitter = _data.AimJitter * JitterMultiplier;
        Vector3 muzzle = WeaponInSprite ? SpriteMuzzle : HoldingGun
            ? HandPosition + (Vector3)(_aim * (_data.HoldDistance + 0.3f))
            : _castArm && _paw != null && _paw.enabled ? HandPosition + (Vector3)(_aim * ArmLength)
            : HandPosition + (Vector3)(_aim * GlowDistance);

        Vector2 aim = _aim;
        if (WeaponInSprite)
        {
            // 그림 속 총구는 몸 옆에 있으므로 총구에서 목표를 향해 다시 조준. 너무 가까운 목표는 몸 중심에서 쏨
            Vector3 target = transform.position + (Vector3)(_aim * _aimDistance);
            if (_aimDistance < CloseTargetDistance) muzzle = transform.position;
            else aim = ((Vector2)(target - muzzle)).normalized;
        }
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + Random.Range(-jitter, jitter);
        float startOffset = -spread * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            float a = (baseAngle + startOffset + spread * i) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            CreateProjectile(explosive).Launch(muzzle, dir, BuildStats(explosive));
        }

        _recoil = 1f;
        Fired?.Invoke();
        AudioClip clip = _data.FireSound != null ? _data.FireSound
            : (GameAssets.Instance != null ? GameAssets.Instance.DefaultFireSound : null);
        AudioManager.Play(clip, _data.FireVolume, 0.03f);
    }

    private ProjectileStats BuildStats(bool explosive)
    {
        bool crit = CritChance > 0f && Random.value < CritChance;
        float damage = _data.BaseDamage * DamageMultiplier * AbilityDamageMultiplier * (crit ? CritMultiplier : 1f);

        return new ProjectileStats
        {
            Damage = damage,
            Speed = _data.ProjectileSpeed * SpeedMultiplier,
            Lifetime = _data.ProjectileLifetime * LifetimeMultiplier,
            HitRadiusMultiplier = HitRadiusMultiplier,
            Pierce = Pierce,
            Knockback = Knockback * (crit ? 1.5f : 1f),
            SlowDuration = SlowOnHit,
            Explosive = explosive,
            ExplosionRadius = ExplosionRadius,
            ExplosionDamage = damage * 1.5f,
            Critical = crit,
        };
    }

    private void UpdateHeldVisual()
    {
        Sprite sprite = _data != null && !WeaponInSprite ? _data.HeldSprite : null;
        if (sprite == null)
        {
            if (_held != null) _held.enabled = false;
            RefreshPaw();
            return;
        }

        if (_held == null)
        {
            var go = new GameObject("Held Weapon");
            go.transform.SetParent(transform, false);
            _held = go.AddComponent<SpriteRenderer>();
            _held.sortingOrder = HeldSortingOrder;
        }
        _held.sprite = sprite;
        _held.enabled = true;
        RefreshPaw();
        Aim(_aim);
    }

    private Projectile CreateProjectile(bool explosive)
    {
        Color color = explosive ? new Color(0.5f, 0.95f, 1f)
            : SlowOnHit > 0f ? Color.Lerp(_data.ProjectileColor, new Color(0.6f, 1f, 0.95f), 0.5f)
            : _data.ProjectileColor;
        return Projectile.Get(_data.ProjectilePrefab, _data.ProjectileSprite, color);
    }
}
