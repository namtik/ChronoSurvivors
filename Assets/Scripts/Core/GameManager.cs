using System.Collections.Generic;
using UnityEngine;

// 게임 상태 흐름과 핵심 시스템 연결 (Facade 패턴)
public enum GameState { Title, Lobby, Playing, Paused, LevelUp, GameOver, Victory }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public const float RunDuration = 900f; // 이 시간을 버티면 승리
    // 실행 인자 -godmode: 피해를 받지 않음 (화면 확인용)
    private static readonly bool GodMode = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-godmode") >= 0;

    public static bool IsPlaying => Instance != null && Instance.CurrentState == GameState.Playing;

    public GameState CurrentState { get; private set; }
    public int Kills { get; private set; }
    public int BossKills { get; private set; }
    public float ElapsedTime { get; private set; }

    public TimeCoreSystem TimeCore => TimeCoreSystem.Instance;

    // 플레이어블 캐릭터 목록
    public IReadOnlyList<CharacterData> Characters => _characters;
    public CharacterData SelectedCharacter { get; private set; }
    private readonly List<CharacterData> _characters = new List<CharacterData>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (!TryGetComponent(out UpgradeManager _)) gameObject.AddComponent<UpgradeManager>();
            if (UIRoot.Instance == null)
            {
                GameObject ui = Resources.Load<GameObject>("UI/UIRoot");
                if (ui != null) Instantiate(ui).name = "UIRoot";
            }
            if (!TryGetComponent(out AudioManager _)) gameObject.AddComponent<AudioManager>();
            if (!TryGetComponent(out VfxManager _)) gameObject.AddComponent<VfxManager>();
            if (!TryGetComponent(out GameFeel _)) gameObject.AddComponent<GameFeel>();
            if (!TryGetComponent(out BossDirector _)) gameObject.AddComponent<BossDirector>();
            if (SmokeTest.Requested) gameObject.AddComponent<SmokeTest>();
            if (Benchmark.Requested) gameObject.AddComponent<Benchmark>();

            _characters.AddRange(Resources.LoadAll<CharacterData>("Characters"));
            _characters.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
            SelectedCharacter = _characters.Find(MetaProgress.IsUnlocked);
            if (SelectedCharacter == null && _characters.Count > 0) SelectedCharacter = _characters[0];

            GameSettings.Load();
            GameSettings.Apply();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (PlayerController.Instance != null && SelectedCharacter != null)
            PlayerController.Instance.ApplyCharacter(SelectedCharacter);
        ChangeState(GameState.Title);
    }

    private void Update()
    {
        if (CurrentState != GameState.Playing) return;

        ElapsedTime += Time.deltaTime;
        if (ElapsedTime >= RunDuration) Victory();
    }

    public void ChangeState(GameState newState)
    {
        CurrentState = newState;
        Debug.Log($"Game State Changed: {CurrentState}");

        switch (newState)
        {
            case GameState.Paused:
            case GameState.LevelUp:
                Time.timeScale = 0f;
                break;
            default:
                Time.timeScale = 1f;
                break;
        }
    }

    public void AddKills(int count)
    {
        Kills += count;
    }

    public void AddBossKill() => BossKills++;

    // 남은 시간을 건너뜀 (테스트용)
    public void DebugSetElapsed(float seconds) => ElapsedTime = seconds;

    public void Victory()
    {
        if (CurrentState == GameState.Victory) return;

        ChangeState(GameState.Victory);
        RecordRun(true);
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.LevelUp, 0.9f, 0.5f, 0f);
        Debug.Log("VICTORY");
    }

    public void GameOver()
    {
        if (CurrentState == GameState.GameOver) return;

        ChangeState(GameState.GameOver);
        RecordRun(false);
        if (GameAssets.Instance != null) AudioManager.Play(GameAssets.Instance.GameOver, 0.8f, 0.5f, 0f);
        Debug.Log("GAME OVER");
    }

    private void RecordRun(bool victory)
    {
        int level = UpgradeManager.Instance != null ? UpgradeManager.Instance.Level : 1;
        MetaProgress.RecordRun(SelectedCharacter, ElapsedTime, Kills, level, BossKills, victory);
    }

    public void SelectCharacter(CharacterData character)
    {
        if (character == null || !MetaProgress.IsUnlocked(character)) return;
        SelectedCharacter = character;
        if (PlayerController.Instance != null) PlayerController.Instance.ApplyCharacter(character);
    }

    public void StartGame()
    {
        if (PlayerController.Instance != null) PlayerController.Instance.ApplyCharacter(SelectedCharacter);
        ResetRun();
        if (GodMode && PlayerController.Instance != null) PlayerController.Instance.Invincible = true;
        ChangeState(GameState.Playing);
    }

    public void RestartGame() => StartGame();

    public void ReturnToTitle()
    {
        ResetRun();
        ChangeState(GameState.Title);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ResetRun()
    {
        EcsBridge.ResetWorld();
        Projectile.DestroyAll();
        VfxManager.ClearAll();
        DamageStats.Reset();
        if (GameFeel.Instance != null) GameFeel.Instance.Clear();
        if (BossDirector.Instance != null) BossDirector.Instance.ResetRun();
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.ResetProgress();
        if (PlayerController.Instance != null) PlayerController.Instance.ResetPlayer();
        if (TimeCore != null) TimeCore.ResetGauge();

        Kills = 0;
        BossKills = 0;
        ElapsedTime = 0f;
        MetaProgress.ApplyToRun();
    }
}
