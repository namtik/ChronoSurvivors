using System.Collections.Generic;
using UnityEngine;

// 투사체 한 발의 속성
public struct ProjectileStats
{
    public float Damage;
    public float Speed;
    public float Lifetime;
    public float HitRadiusMultiplier;
    public int Pierce;          // 추가로 뚫고 지나갈 수 있는 적 수
    public float Knockback;     // 맞은 적을 밀어내는 거리
    public float SlowDuration;  // 맞은 적을 느리게 만드는 시간(초)
    public bool Explosive;      // 맞으면 주변에 폭발
    public float ExplosionRadius;
    public float ExplosionDamage;
    public bool Critical;       // 치명타 (연출용)
}

// 플레이어 투사체
public class Projectile : MonoBehaviour
{
    // 활성 투사체 목록
    public static readonly List<Projectile> Active = new List<Projectile>();

    // 원본 프리팹별 대기 중인 투사체. 코드로 만든 투사체는 _generatedPool 사용
    private static readonly Dictionary<GameObject, Stack<Projectile>> _prefabPools = new Dictionary<GameObject, Stack<Projectile>>();
    private static readonly Stack<Projectile> _generatedPool = new Stack<Projectile>();
    private static Transform _root;

    public static int CreatedCount { get; private set; }   // 새로 만든 투사체 수
    public static int ReusedCount { get; private set; }    // 풀에서 다시 꺼낸 수

    private GameObject _sourcePrefab;
    private SpriteRenderer _renderer;
    private TrailRenderer _trail;
    private Gradient _trailBase;   // 프리팹에 지정된 원래 꼬리 색
    private Color _trailTint = Color.white;

    [SerializeField] private float _hitRadius = 0.25f;

    // 관통 직후 판정 무시 시간
    private const float PierceImmunity = 0.12f;

    private Vector2 _direction;
    private ProjectileStats _stats;
    private float _lifetime;
    private float _immune;
    private int _pierceLeft;

    public float Damage => _stats.Damage;
    public float HitRadius => _hitRadius * Mathf.Max(0.1f, _stats.HitRadiusMultiplier);
    public Vector2 Direction => _direction;
    public bool Critical => _stats.Critical;
    public float Knockback => _stats.Knockback;
    public float SlowDuration => _stats.SlowDuration;
    public bool IsConsumed { get; private set; }
    public bool CanHit => !IsConsumed && _immune <= 0f;

    public void Launch(Vector2 position, Vector2 direction, ProjectileStats stats)
    {
        _direction = direction;
        _stats = stats;
        _lifetime = stats.Lifetime;
        _pierceLeft = Mathf.Max(0, stats.Pierce);
        _immune = 0f;
        IsConsumed = false;

        transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, direction));
        float size = Mathf.Max(0.1f, stats.HitRadiusMultiplier) * (stats.Critical ? 1.35f : 1f);
        transform.localScale = Vector3.one * size;
        if (_trail != null) _trail.Clear();
    }

    private void TintTrail(Color color)
    {
        if (_trail == null || color == _trailTint) return;
        _trailTint = color;
        if (color == Color.white)
        {
            _trail.colorGradient = _trailBase;
            return;
        }
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                  new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = g;
    }

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    private void Update()
    {
        if (!GameManager.IsPlaying) return;

        transform.position += (Vector3)(_direction * (_stats.Speed * Time.deltaTime));
        _immune -= Time.deltaTime;

        _lifetime -= Time.deltaTime;
        if (_lifetime <= 0f) Release();
    }

    public void OnHit()
    {
        if (IsConsumed) return;

        if (_stats.Explosive) Explode();

        if (_pierceLeft > 0)
        {
            _pierceLeft--;
            _immune = PierceImmunity;
            return;
        }
        IsConsumed = true;
        Release();
    }

    private void Explode()
    {
        Vector2 pos = transform.position;
        EnemyCombatSystem.QueueExplosion(pos, _stats.ExplosionRadius, _stats.ExplosionDamage);
        GameFeel.Shake(0.08f, 0.12f);

        GameAssets a = GameAssets.Instance;
        if (a == null) return;
        VfxManager.PlayBurst(a.ExplosionBurst, pos, _stats.ExplosionRadius / 1.6f);
        VfxManager.Spawn(a.LevelUpRing, pos, new Color(0.5f, 0.9f, 1f, 0.9f), 0.3f, _stats.ExplosionRadius * 1.3f, 0.3f);
        AudioManager.Play(a.TimeStop, 0.35f, 0.08f, 0.1f, 1.8f);
    }

    // 풀에서 투사체를 꺼내거나 새로 만듦. prefab이 없으면 스프라이트만 가진 투사체를 코드로 생성
    public static Projectile Get(GameObject prefab, Sprite sprite, Color color)
    {
        Stack<Projectile> pool = PoolOf(prefab);
        Projectile p = null;
        while (pool.Count > 0 && p == null) p = pool.Pop();

        if (p != null) ReusedCount++;
        else
        {
            p = Create(prefab, sprite);
            CreatedCount++;
        }
        if (p._renderer != null)
        {
            if (prefab == null) p._renderer.sprite = sprite;
            p._renderer.color = color;
        }
        p.TintTrail(color);
        p.gameObject.SetActive(true);
        return p;
    }

    private static Stack<Projectile> PoolOf(GameObject prefab)
    {
        if (prefab == null) return _generatedPool;
        if (!_prefabPools.TryGetValue(prefab, out Stack<Projectile> pool))
            _prefabPools[prefab] = pool = new Stack<Projectile>();
        return pool;
    }

    private static Projectile Create(GameObject prefab, Sprite sprite)
    {
        if (_root == null) _root = new GameObject("Projectiles").transform;

        GameObject go;
        if (prefab != null) go = Instantiate(prefab, _root);
        else
        {
            go = new GameObject("Projectile");
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
        }
        if (!go.TryGetComponent(out Projectile p)) p = go.AddComponent<Projectile>();
        p._sourcePrefab = prefab;
        p._renderer = go.GetComponent<SpriteRenderer>();
        p._trail = go.GetComponent<TrailRenderer>();
        if (p._trail != null) p._trailBase = p._trail.colorGradient;
        return p;
    }

    // 비활성화하고 풀에 돌려놓음
    public void Release()
    {
        if (!gameObject.activeSelf) return;
        IsConsumed = true;
        gameObject.SetActive(false);
        PoolOf(_sourcePrefab).Push(this);
    }

    public static void DestroyAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            if (Active[i] != null) Active[i].Release();
        }
    }
}
