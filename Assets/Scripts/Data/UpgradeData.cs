using UnityEngine;

// 강화 종류. 에셋에 숫자로 저장되므로 새 항목은 끝에 추가
public enum UpgradeType
{
    WeaponDamage,      // Value: 레벨당 피해 배율 증가 (0.2 = +20%)
    WeaponFireRate,    // Value: 레벨당 연사 배율 증가 (0.15 = +15%)
    ProjectileCount,   // Value: 레벨당 추가 투사체 수
    MoveSpeed,         // Value: 레벨당 이동 속도 배율 증가
    MaxHP,             // Value: 레벨당 최대 체력 증가 (같은 양 회복)
    MagnetRange,       // Value: 레벨당 자석 반경 증가
    TimeGaugeRegen,    // Value: 레벨당 시간 게이지 회복 배율 증가
    TimeStopDuration,  // Value: 레벨당 시간 능력 지속(되감기는 범위) 증가(초)
    OrbitWeapon,       // Value: 칼날 1개의 초당 피해. 레벨 = 칼날 수
    HpRegen,           // Value: 레벨당 초당 체력 회복
    Armor,             // Value: 레벨당 받는 피해 감소율
    ExpGain,           // Value: 레벨당 경험치 배율 증가
    AbilityCost,       // Value: 레벨당 능력 비용 감소율

    Pierce,            // Value: 레벨당 관통 수
    CritChance,        // Value: 레벨당 치명타 확률
    BurstShot,         // Value: 레벨당 연발 추가 사격 수
    Knockback,         // Value: 레벨당 넉백 거리 (피해도 +10%)
    SlowOnHit,         // Value: 레벨당 감속 시간(초)
    ExplodeEvery,      // Value: 폭발 반경 증가. 레벨 1에서 5발마다, 레벨이 오를수록 간격 감소
    BoltSize,          // Value: 레벨당 탄 크기 배율 증가 (피해도 +10%)
    BulletHell,        // Value: 레벨당 추가 투사체 수 (퍼짐 각도 증가)
    LongBarrel,        // Value: 레벨당 탄속/사거리 배율 증가 (흔들림 감소)

    AbilityPower,      // 레벨에 따른 효과는 각 TimeAbility가 해석
}

// 레벨업 강화 항목 데이터
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Chrono/UpgradeData")]
public class UpgradeData : ScriptableObject
{
    public string DisplayName;
    [TextArea] public string Description;
    public Sprite Icon;
    [Tooltip("게임 화면에 나타나는 모습 (회전 칼날 등). 비어 있으면 Icon 사용")]
    public Sprite WorldSprite;
    public UpgradeType Type;
    public float Value;
    public int MaxLevel = 5;

    [Header("Restrictions")]
    [Tooltip("지정하면 이 무기를 든 캐릭터에게만 등장")]
    public WeaponData RequiredWeapon;
    [Tooltip("지정하면 이 시간 능력을 가진 캐릭터에게만 등장")]
    public TimeAbility RequiredAbility;

    public bool IsAvailableFor(PlayerController player)
    {
        if (player == null) return RequiredWeapon == null && RequiredAbility == null;
        if (RequiredWeapon != null && (player.EquippedWeapon == null || player.EquippedWeapon.Data != RequiredWeapon)) return false;
        if (RequiredAbility != null && (player.Character == null || player.Character.TimeAbility != RequiredAbility)) return false;
        return true;
    }
}
