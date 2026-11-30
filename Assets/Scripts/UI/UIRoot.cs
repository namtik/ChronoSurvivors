using UnityEngine;

// uGUI 화면 전환과 키보드 입력 (게임 상태에 맞는 화면 프리팹만 켬)
public class UIRoot : MonoBehaviour
{
    [SerializeField] private TitleView _title;
    [SerializeField] private CharacterSelectView _select;
    [SerializeField] private MetaShopView _meta;
    [SerializeField] private SettingsView _settings;
    [SerializeField] private PauseView _pause;
    [SerializeField] private HudView _hud;
    [SerializeField] private LevelUpView _levelUp;
    [SerializeField] private ResultsView _results;

    public static UIRoot Instance { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    private bool _selecting, _metaOpen, _settingsOpen;
    private static GameManager GM => GameManager.Instance;

    private void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void OpenSelect() => _selecting = true;
    public void OpenMeta() => _metaOpen = true;
    public void CloseMeta() => _metaOpen = false;
    public void CloseSelect() => _selecting = false;

    public void OpenSettings()
    {
        _settings.Load();
        _settingsOpen = true;
    }

    public void CloseSettings()
    {
        GameSettings.Save();
        _settingsOpen = false;
    }

    public void ReturnToTitle()
    {
        _selecting = false;
        GM.ReturnToTitle();
    }

    private void Update()
    {
        if (GM == null) return;
        GameState state = GM.CurrentState;
        Cursor.visible = state != GameState.Playing;
        HandleKeys(state);

        bool title = state == GameState.Title;
        Show(_title, title && !_settingsOpen && !_metaOpen && !_selecting);
        Show(_select, title && !_settingsOpen && !_metaOpen && _selecting);
        Show(_meta, title && !_settingsOpen && _metaOpen);
        Show(_settings, (title || state == GameState.Paused) && _settingsOpen);
        Show(_pause, state == GameState.Paused && !_settingsOpen);
        Show(_hud, state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp);
        Show(_levelUp, state == GameState.LevelUp);
        Show(_results, state == GameState.GameOver || state == GameState.Victory);
        _hud.SetPlaying(state == GameState.Playing);
    }

    private static void Show(Component view, bool on)
    {
        if (view.gameObject.activeSelf != on) view.gameObject.SetActive(on);
    }

    private void HandleKeys(GameState state)
    {
        bool esc = Input.GetKeyDown(KeyCode.Escape);
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        switch (state)
        {
            case GameState.Title:
                if (_settingsOpen) { if (esc) CloseSettings(); }
                else if (_metaOpen) { if (esc) _metaOpen = false; }
                else if (_selecting)
                {
                    if (esc) _selecting = false;
                    else if (enter) GM.StartGame();
                    else _select.HandleKeys();
                }
                else if (enter) _selecting = true;
                break;
            case GameState.Playing:
                if (esc) GM.ChangeState(GameState.Paused);
                break;
            case GameState.Paused:
                if (esc)
                {
                    if (_settingsOpen) CloseSettings();
                    else GM.ChangeState(GameState.Playing);
                }
                break;
            case GameState.GameOver:
            case GameState.Victory:
                if (Input.GetKeyDown(KeyCode.R)) GM.StartGame();
                break;
            case GameState.LevelUp:
                if (Input.GetKeyDown(KeyCode.R) && UpgradeManager.Instance != null) UpgradeManager.Instance.Reroll();
                break;
        }
    }

    private void OnDisable() => Cursor.visible = true;
}
