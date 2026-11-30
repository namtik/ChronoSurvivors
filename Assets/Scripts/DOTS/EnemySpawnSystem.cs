using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

// 플레이어 주변 화면 밖에 적을 주기적으로 스폰
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(EnemySystem))]
public partial class EnemySpawnSystem : SystemBase
{
    private Random _random;
    private EntityQuery _enemyQuery;
    private EntityQuery _turretQuery;
    private float _turretTimer;

    protected override void OnCreate()
    {
        RequireForUpdate<EnemySpawner>();
        _random = Random.CreateFromIndex((uint)System.Environment.TickCount);
        _enemyQuery = GetEntityQuery(ComponentType.ReadOnly<EnemyTag>());
        _turretQuery = GetEntityQuery(ComponentType.ReadOnly<EnemyTurret>());
    }

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;
        if (timeScale <= 0.001f) return;

        float dt = SystemAPI.Time.DeltaTime * timeScale;
        float3 center = new float3(player.transform.position.x, player.transform.position.y, 0f);
        int alive = _enemyQuery.CalculateEntityCount();

        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (RefRW<EnemySpawner> spawnerRef in SystemAPI.Query<RefRW<EnemySpawner>>())
        {
            ref EnemySpawner s = ref spawnerRef.ValueRW;
            s.Elapsed += dt;
            if (TrySpawnTurret(s, center, alive, dt, ecb)) alive++;
            s.Timer -= dt;
            if (s.Timer > 0f) continue;
            s.Timer = s.Interval;

            int count = s.CountPerWave + (int)(s.Elapsed / s.RampUpSeconds);
            count = math.min(count, s.MaxEnemies - alive);

            for (int i = 0; i < count; i++)
            {
                float angle = _random.NextFloat(0f, math.PI * 2f);
                float radius = s.Radius + _random.NextFloat(0f, 2f);
                float3 pos = center + new float3(math.cos(angle), math.sin(angle), 0f) * radius;

                Entity e = ecb.Instantiate(s.Prefab);
                ecb.SetComponent(e, LocalTransform.FromPosition(pos));
            }
            alive += math.max(0, count);
        }

        ecb.Playback(EntityManager);
        ecb.Dispose();
    }

    // 일정 시간이 지나면 화면 가장자리 근처에 원거리 적을 하나씩 배치
    private bool TrySpawnTurret(in EnemySpawner s, float3 center, int alive, float dt, EntityCommandBuffer ecb)
    {
        if (s.Elapsed < 1f) _turretTimer = 0f;
        if (s.Elapsed < TurretSystem.FirstSpawnTime || alive >= s.MaxEnemies) return false;

        _turretTimer -= dt;
        if (_turretTimer > 0f) return false;
        _turretTimer = math.max(TurretSystem.MinSpawnInterval, TurretSystem.SpawnInterval - s.Elapsed / 60f * 0.6f);

        int cap = math.min(TurretSystem.MaxTurrets, 2 + (int)(s.Elapsed / 60f));
        if (_turretQuery.CalculateEntityCount() >= cap) return false;

        float angle = _random.NextFloat(0f, math.PI * 2f);
        float radius = _random.NextFloat(8f, 10f);
        float3 pos = center + new float3(math.cos(angle), math.sin(angle), 0f) * radius;
        SpawnTurret(ecb, s.Prefab, pos, 1.2f);
        return true;
    }

    public static void SpawnTurret(EntityCommandBuffer ecb, Entity prefab, float3 pos, float firstShotDelay)
    {
        Entity e = ecb.Instantiate(prefab);
        ecb.SetComponent(e, LocalTransform.FromPosition(pos));
        ecb.SetComponent(e, new EnemyHealth { Value = TurretSystem.MaxHp, Max = TurretSystem.MaxHp });
        ecb.SetComponent(e, new EnemyMoveSpeed { Value = 0f, BaseValue = 0f });
        ecb.SetComponent(e, new EnemyCombat { ContactDamagePerSecond = 6f, HitRadius = TurretSystem.HitRadius, ExpValue = 3, KnockbackTaken = 0f });
        ecb.AddComponent(e, new EnemyTurret { FireTimer = firstShotDelay });
    }
}
