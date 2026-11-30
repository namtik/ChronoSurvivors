using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

// 공격과 적의 피격 판정, 접촉 피해, 처치 처리
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemySystem))]
public partial class EnemyCombatSystem : SystemBase
{
    public struct HitboxData
    {
        public float2 Position;
        public float Radius;
        public float Damage;     // 이번 프레임에 줄 피해
        public bool Persistent;  // 맞아도 사라지지 않는 판정 (칼날, 폭발)
        public bool Hit;
        public float2 Direction; // 넉백 방향
        public float Knockback;
        public float SlowDuration;
        public bool Critical;
        public int Source; // DamageSource
    }

    // 다음 판정에 처리할 폭발 요청
    private struct Explosion
    {
        public float2 Position;
        public float Radius;
        public float Damage;
        public int Source;
    }
    private static readonly List<Explosion> PendingExplosions = new List<Explosion>();
    // 판정 순서와 같은 순서의 투사체 목록 (처리 중 원본 목록이 바뀌어도 안전)
    private static readonly List<Projectile> ProjectileSnapshot = new List<Projectile>();

    // false면 모든 적이 모든 판정을 검사 (비교 측정용)
    public static bool UseSpatialGrid = true;
    private const float CellSize = 2f;
    // 적 판정 반경의 상한. 판정은 이만큼 넓혀서 격자에 등록
    private const float EnemyRadiusMargin = 1.5f;

    public static void QueueExplosion(UnityEngine.Vector2 position, float radius, float damage, DamageSource source = DamageSource.Explosion)
    {
        PendingExplosions.Add(new Explosion { Position = new float2(position.x, position.y), Radius = radius, Damage = damage, Source = (int)source });
    }

    protected override void OnCreate()
    {
        RequireForUpdate<EnemyTag>();
    }

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) { PendingExplosions.Clear(); return; }

        long probe = PerfProbe.Begin();
        float dt = SystemAPI.Time.DeltaTime;
        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;

        ProjectileSnapshot.Clear();
        ProjectileSnapshot.AddRange(Projectile.Active);
        var projectiles = ProjectileSnapshot;
        var areas = DamageArea.Active;
        int projectileCount = projectiles.Count;
        int areaStart = projectileCount;
        int explosionStart = areaStart + areas.Count;
        var hitboxes = new NativeArray<HitboxData>(explosionStart + PendingExplosions.Count, Allocator.TempJob);

        for (int i = 0; i < projectileCount; i++)
        {
            Projectile p = projectiles[i];
            hitboxes[i] = new HitboxData
            {
                Position = (UnityEngine.Vector2)p.transform.position,
                Radius = p.HitRadius,
                Damage = p.Damage,
                Hit = !p.CanHit,
                Direction = (UnityEngine.Vector2)p.Direction,
                Knockback = p.Knockback,
                SlowDuration = p.SlowDuration,
                Critical = p.Critical,
            };
        }
        for (int i = 0; i < areas.Count; i++)
        {
            DamageArea a = areas[i];
            hitboxes[areaStart + i] = new HitboxData
            {
                Position = (UnityEngine.Vector2)a.transform.position,
                Radius = a.Radius,
                Damage = a.DamagePerSecond * dt,
                Persistent = true,
                Source = (int)a.Source,
            };
        }
        for (int i = 0; i < PendingExplosions.Count; i++)
        {
            Explosion e = PendingExplosions[i];
            hitboxes[explosionStart + i] = new HitboxData { Position = e.Position, Radius = e.Radius, Damage = e.Damage, Persistent = true, Source = e.Source };
        }
        PendingExplosions.Clear();
        PerfProbe.Add("hitboxes", hitboxes.Length);

        var gridEntries = new NativeList<int2>(hitboxes.Length * 4, Allocator.TempJob);
        var gridCells = new NativeParallelHashMap<int, int2>(math.max(1, hitboxes.Length * 4), Allocator.TempJob);
        if (UseSpatialGrid)
        {
            long gridProbe = PerfProbe.Begin();
            new BuildGridJob
            {
                Hitboxes = hitboxes,
                CellSize = CellSize,
                Margin = EnemyRadiusMargin,
                Entries = gridEntries,
                Cells = gridCells,
            }.Run();
            PerfProbe.End("grid", gridProbe);
        }

        bool dropGems = SystemAPI.TryGetSingleton(out ExpDropConfig drop);

        var ecb = new EntityCommandBuffer(Allocator.TempJob);
        var contactDamage = new NativeReference<float>(0f, Allocator.TempJob);
        var kills = new NativeReference<int>(0, Allocator.TempJob);
        var sourceDamage = new NativeArray<float>(DamageStats.SourceCount, Allocator.TempJob);
        var hitPositions = new NativeList<float4>(16, Allocator.TempJob); // x, y, 피해, 치명타(1)
        var killPositions = new NativeList<float3>(16, Allocator.TempJob); // x, y, 포탑이면 1

        var pp = player.transform.position;
        Dependency = new EnemyCombatJob
        {
            Hitboxes = hitboxes,
            UseGrid = UseSpatialGrid,
            CellSize = CellSize,
            GridEntries = gridEntries.AsArray(),
            GridCells = gridCells,
            PlayerPosition = new float2(pp.x, pp.y),
            PlayerRadius = player.HitRadius,
            DeltaTime = dt,
            ContactScale = math.saturate(timeScale),
            DropGems = dropGems,
            GemPrefab = dropGems ? drop.GemPrefab : Entity.Null,
            Ecb = ecb,
            ContactDamage = contactDamage,
            Turrets = GetComponentLookup<EnemyTurret>(true),
            SourceDamage = sourceDamage,
            Kills = kills,
            HitPositions = hitPositions,
            KillPositions = killPositions,
        }.Schedule(Dependency);
        Dependency.Complete();

        ecb.Playback(EntityManager);

        for (int i = 0; i < projectileCount; i++)
        {
            Projectile p = projectiles[i];
            if (hitboxes[i].Hit && p != null && p.CanHit) p.OnHit();
        }
        for (int i = 0; i < DamageStats.SourceCount; i++) DamageStats.Add(i, sourceDamage[i]);
        float damage = contactDamage.Value;
        int killCount = kills.Value;
        PlayCombatFeedback(hitPositions, killPositions);

        ecb.Dispose();
        hitboxes.Dispose();
        gridEntries.Dispose();
        gridCells.Dispose();
        contactDamage.Dispose();
        kills.Dispose();
        sourceDamage.Dispose();
        hitPositions.Dispose();
        killPositions.Dispose();

        if (killCount > 0 && GameManager.Instance != null) GameManager.Instance.AddKills(killCount);
        if (damage > 0f) player.TakeDamage(damage);
        PerfProbe.End("combat", probe);
    }

    private static int CellKey(int2 cell) => (int)math.hash(cell);

    private static int2 CellOf(float2 position, float cellSize) => (int2)math.floor(position / cellSize);

    // 판정을 겹치는 격자 칸마다 등록하고, 칸별로 (시작 위치, 개수)를 만든 균일 격자
    [BurstCompile]
    struct BuildGridJob : IJob
    {
        [ReadOnly] public NativeArray<HitboxData> Hitboxes;
        public float CellSize;
        public float Margin;
        public NativeList<int2> Entries;               // x: 칸 키, y: 판정 번호
        public NativeParallelHashMap<int, int2> Cells; // 칸 키 -> (시작 위치, 개수)

        public void Execute()
        {
            for (int i = 0; i < Hitboxes.Length; i++)
            {
                HitboxData h = Hitboxes[i];
                float r = h.Radius + Margin;
                int2 min = CellOf(h.Position - r, CellSize);
                int2 max = CellOf(h.Position + r, CellSize);
                for (int y = min.y; y <= max.y; y++)
                    for (int x = min.x; x <= max.x; x++)
                        Entries.Add(new int2(CellKey(new int2(x, y)), i));
            }

            Entries.Sort(new EntryComparer());

            int start = 0;
            for (int i = 1; i <= Entries.Length; i++)
            {
                if (i < Entries.Length && Entries[i].x == Entries[start].x) continue;
                Cells.TryAdd(Entries[start].x, new int2(start, i - start));
                start = i;
            }
        }
    }

    struct EntryComparer : IComparer<int2>
    {
        public int Compare(int2 a, int2 b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
    }

    private static void PlayCombatFeedback(NativeList<float4> hits, NativeList<float3> killed)
    {
        GameAssets assets = GameAssets.Instance;
        if (assets == null) return;

        EcsViewConfig view = EcsViewConfig.Instance;
        bool hasDeathAnim = view != null && view.EnemyDeathFrames != null && view.EnemyDeathFrames.Length > 0;
        float playerX = PlayerController.Instance != null ? PlayerController.Instance.transform.position.x : 0f;

        int killFx = math.min(killed.Length, 24);
        for (int i = 0; i < killFx; i++)
        {
            var p = new UnityEngine.Vector3(killed[i].x, killed[i].y, 0f);
            bool turret = killed[i].z > 0.5f && view != null && view.TurretDeathFrames != null && view.TurretDeathFrames.Length > 0;
            if (turret)
                VfxManager.SpawnSequence(view.TurretDeathFrames, p, view.EnemyDeathFrameTime, view.EnemyCorpseHold,
                    view.EnemyCorpseFade, playerX < p.x, view.EnemySortingOrder - 1);
            else if (hasDeathAnim)
                VfxManager.SpawnSequence(view.EnemyDeathFrames, p, view.EnemyDeathFrameTime, view.EnemyCorpseHold,
                    view.EnemyCorpseFade, playerX < p.x, view.EnemySortingOrder - 1);
            else
                VfxManager.Spawn(assets.DeathSmoke, p, new UnityEngine.Color(0.75f, 0.75f, 0.85f, 0.8f), 0.25f, 0.6f, 0.35f, 60f);
            VfxManager.PlayBurst(assets.DeathBurst, p + new UnityEngine.Vector3(0f, 0.3f, 0f), turret ? 1.4f : 1f);
        }
        int hitFx = math.min(hits.Length, 24);
        for (int i = 0; i < hitFx; i++)
        {
            var p = new UnityEngine.Vector3(hits[i].x, hits[i].y, 0f);
            VfxManager.Spawn(assets.HitSpark, p, new UnityEngine.Color(1f, 0.95f, 0.7f, 1f), 0.15f, 0.3f, 0.12f);
            if (i < 8) VfxManager.PlayBurst(assets.HitBurst, p);
            GameFeel.DamageNumber(p, hits[i].z, hits[i].w > 0.5f);
        }

        if (killed.Length > 0) AudioManager.Play(assets.EnemyDeath, 0.45f, 0.06f);
        else if (hits.Length > 0) AudioManager.Play(assets.EnemyHit, 0.3f, 0.08f);
    }

    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    partial struct EnemyCombatJob : IJobEntity
    {
        public NativeArray<HitboxData> Hitboxes;
        public bool UseGrid;
        public float CellSize;
        [ReadOnly] public NativeArray<int2> GridEntries;
        [ReadOnly] public NativeParallelHashMap<int, int2> GridCells;
        public float2 PlayerPosition;
        public float PlayerRadius;
        public float DeltaTime;
        public float ContactScale;
        public bool DropGems;
        public Entity GemPrefab;
        public EntityCommandBuffer Ecb;
        public NativeReference<float> ContactDamage;
        public NativeReference<int> Kills;
        public NativeList<float4> HitPositions;
        public NativeList<float3> KillPositions;
        [ReadOnly] public ComponentLookup<EnemyTurret> Turrets;
        public NativeArray<float> SourceDamage;

        void Execute(Entity entity, ref EnemyHealth health, ref LocalTransform transform, ref EnemySlow slow, ref EnemyHitFlash flash, in EnemyCombat combat)
        {
            float2 pos = transform.Position.xy;

            if (UseGrid)
            {
                if (GridCells.TryGetValue(CellKey(CellOf(pos, CellSize)), out int2 range))
                {
                    for (int n = 0; n < range.y; n++)
                        if (TryHit(GridEntries[range.x + n].y, ref health, ref transform, ref slow, ref flash, combat, ref pos)) break;
                }
            }
            else
            {
                for (int i = 0; i < Hitboxes.Length; i++)
                    if (TryHit(i, ref health, ref transform, ref slow, ref flash, combat, ref pos)) break;
            }

            if (health.Value <= 0f)
            {
                Ecb.DestroyEntity(entity);
                Kills.Value += 1;
                KillPositions.Add(new float3(pos, Turrets.HasComponent(entity) ? 1f : 0f));

                if (DropGems && combat.ExpValue > 0)
                {
                    Entity gem = Ecb.Instantiate(GemPrefab);
                    Ecb.SetComponent(gem, LocalTransform.FromPosition(new float3(pos, 0f)));
                    Ecb.SetComponent(gem, new ExpGem { Value = combat.ExpValue });
                }
                return;
            }

            if (ContactScale > 0f)
            {
                float r = PlayerRadius + combat.HitRadius;
                if (math.distancesq(pos, PlayerPosition) <= r * r)
                    ContactDamage.Value += combat.ContactDamagePerSecond * DeltaTime * ContactScale;
            }
        }

        // 처치되어 더 검사할 필요가 없으면 true
        bool TryHit(int i, ref EnemyHealth health, ref LocalTransform transform, ref EnemySlow slow, ref EnemyHitFlash flash, in EnemyCombat combat, ref float2 pos)
        {
            HitboxData h = Hitboxes[i];
            if (h.Hit) return false;

            float r = h.Radius + combat.HitRadius;
            if (math.distancesq(pos, h.Position) > r * r) return false;

            SourceDamage[h.Source] += math.min(h.Damage, math.max(0f, health.Value));
            health.Value -= h.Damage;
            if (!h.Persistent)
            {
                h.Hit = true;
                Hitboxes[i] = h;
                HitPositions.Add(new float4(pos, h.Damage, h.Critical ? 1f : 0f));
                flash.Remaining = EnemyHitFlash.Duration;

                if (h.Knockback > 0f && combat.KnockbackTaken > 0f)
                {
                    transform.Position.xy += h.Direction * h.Knockback * combat.KnockbackTaken;
                    pos = transform.Position.xy;
                }
                if (h.SlowDuration > 0f) slow.Remaining = math.max(slow.Remaining, h.SlowDuration);
            }
            return health.Value <= 0f;
        }
    }
}
