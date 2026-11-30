using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

// ECS 엔티티(적, 경험치 보석) 중 화면에 보이는 것만 풀링된 SpriteRenderer로 그리는 시스템
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial class EcsSpriteRenderSystem : SystemBase
{
    // false면 화면 밖 엔티티도 모두 그림 (비교 측정용)
    public static bool UseCulling = true;
    // 화면 경계 밖으로 더 그리는 여유 (스프라이트 크기보다 크게)
    private const float CullMargin = 3f;

    private EcsViewConfig _config;
    private SpriteViewPool _enemyViews;
    private SpriteViewPool _gemViews;
    private SpriteViewPool _bulletViews;
    private const int BulletSortingOrder = 5;
    private float _animClock;

    private static readonly Color HitFlashColor = new Color(1f, 0.45f, 0.45f);
    private static readonly Color[] BossTints = { new Color(0.85f, 0.75f, 1f), new Color(1f, 0.7f, 0.55f) };

    private struct VisibleSprite
    {
        public float3 Position;
        public int Id;
        public float Scale;
        public bool Flash;
        public int BossWave; // 0이면 일반 적
        public bool Turret;
        public float Attack;  // 포탑 발사 연출 남은 시간
    }

    protected override void OnUpdate()
    {
        if (_config == null)
        {
            _config = Resources.Load<EcsViewConfig>(EcsViewConfig.ResourcePath);
            if (_config == null) return;
            _enemyViews = new SpriteViewPool("Enemy Views", _config.EnemySortingOrder);
            _gemViews = new SpriteViewPool("Exp Gem Views", _config.GemSortingOrder);
            _bulletViews = new SpriteViewPool("Enemy Bullet Views", BulletSortingOrder);
        }

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;
        if (GameManager.IsPlaying) _animClock += SystemAPI.Time.DeltaTime * timeScale;

        PlayerController player = PlayerController.Instance;
        float playerX = player != null ? player.transform.position.x : 0f;

        long probe = PerfProbe.Begin();
        float4 bounds = default;
        bool cull = UseCulling && TryGetViewBounds(out bounds);

        var enemies = new NativeList<VisibleSprite>(256, Allocator.TempJob);
        var gems = new NativeList<VisibleSprite>(64, Allocator.TempJob);
        var bullets = new NativeList<VisibleSprite>(32, Allocator.TempJob);
        new CollectEnemiesJob { Cull = cull, Bounds = bounds, Output = enemies }.Run();
        new CollectBossesJob { Cull = cull, Bounds = bounds, Output = enemies }.Run();
        new CollectTurretsJob { Cull = cull, Bounds = bounds, Output = enemies }.Run();
        new CollectBulletsJob { Cull = cull, Bounds = bounds, Output = bullets }.Run();
        new CollectGemsJob { Cull = cull, Bounds = bounds, Output = gems }.Run();

        DrawEnemies(enemies, playerX);
        DrawGems(gems);
        DrawBullets(bullets);
        PerfProbe.Add("visible", enemies.Length);

        enemies.Dispose();
        gems.Dispose();
        bullets.Dispose();
        PerfProbe.End("render", probe);
    }

    // 카메라가 보는 영역 (minX, minY, maxX, maxY)
    private static bool TryGetViewBounds(out float4 bounds)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            bounds = default;
            return false;
        }

        Vector3 c = cam.transform.position;
        float halfH = cam.orthographicSize + CullMargin;
        float halfW = cam.orthographicSize * cam.aspect + CullMargin;
        bounds = new float4(c.x - halfW, c.y - halfH, c.x + halfW, c.y + halfH);
        return true;
    }

    private static bool Inside(float3 p, float4 b) => p.x >= b.x && p.y >= b.y && p.x <= b.z && p.y <= b.w;

    private void DrawEnemies(NativeList<VisibleSprite> visible, float playerX)
    {
        Sprite[] frames = _config.EnemyRunFrames;
        bool animate = frames != null && frames.Length > 0;

        for (int i = 0; i < visible.Length; i++)
        {
            VisibleSprite v = visible[i];
            SpriteRenderer sr = _enemyViews.Get(i);
            float bob = v.Turret ? 0f : Mathf.Abs(Mathf.Sin(_animClock * 9f + v.Id * 0.7f)) * 0.05f * v.Scale;
            sr.transform.position = new Vector3(v.Position.x, v.Position.y + bob, 0f);
            sr.transform.localScale = new Vector3(v.Scale, v.Scale, 1f);
            sr.flipX = playerX < v.Position.x;
            Color tint = v.BossWave > 0 ? BossTints[Mathf.Min(v.BossWave, BossTints.Length) - 1] : Color.white;
            sr.color = v.Flash ? HitFlashColor : tint;

            if (v.Turret)
            {
                sr.sprite = TurretFrame(v);
            }
            else if (animate)
            {
                float t = _animClock + (v.Id % 7) * 0.11f;
                sr.sprite = frames[(int)(t * _config.EnemyAnimFps) % frames.Length];
            }
        }
        _enemyViews.EndFrame(visible.Length);
    }

    private Sprite TurretFrame(VisibleSprite v)
    {
        Sprite[] attack = _config.TurretAttackFrames;
        if (v.Attack > 0f && attack != null && attack.Length > 0)
        {
            float progress = 1f - v.Attack / TurretSystem.AttackAnimTime;
            return attack[Mathf.Clamp((int)(progress * attack.Length), 0, attack.Length - 1)];
        }
        Sprite[] idle = _config.TurretIdleFrames;
        if (idle == null || idle.Length == 0) return null;
        float t = _animClock + (v.Id % 5) * 0.13f;
        return idle[(int)(t * _config.TurretIdleFps) % idle.Length];
    }

    private void DrawBullets(NativeList<VisibleSprite> visible)
    {
        float scale = _config.EnemyBulletScale;
        float pulse = 1f + Mathf.Sin(UnityEngine.Time.time * 14f) * 0.1f;
        for (int i = 0; i < visible.Length; i++)
        {
            SpriteRenderer sr = _bulletViews.Get(i);
            sr.transform.position = new Vector3(visible[i].Position.x, visible[i].Position.y, 0f);
            sr.transform.localScale = Vector3.one * (scale * pulse);
            if (sr.sprite != _config.EnemyBulletSprite) sr.sprite = _config.EnemyBulletSprite;
        }
        _bulletViews.EndFrame(visible.Length);
    }

    private void DrawGems(NativeList<VisibleSprite> visible)
    {
        for (int i = 0; i < visible.Length; i++)
        {
            VisibleSprite v = visible[i];
            SpriteRenderer sr = _gemViews.Get(i);
            float bob = Mathf.Sin(UnityEngine.Time.time * 3f + v.Id * 0.9f) * 0.06f;
            sr.transform.position = new Vector3(v.Position.x, v.Position.y + bob, 0f);
            if (sr.sprite != _config.GemSprite) sr.sprite = _config.GemSprite;
        }
        _gemViews.EndFrame(visible.Length);
    }

    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    [WithNone(typeof(EnemyBoss), typeof(EnemyTurret))]
    partial struct CollectEnemiesJob : IJobEntity
    {
        public bool Cull;
        public float4 Bounds;
        public NativeList<VisibleSprite> Output;

        void Execute(Entity entity, in LocalTransform transform, in EnemyHitFlash flash)
        {
            if (Cull && !Inside(transform.Position, Bounds)) return;
            Output.Add(new VisibleSprite { Position = transform.Position, Id = entity.Index, Scale = transform.Scale, Flash = flash.Remaining > 0f });
        }
    }

    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    partial struct CollectTurretsJob : IJobEntity
    {
        public bool Cull;
        public float4 Bounds;
        public NativeList<VisibleSprite> Output;

        void Execute(Entity entity, in LocalTransform transform, in EnemyHitFlash flash, in EnemyTurret turret)
        {
            if (Cull && !Inside(transform.Position, Bounds)) return;
            Output.Add(new VisibleSprite { Position = transform.Position, Id = entity.Index, Scale = transform.Scale,
                Flash = flash.Remaining > 0f, Turret = true, Attack = turret.AttackAnim });
        }
    }

    [BurstCompile]
    partial struct CollectBulletsJob : IJobEntity
    {
        public bool Cull;
        public float4 Bounds;
        public NativeList<VisibleSprite> Output;

        void Execute(Entity entity, in LocalTransform transform, in EnemyBullet bullet)
        {
            if (Cull && !Inside(transform.Position, Bounds)) return;
            Output.Add(new VisibleSprite { Position = transform.Position, Id = entity.Index, Scale = 1f });
        }
    }

    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    partial struct CollectBossesJob : IJobEntity
    {
        public bool Cull;
        public float4 Bounds;
        public NativeList<VisibleSprite> Output;

        void Execute(Entity entity, in LocalTransform transform, in EnemyHitFlash flash, in EnemyBoss boss)
        {
            if (Cull && !Inside(transform.Position, Bounds)) return;
            Output.Add(new VisibleSprite { Position = transform.Position, Id = entity.Index, Scale = transform.Scale, Flash = flash.Remaining > 0f, BossWave = boss.Wave });
        }
    }

    [BurstCompile]
    [WithAll(typeof(ExpGem))]
    partial struct CollectGemsJob : IJobEntity
    {
        public bool Cull;
        public float4 Bounds;
        public NativeList<VisibleSprite> Output;

        void Execute(Entity entity, in LocalTransform transform)
        {
            if (Cull && !Inside(transform.Position, Bounds)) return;
            Output.Add(new VisibleSprite { Position = transform.Position, Id = entity.Index, Scale = 1f });
        }
    }

    // SpriteRenderer 재사용 풀
    private class SpriteViewPool
    {
        private readonly Transform _root;
        private readonly int _sortingOrder;
        private readonly List<SpriteRenderer> _items = new List<SpriteRenderer>();
        private int _activeCount;

        public SpriteViewPool(string name, int sortingOrder)
        {
            _root = new GameObject(name).transform;
            _sortingOrder = sortingOrder;
        }

        public SpriteRenderer Get(int index)
        {
            while (_items.Count <= index)
            {
                var go = new GameObject("View");
                go.transform.SetParent(_root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = _sortingOrder;
                sr.enabled = false;
                _items.Add(sr);
            }

            SpriteRenderer item = _items[index];
            if (!item.enabled) item.enabled = true;
            return item;
        }

        public void EndFrame(int usedCount)
        {
            for (int i = usedCount; i < _activeCount; i++)
                _items[i].enabled = false;
            _activeCount = usedCount;
        }
    }
}
