using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

// 적 이동, 적끼리 겹침 밀어내기, 시간 배율 적용
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial class EnemySystem : SystemBase, ITimeControllable
{
    public static bool UseSeparation = true;
    private const float SeparationCell = 1.3f;
    private const float SeparationFactor = 1.15f;   // 반지름 합 대비 허용 거리 비율
    private const float SeparationStrength = 8f;   // 겹침 해소 속도
    private const float BigRadius = 0.75f;          // 이보다 큰 적은 격자 대신 전체 검사

    private bool _isTimeStopped = false;
    private bool _registered = false;
    private EntityQuery _query;

    protected override void OnCreate()
    {
        _query = SystemAPI.QueryBuilder()
            .WithAllRW<LocalTransform, EnemySlow>()
            .WithAllRW<EnemyHitFlash>()
            .WithAll<EnemyMoveSpeed, EnemyCombat, EnemyTag>()
            .Build();
        RequireForUpdate<EnemyTag>();
    }

    protected override void OnDestroy()
    {
        if (_registered && TimeCoreSystem.Instance != null)
            TimeCoreSystem.Instance.RemoveObserver(this);
    }

    protected override void OnUpdate()
    {
        if (!_registered && TimeCoreSystem.Instance != null)
        {
            TimeCoreSystem.Instance.RegisterObserver(this);
            _registered = true;
        }

        if (!GameManager.IsPlaying) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1.0f;
        if (_isTimeStopped || timeScale <= 0.001f) return;

        var p = player.transform.position;
        long probe = PerfProbe.Begin();

        int count = _query.CalculateEntityCount();
        var positions = _query.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
        var combats = _query.ToComponentDataArray<EnemyCombat>(Allocator.TempJob);
        var grid = new NativeParallelMultiHashMap<int, int>(math.max(1, count), Allocator.TempJob);
        var big = new NativeList<int>(8, Allocator.TempJob);

        JobHandle build = new BuildSeparationGridJob
        {
            Positions = positions,
            Combats = combats,
            CellSize = SeparationCell,
            BigRadius = BigRadius,
            Grid = grid,
            Big = big,
            Enabled = UseSeparation
        }.Schedule(Dependency);

        Dependency = new EnemyMoveJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime * timeScale,
            PlayerPosition = new float3(p.x, p.y, 0f),
            Positions = positions,
            Combats = combats,
            Grid = grid,
            Big = big,
            CellSize = SeparationCell,
            Factor = SeparationFactor,
            Strength = SeparationStrength,
            Enabled = UseSeparation
        }.ScheduleParallel(_query, build);

        positions.Dispose(Dependency);
        combats.Dispose(Dependency);
        grid.Dispose(Dependency);
        big.Dispose(Dependency);

        if (PerfProbe.Enabled)
        {
            Dependency.Complete();
            PerfProbe.End("move", probe);
        }
    }

    public static int CellKey(int2 c) => (c.x * 73856093) ^ (c.y * 19349663);

    // 밀어내기용 위치 격자 구성 (큰 적은 별도 목록)
    [BurstCompile]
    struct BuildSeparationGridJob : IJob
    {
        [ReadOnly] public NativeArray<LocalTransform> Positions;
        [ReadOnly] public NativeArray<EnemyCombat> Combats;
        public float CellSize;
        public float BigRadius;
        public bool Enabled;
        public NativeParallelMultiHashMap<int, int> Grid;
        public NativeList<int> Big;

        public void Execute()
        {
            if (!Enabled) return;
            for (int i = 0; i < Positions.Length; i++)
            {
                if (Combats[i].HitRadius > BigRadius) { Big.Add(i); continue; }
                int2 c = (int2)math.floor(Positions[i].Position.xy / CellSize);
                Grid.Add(CellKey(c), i);
            }
        }
    }

    // 적 이동 Job (Burst)
    [BurstCompile]
    partial struct EnemyMoveJob : IJobEntity
    {
        public float DeltaTime;
        public float3 PlayerPosition;
        [ReadOnly] public NativeArray<LocalTransform> Positions;
        [ReadOnly] public NativeArray<EnemyCombat> Combats;
        [ReadOnly] public NativeParallelMultiHashMap<int, int> Grid;
        [ReadOnly] public NativeList<int> Big;
        public float CellSize;
        public float Factor;
        public float Strength;
        public bool Enabled;

        void Execute([EntityIndexInQuery] int index, ref LocalTransform transform, in EnemyMoveSpeed speed, in EnemyCombat combat, ref EnemySlow slow, ref EnemyHitFlash flash)
        {
            float factor = slow.Remaining > 0f ? EnemySlow.SpeedFactor : 1f;
            slow.Remaining = math.max(0f, slow.Remaining - DeltaTime);
            flash.Remaining = math.max(0f, flash.Remaining - DeltaTime);

            float3 dir = math.normalizesafe(PlayerPosition - transform.Position);
            transform.Position += dir * speed.Value * factor * DeltaTime;

            if (Enabled && speed.BaseValue > 0f)
            {
                float2 self = Positions[index].Position.xy;
                float r = combat.HitRadius;
                float2 push = float2.zero;
                int2 c = (int2)math.floor(self / CellSize);
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!Grid.TryGetFirstValue(CellKey(c + new int2(dx, dy)), out int j, out var it)) continue;
                    do push += Repel(index, j, self, r); while (Grid.TryGetNextValue(out j, ref it));
                }
                for (int k = 0; k < Big.Length; k++) push += Repel(index, Big[k], self, r);

                float len = math.length(push);
                if (len > 1f) push /= len;
                transform.Position.xy += push * Strength * DeltaTime;
            }
            transform.Position.z = 0;
        }

        private float2 Repel(int index, int j, float2 self, float r)
        {
            if (j == index) return float2.zero;
            float rj = Combats[j].HitRadius;
            float minDist = (r + rj) * Factor;
            float2 diff = self - Positions[j].Position.xy;
            float d2 = math.lengthsq(diff);
            if (d2 >= minDist * minDist) return float2.zero;
            float d = math.sqrt(d2);
            float2 n = d > 1e-4f ? diff / d : new float2(math.select(-1f, 1f, index > j), 0f);
            float weight = rj / (r + rj) * 2f;
            return n * (1f - d / minDist) * weight;
        }
    }

    public void OnTimePause() => _isTimeStopped = true;
    public void OnTimeResume() => _isTimeStopped = false;
    public void OnTimeScaleChanged(float scale) { }
}
