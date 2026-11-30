using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// 적 탄의 이동과 플레이어 피격. 시간 배율을 따르므로 시간 정지 중에는 공중에 멈춤
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TurretSystem))]
public partial class EnemyBulletSystem : SystemBase
{
    protected override void OnCreate() => RequireForUpdate<EnemyBullet>();

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;
        float dt = SystemAPI.Time.DeltaTime * timeScale;
        var target = new float2(player.transform.position.x, player.transform.position.y);
        float playerRadius = player.HitRadius;
        float damage = 0f;

        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (bullet, transform, entity) in SystemAPI.Query<RefRW<EnemyBullet>, RefRW<LocalTransform>>().WithEntityAccess())
        {
            ref EnemyBullet b = ref bullet.ValueRW;
            ref LocalTransform tr = ref transform.ValueRW;
            tr.Position.xy += b.Velocity * dt;
            b.Life -= dt;

            float r = b.Radius + playerRadius;
            if (math.distancesq(tr.Position.xy, target) <= r * r)
            {
                damage += b.Damage;
                ecb.DestroyEntity(entity);
            }
            else if (b.Life <= 0f)
            {
                ecb.DestroyEntity(entity);
            }
        }
        ecb.Playback(EntityManager);
        ecb.Dispose();

        if (damage > 0f) player.TakeDamage(damage);
    }
}
