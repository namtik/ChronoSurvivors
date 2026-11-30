using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// 적 프리팹을 ECS 엔티티로 베이킹
public class EnemyAuthoring : MonoBehaviour
{
    public float MoveSpeed = 3f;
    public float MaxHP = 20f;
    [Tooltip("플레이어와 접촉 중일 때 초당 주는 피해량")]
    public float ContactDamagePerSecond = 10f;
    [Tooltip("투사체/플레이어와의 충돌 판정 반경")]
    public float HitRadius = 0.4f;
    [Tooltip("처치 시 떨어뜨리는 경험치 보석의 경험치")]
    public int ExpValue = 1;

    class Baker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(entity, new EnemyMoveSpeed
            {
                Value = authoring.MoveSpeed,
                BaseValue = authoring.MoveSpeed
            });

            AddComponent(entity, new EnemyHealth { Value = authoring.MaxHP, Max = authoring.MaxHP });

            AddComponent(entity, new EnemyCombat
            {
                ContactDamagePerSecond = authoring.ContactDamagePerSecond,
                HitRadius = authoring.HitRadius,
                ExpValue = authoring.ExpValue,
                KnockbackTaken = 1f,
            });

            AddComponent(entity, new EnemySlow());
            AddComponent(entity, new EnemyHitFlash());
            AddComponent(entity, new EnemyTag());
        }
    }
}

public struct EnemyMoveSpeed : IComponentData
{
    public float Value;         // 시간 배율이 적용된 현재 속도
    public float BaseValue;     // 기본 속도
}

public struct EnemyHealth : IComponentData
{
    public float Value;
    public float Max;
}

public struct EnemyCombat : IComponentData
{
    public float ContactDamagePerSecond;
    public float HitRadius;
    public int ExpValue;
    public float KnockbackTaken; // 넉백 배율 (보스는 0)
}

public struct EnemyTag : IComponentData { }

// 피격 감속 상태
public struct EnemySlow : IComponentData
{
    public const float SpeedFactor = 0.45f;
    public float Remaining;
}

// 피격 시 잠깐 붉게 보이는 시간
public struct EnemyHitFlash : IComponentData
{
    public const float Duration = 0.1f;
    public float Remaining;
}

// 보스 상태 (주기적으로 돌진)
public struct EnemyBoss : IComponentData
{
    public int Wave;
    public float ChargeTimer;
    public float ChargeLeft;
}

// 제자리에서 플레이어에게 탄을 쏘는 원거리 적
public struct EnemyTurret : IComponentData
{
    public float FireTimer;
    public float AttackAnim; // 발사 연출 남은 시간
}

// 적이 쏜 탄
public struct EnemyBullet : IComponentData
{
    public float2 Velocity;
    public float Life;
    public float Damage;
    public float Radius;
}
