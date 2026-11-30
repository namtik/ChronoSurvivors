using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// 원거리 적(뻐꾸기 시계 포탑)의 조준 사격과 멀리 남겨진 포탑 정리
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemySystem))]
public partial class TurretSystem : SystemBase
{
    public const float FirstSpawnTime = 40f;
    public const float SpawnInterval = 8f;
    public const float MinSpawnInterval = 4f;
    public const int MaxTurrets = 10;
    public const float MaxHp = 45f;
    public const float HitRadius = 0.7f;
    public const float Range = 9f;
    public const float FireInterval = 2.6f;
    public const float AttackAnimTime = 0.3f;
    public const float BulletSpeed = 4.5f;
    public const float BulletDamage = 12f;
    public const float BulletLife = 4f;
    public const float BulletRadius = 0.22f;
    public const float DespawnDistance = 24f;

    public static int Fired; // 누적 발사 수 (테스트 확인용)

    private static readonly float2 MuzzleOffset = new float2(0f, 0.55f);

    protected override void OnCreate() => RequireForUpdate<EnemyTurret>();

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;
        float dt = SystemAPI.Time.DeltaTime * timeScale;
        var target = new float2(player.transform.position.x, player.transform.position.y);

        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (turret, transform, entity) in SystemAPI.Query<RefRW<EnemyTurret>, RefRO<LocalTransform>>().WithEntityAccess())
        {
            float2 pos = transform.ValueRO.Position.xy;
            if (math.distancesq(pos, target) > DespawnDistance * DespawnDistance)
            {
                ecb.DestroyEntity(entity);
                continue;
            }

            ref EnemyTurret t = ref turret.ValueRW;
            t.AttackAnim = math.max(0f, t.AttackAnim - dt);
            t.FireTimer -= dt;
            if (dt <= 0f || t.FireTimer > 0f || math.distancesq(pos, target) > Range * Range) continue;

            t.FireTimer = FireInterval;
            t.AttackAnim = AttackAnimTime;
            float2 muzzle = pos + MuzzleOffset;
            float2 dir = math.normalizesafe(target - muzzle, new float2(1f, 0f));

            Entity bullet = ecb.CreateEntity();
            ecb.AddComponent(bullet, LocalTransform.FromPosition(new float3(muzzle, 0f)));
            ecb.AddComponent(bullet, new EnemyBullet { Velocity = dir * BulletSpeed, Life = BulletLife, Damage = BulletDamage, Radius = BulletRadius });
            Fired++;
        }
        ecb.Playback(EntityManager);
        ecb.Dispose();
    }
}
