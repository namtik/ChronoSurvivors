using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// MonoBehaviour에서 ECS World에 접근하는 헬퍼
public static class EcsBridge
{
    private static bool TryGetEntityManager(out EntityManager em)
    {
        World world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
        {
            em = default;
            return false;
        }
        em = world.EntityManager;
        return true;
    }

    public static void DisableSpawning()
    {
        if (!TryGetEntityManager(out EntityManager em)) return;

        using (EntityQuery spawners = em.CreateEntityQuery(ComponentType.ReadWrite<EnemySpawner>()))
        using (NativeArray<Entity> entities = spawners.ToEntityArray(Allocator.Temp))
        {
            foreach (Entity e in entities)
            {
                EnemySpawner s = em.GetComponentData<EnemySpawner>(e);
                s.MaxEnemies = 0;
                em.SetComponentData(e, s);
            }
        }
    }

    public static void DestroyEnemies()
    {
        if (!TryGetEntityManager(out EntityManager em)) return;
        using (EntityQuery enemies = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyTag>()))
        {
            em.DestroyEntity(enemies);
        }
        using (EntityQuery bullets = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyBullet>()))
        {
            em.DestroyEntity(bullets);
        }
    }

    // 날아가는 적 탄 위치 목록 (테스트용)
    public static void GetBulletPositions(System.Collections.Generic.List<float2> into)
    {
        into.Clear();
        if (!TryGetEntityManager(out EntityManager em)) return;
        using (EntityQuery q = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyBullet>(), ComponentType.ReadOnly<LocalTransform>()))
        using (NativeArray<LocalTransform> list = q.ToComponentDataArray<LocalTransform>(Allocator.Temp))
        {
            foreach (LocalTransform t in list) into.Add(t.Position.xy);
        }
    }

    // 원거리 적을 바로 배치 (테스트용)
    public static bool SpawnTurret(float2 position)
    {
        if (!TryGetEntityManager(out EntityManager em)) return false;

        Entity prefab;
        using (EntityQuery spawners = em.CreateEntityQuery(ComponentType.ReadOnly<EnemySpawner>()))
        using (NativeArray<EnemySpawner> list = spawners.ToComponentDataArray<EnemySpawner>(Allocator.Temp))
        {
            if (list.Length == 0) return false;
            prefab = list[0].Prefab;
        }

        var ecb = new EntityCommandBuffer(Allocator.Temp);
        EnemySpawnSystem.SpawnTurret(ecb, prefab, new float3(position, 0f), 0.3f);
        ecb.Playback(em);
        ecb.Dispose();
        return true;
    }

    // 원 안에 고르게 배치한, 움직이지 않고 죽지 않는 적 (벤치마크용)
    public static int SpawnStaticEnemies(int count, float2 center, float radius, uint seed)
    {
        if (!TryGetEntityManager(out EntityManager em)) return 0;

        Entity prefab;
        using (EntityQuery spawners = em.CreateEntityQuery(ComponentType.ReadOnly<EnemySpawner>()))
        using (NativeArray<EnemySpawner> list = spawners.ToComponentDataArray<EnemySpawner>(Allocator.Temp))
        {
            if (list.Length == 0) return 0;
            prefab = list[0].Prefab;
        }

        var random = Random.CreateFromIndex(seed);
        using (NativeArray<Entity> spawned = em.Instantiate(prefab, count, Allocator.Temp))
        {
            foreach (Entity e in spawned)
            {
                float2 p = center + random.NextFloat2Direction() * radius * math.sqrt(random.NextFloat());
                em.SetComponentData(e, LocalTransform.FromPosition(new float3(p, 0f)));
                em.SetComponentData(e, new EnemyHealth { Value = 1e9f, Max = 1e9f });
                em.SetComponentData(e, new EnemyMoveSpeed { Value = 0f, BaseValue = 0f });
            }
        }
        return count;
    }

    public static bool SpawnBoss(int wave, float2 position, float maxHp, float scale, float hitRadius, float contactDps, float moveSpeed, int expValue)
    {
        if (!TryGetEntityManager(out EntityManager em)) return false;

        Entity prefab;
        using (EntityQuery spawners = em.CreateEntityQuery(ComponentType.ReadOnly<EnemySpawner>()))
        using (NativeArray<EnemySpawner> list = spawners.ToComponentDataArray<EnemySpawner>(Allocator.Temp))
        {
            if (list.Length == 0) return false;
            prefab = list[0].Prefab;
        }

        Entity e = em.Instantiate(prefab);
        em.SetComponentData(e, LocalTransform.FromPositionRotationScale(new float3(position, 0f), quaternion.identity, scale));
        em.SetComponentData(e, new EnemyHealth { Value = maxHp, Max = maxHp });
        em.SetComponentData(e, new EnemyMoveSpeed { Value = moveSpeed, BaseValue = moveSpeed });
        em.SetComponentData(e, new EnemyCombat { ContactDamagePerSecond = contactDps, HitRadius = hitRadius, ExpValue = expValue, KnockbackTaken = 0f });
        em.AddComponentData(e, new EnemyBoss { Wave = wave, ChargeTimer = BossSystem.ChargeInterval });
        return true;
    }

    // 살아 있는 보스가 있으면 체력과 차수를 돌려줌
    public static bool TryGetBoss(out float hp, out float maxHp, out int wave)
    {
        hp = maxHp = 0f;
        wave = 0;
        if (!TryGetEntityManager(out EntityManager em)) return false;

        using (EntityQuery q = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyBoss>(), ComponentType.ReadOnly<EnemyHealth>()))
        using (NativeArray<EnemyHealth> healths = q.ToComponentDataArray<EnemyHealth>(Allocator.Temp))
        using (NativeArray<EnemyBoss> bosses = q.ToComponentDataArray<EnemyBoss>(Allocator.Temp))
        {
            if (healths.Length == 0) return false;
            hp = math.max(0f, healths[0].Value);
            maxHp = healths[0].Max;
            wave = bosses[0].Wave;
            return true;
        }
    }

    public static void ResetWorld()
    {
        if (!TryGetEntityManager(out EntityManager em)) return;

        using (EntityQuery enemies = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyTag>()))
        {
            em.DestroyEntity(enemies);
        }

        using (EntityQuery gems = em.CreateEntityQuery(ComponentType.ReadOnly<ExpGem>()))
        {
            em.DestroyEntity(gems);
        }

        using (EntityQuery bullets = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyBullet>()))
        {
            em.DestroyEntity(bullets);
        }

        using (EntityQuery spawners = em.CreateEntityQuery(ComponentType.ReadWrite<EnemySpawner>()))
        using (NativeArray<Entity> entities = spawners.ToEntityArray(Allocator.Temp))
        {
            foreach (Entity e in entities)
            {
                EnemySpawner s = em.GetComponentData<EnemySpawner>(e);
                s.Timer = 0f;
                s.Elapsed = 0f;
                em.SetComponentData(e, s);
            }
        }
    }
}
