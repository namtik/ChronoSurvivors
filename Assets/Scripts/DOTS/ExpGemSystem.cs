using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// 경험치 보석 흡수와 획득 처리
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyCombatSystem))]
public partial class ExpGemSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<ExpGem>();
    }

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        var ecb = new EntityCommandBuffer(Allocator.TempJob);
        var exp = new NativeReference<int>(0, Allocator.TempJob);
        var pp = player.transform.position;

        Dependency = new ExpGemJob
        {
            PlayerPosition = new float3(pp.x, pp.y, 0f),
            MagnetRadiusSq = player.MagnetRadius * player.MagnetRadius,
            PickupRadiusSq = player.PickupRadius * player.PickupRadius,
            DeltaTime = SystemAPI.Time.DeltaTime,
            Ecb = ecb,
            Exp = exp,
        }.Schedule(Dependency);
        Dependency.Complete();

        ecb.Playback(EntityManager);
        int gained = exp.Value;
        ecb.Dispose();
        exp.Dispose();

        if (gained > 0)
        {
            if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.ExpPickup, 0.25f, 0.05f, 0.1f);
            if (UpgradeManager.Instance != null) UpgradeManager.Instance.AddExp(player.ScaleExp(gained));
        }
    }

    [BurstCompile]
    partial struct ExpGemJob : IJobEntity
    {
        public float3 PlayerPosition;
        public float MagnetRadiusSq;
        public float PickupRadiusSq;
        public float DeltaTime;
        public EntityCommandBuffer Ecb;
        public NativeReference<int> Exp;

        void Execute(Entity entity, ref LocalTransform transform, ref ExpGem gem)
        {
            float3 toPlayer = PlayerPosition - transform.Position;
            toPlayer.z = 0f;
            float distSq = math.lengthsq(toPlayer);

            if (distSq <= PickupRadiusSq)
            {
                Exp.Value += gem.Value;
                Ecb.DestroyEntity(entity);
                return;
            }

            if (!gem.Attracted && distSq <= MagnetRadiusSq)
                gem.Attracted = true;

            if (gem.Attracted)
            {
                gem.Speed = math.min(gem.Speed + 30f * DeltaTime, 20f);
                float step = gem.Speed * DeltaTime;
                float dist = math.sqrt(distSq);
                transform.Position += toPlayer / math.max(dist, 1e-4f) * math.min(step, dist);
            }
        }
    }
}
