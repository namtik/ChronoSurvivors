using UnityEngine;

// ECS 엔티티(적, 경험치 보석) 스프라이트 설정
[CreateAssetMenu(fileName = "EcsViewConfig", menuName = "Chrono/EcsViewConfig")]
public class EcsViewConfig : ScriptableObject
{
    public const string ResourcePath = "EcsViewConfig";

    private static EcsViewConfig _instance;
    public static EcsViewConfig Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<EcsViewConfig>(ResourcePath);
            return _instance;
        }
    }

    [Header("Enemy")]
    public Sprite[] EnemyRunFrames;
    public float EnemyAnimFps = 8f;
    public int EnemySortingOrder = 0;

    [Header("Enemy Death")]
    [Tooltip("처치될 때 재생할 프레임. 비어 있으면 연기 이펙트만")]
    public Sprite[] EnemyDeathFrames;
    public float EnemyDeathFrameTime = 0.11f;
    [Tooltip("쓰러진 모습을 남겨 두는 시간과 흐려지는 시간(초)")]
    public float EnemyCorpseHold = 0.5f;
    public float EnemyCorpseFade = 0.4f;

    [Header("Turret (원거리 적)")]
    public Sprite[] TurretIdleFrames;
    public Sprite[] TurretAttackFrames;
    public Sprite[] TurretDeathFrames;
    public float TurretIdleFps = 6f;
    public Sprite EnemyBulletSprite;
    public float EnemyBulletScale = 1.6f;

    [Header("Exp Gem")]
    public Sprite GemSprite;
    public int GemSortingOrder = -1;
}
