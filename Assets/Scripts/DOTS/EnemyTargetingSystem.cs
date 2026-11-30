using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

// 자동 조준용 가장 가까운 적 탐색
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemySystem))]
public partial class EnemyTargetingSystem : SystemBase
{
    public static bool HasTarget { get; private set; }
    public static Vector2 TargetPosition { get; private set; }
    public static float TargetDistance { get; private set; }

    protected override void OnUpdate()
    {
        HasTarget = false;
        if (!GameManager.IsPlaying) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        long probe = PerfProbe.Begin();
        var pp = player.transform.position;
        var best = new NativeReference<float3>(new float3(0f, 0f, float.MaxValue), Allocator.TempJob);

        Dependency = new NearestEnemyJob
        {
            PlayerPosition = new float2(pp.x, pp.y),
            Best = best,
        }.Schedule(Dependency);
        Dependency.Complete();

        float3 result = best.Value;
        best.Dispose();
        PerfProbe.End("target", probe);

        if (result.z < float.MaxValue)
        {
            HasTarget = true;
            TargetPosition = new Vector2(result.x, result.y);
            TargetDistance = math.sqrt(result.z);
        }
    }

    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    partial struct NearestEnemyJob : IJobEntity
    {
        public float2 PlayerPosition;
        public NativeReference<float3> Best;

        void Execute(in LocalTransform transform)
        {
            float2 pos = transform.Position.xy;
            float distSq = math.distancesq(pos, PlayerPosition);
            if (distSq < Best.Value.z)
                Best.Value = new float3(pos, distSq);
        }
    }
}
