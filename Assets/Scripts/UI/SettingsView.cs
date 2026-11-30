using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 설정 화면 (해상도, 전체 화면, 수직 동기화, 조준, 화면 흔들림, 피해 숫자, 음량)
public class SettingsView : MonoBehaviour
{
    [SerializeField] private TMP_Text _resolution;
    [SerializeField] private Button _prev;
    [SerializeField] private Button _next;
    [SerializeField] private Button _fullscreen;
    [SerializeField] private Button _vsync;
    [SerializeField] private Button _aim;
    [SerializeField] private Button _shake;
    [SerializeField] private Button _numbers;
    [SerializeField] private Slider _volume;
    [SerializeField] private TMP_Text _volumeValue;
    [SerializeField] private GameObject _editorNote;
    [SerializeField] private Button _apply;
    [SerializeField] private Button _back;

    private List<Vector2Int> _resolutions;
    private int _index;

    private void Awake()
    {
        _prev.onClick.AddListener(() => { UIStyle.Click(); _index = Mathf.Max(0, _index - 1); });
        _next.onClick.AddListener(() => { UIStyle.Click(); _index = Mathf.Min(_resolutions.Count - 1, _index + 1); });
        _fullscreen.onClick.AddListener(() => { UIStyle.Click(); GameSettings.Fullscreen = !GameSettings.Fullscreen; });
        _vsync.onClick.AddListener(() => { UIStyle.Click(); GameSettings.VSync = !GameSettings.VSync; });
        _aim.onClick.AddListener(() => { UIStyle.Click(); GameSettings.AutoAim = !GameSettings.AutoAim; });
        _shake.onClick.AddListener(() => { UIStyle.Click(); GameSettings.ScreenShake = !GameSettings.ScreenShake; });
        _numbers.onClick.AddListener(() => { UIStyle.Click(); GameSettings.DamageNumbers = !GameSettings.DamageNumbers; });
        _volume.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; AudioListener.volume = v; });
        _apply.onClick.AddListener(() => { UIStyle.Click(); Apply(); });
        _back.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.CloseSettings(); });
    }

    // 설정 화면을 열 때 현재 값으로 맞춤
    public void Load()
    {
        _resolutions = GameSettings.GetResolutions();
        _index = Mathf.Max(0, _resolutions.IndexOf(new Vector2Int(GameSettings.Width, GameSettings.Height)));
        _volume.SetValueWithoutNotify(GameSettings.MasterVolume);
    }

    private void Apply()
    {
        Vector2Int res = _resolutions[_index];
        GameSettings.Width = res.x;
        GameSettings.Height = res.y;
        GameSettings.Apply();
        GameSettings.Save();
    }

    private void Update()
    {
        if (_resolutions == null) Load();
        Vector2Int r = _resolutions[_index];
        _resolution.text = $"{r.x} x {r.y}";
        Label(_fullscreen, UIStyle.OnOff(GameSettings.Fullscreen));
        Label(_vsync, UIStyle.OnOff(GameSettings.VSync));
        Label(_aim, Loc.T(GameSettings.AutoAim ? "settings.aim_auto" : "settings.aim_mouse"));
        Label(_shake, UIStyle.OnOff(GameSettings.ScreenShake));
        Label(_numbers, UIStyle.OnOff(GameSettings.DamageNumbers));
        _volumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100).ToString();
        _editorNote.SetActive(Application.isEditor);
    }

    private static void Label(Button b, string text) => b.GetComponentInChildren<TMP_Text>().text = text;
}
