using UnityEngine;

// 플레이어블 캐릭터 데이터 (외형, 능력치, 시작 무기, 시간 능력)
[CreateAssetMenu(fileName = "NewCharacter", menuName = "Chrono/CharacterData")]
public class CharacterData : ScriptableObject
{
    public string DisplayName;
    [TextArea] public string Description;
    [Tooltip("선택 화면 정렬 순서 (작을수록 왼쪽)")]
    public int SortOrder;

    [Header("Visual")]
    public Sprite[] IdleFrames;
    public Sprite[] RunFrames;
    public float AnimFps = 8f;
    [Tooltip("프레임별 재생 시간(초). 비어 있거나 개수가 다르면 AnimFps 로 일정하게 재생")]
    public float[] IdleFrameDurations;
    public float[] RunFrameDurations;
    [Tooltip("몸 중심에서 총을 쥐는 손까지 (오른쪽을 볼 때 기준, 유닛). 시계는 반대쪽 손")]
    public Vector2 HandOffset = new Vector2(0.35f, -0.2f);
    [Tooltip("0보다 크면 손(총)이 몸 중심에서 이 거리만큼 떨어져 조준 방향으로 몸 주위를 돎 (손이 그려지지 않은 몸 그림용)")]
    public float HandOrbitRadius;
    [Tooltip("총 손잡이 위에 그리는 손 색. 알파가 0이면 손을 그리지 않음")]
    public Color HandColor = new Color(0f, 0f, 0f, 0f);
    public Color HandOutline = new Color(0.15f, 0.12f, 0.15f, 1f);
    [Tooltip("총이 없는 캐릭터가 조준 방향으로 내미는 소매 색. 알파가 0이면 소매 없이 손만 그림")]
    public Color HandSleeve = new Color(0f, 0f, 0f, 0f);
    public Color HandTrim = new Color(0.85f, 0.65f, 0.2f, 1f);

    [Header("Weapon In Sprite")]
    [Tooltip("캐릭터 그림에 무기가 그려져 있으면 켬 (코드로 그리는 총과 손을 숨기고 그림 속 총구에서 발사)")]
    public bool WeaponInSprite;
    [Tooltip("오른쪽을 볼 때 몸 중심에서 그림 속 총구까지 (유닛)")]
    public Vector2 MuzzleOffset;
    public Sprite[] ShootFrames;
    public float[] ShootFrameDurations;

    [Header("Stats")]
    public float MoveSpeed = 5f;
    public float MaxHP = 100f;

    [Header("Weapon")]
    public WeaponData StartingWeapon;

    [Header("Time Ability (Q)")]
    public TimeAbility TimeAbility;
}
