using UnityEngine;

// 무기 능력치와 외형 데이터
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Chrono/WeaponData")]
public class WeaponData : ScriptableObject
{
    public int WeaponID;
    public string WeaponName = "Weapon";
    public float BaseDamage = 10f;
    [Tooltip("발사 간격(초). 작을수록 빠르게 발사")]
    public float FireRate = 0.25f;
    public float ProjectileSpeed = 12f;
    [Tooltip("투사체 유지 시간(초)")]
    public float ProjectileLifetime = 2f;

    [Header("Pattern")]
    [Tooltip("한 번에 발사하는 투사체 수 (멀티샷 강화와 합산)")]
    public int ProjectilesPerShot = 1;
    [Tooltip("다중 발사 시 투사체 간 각도")]
    public float SpreadAngle = 12f;
    [Tooltip("발사마다 무작위로 흔들리는 각도 (기관단총 등)")]
    public float AimJitter = 0f;

    [Header("Visual")]
    [Tooltip("투사체 프리팹. 비어 있으면 ProjectileSprite로 런타임에 생성")]
    public GameObject ProjectilePrefab;
    public Sprite ProjectileSprite;
    public Color ProjectileColor = Color.white;
    [Tooltip("캐릭터가 손에 드는 무기 스프라이트. 비어 있으면 표시하지 않음")]
    public Sprite HeldSprite;
    [Tooltip("UI에 표시할 무기 아이콘")]
    public Sprite Icon;
    [Tooltip("캐릭터 중심에서 무기까지의 거리")]
    public float HoldDistance = 0.45f;

    [Header("Audio")]
    [Tooltip("비어 있으면 GameAssets의 기본 발사음 사용")]
    public AudioClip FireSound;
    [Range(0f, 1f)] public float FireVolume = 0.5f;
}
