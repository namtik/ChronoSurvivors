using UnityEngine;

// 공용 폰트, UI 텍스처, 이펙트, 효과음, 바닥 장식 모음
[CreateAssetMenu(fileName = "GameAssets", menuName = "Chrono/GameAssets")]
public class GameAssets : ScriptableObject
{
    private static GameAssets _instance;

    public static GameAssets Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameAssets>("GameAssets");
            return _instance;
        }
    }

    [Header("Font")]
    [Tooltip("본문, 버튼용 폰트 (갈무리11, 24px). 비어 있으면 Windows의 맑은 고딕을 사용")]
    public Font UiFont;
    [Tooltip("작은 글씨용 폰트 (갈무리9, 20px)")]
    public Font SmallFont;
    [Tooltip("제목용 폰트 (갈무리14, 30/45/75px)")]
    public Font TitleFont;

    [Header("UI (Pixel UI Pack, 9-slice)")]
    public Texture2D PanelTexture;
    public Texture2D InlayTexture;
    public Texture2D ButtonTexture;
    public Texture2D ButtonHoverTexture;
    public Texture2D ButtonPressedTexture;
    public Texture2D CardTexture;
    public Texture2D CardHoverTexture;
    [Tooltip("9-slice 테두리 두께(px). 텍스처 모서리 장식 크기와 맞춤")]
    public int PanelBorder = 39;
    public int ButtonBorder = 21;
    public int CardBorder = 63;
    public Texture2D CrosshairTexture;

    [Header("VFX (Particle Pack)")]
    public Sprite HitSpark;
    public Sprite DeathSmoke;
    public Sprite TimeStopRing;
    public Sprite LevelUpRing;

    [Header("VFX (Particle Prefabs)")]
    public ParticleSystem HitBurst;
    public ParticleSystem DeathBurst;
    public ParticleSystem ExplosionBurst;
    public ParticleSystem LevelUpBurst;

    [Header("Pocket Watch (time ability)")]
    [Tooltip("손에 드는 회중시계, 분침 12/3/6/9시 4프레임")]
    public Sprite[] WatchFrames;
    [Tooltip("발동 시 머리 위에 떠오르는 큰 시계")]
    public Sprite WatchLarge;

    [Header("Audio")]
    public AudioClip DefaultFireSound;
    public AudioClip EnemyHit;
    public AudioClip EnemyDeath;
    public AudioClip PlayerHurt;
    public AudioClip ExpPickup;
    public AudioClip LevelUp;
    public AudioClip TimeStop;
    public AudioClip TimeResume;
    public AudioClip GameOver;
    public AudioClip UiClick;

    [Header("Ground Decor (Cainos Pixel Art Top Down)")]
    public Sprite[] GroundDecor;
    [Tooltip("바닥 청크 하나(16x16 유닛)에 배치할 장식 수")]
    public int DecorPerChunk = 7;
}
