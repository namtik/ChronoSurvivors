using Unity.Entities;

// 보스의 주기적인 돌진 (돌진 중에는 이동 속도가 몇 배로 늘어남)
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(EnemySystem))]
public partial class BossSystem : SystemBase
{
    public const float ChargeInterval = 5f;
    public const float ChargeDuration = 0.8f;
    public const float ChargeSpeedMultiplier = 3.5f;

    protected override void OnCreate()
    {
        RequireForUpdate<EnemyBoss>();
    }

    protected override void OnUpdate()
    {
        if (!GameManager.IsPlaying) return;

        float timeScale = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.CurrentTimeScale : 1f;
        if (timeScale <= 0.001f) return;
        float dt = SystemAPI.Time.DeltaTime * timeScale;

        foreach (var (boss, speed) in SystemAPI.Query<RefRW<EnemyBoss>, RefRW<EnemyMoveSpeed>>())
        {
            ref EnemyBoss b = ref boss.ValueRW;
            if (b.ChargeLeft > 0f)
            {
                b.ChargeLeft -= dt;
            }
            else
            {
                b.ChargeTimer -= dt;
                if (b.ChargeTimer <= 0f)
                {
                    b.ChargeTimer = ChargeInterval;
                    b.ChargeLeft = ChargeDuration;
                }
            }

            ref EnemyMoveSpeed s = ref speed.ValueRW;
            s.Value = s.BaseValue * (b.ChargeLeft > 0f ? ChargeSpeedMultiplier : 1f);
        }
    }
}
