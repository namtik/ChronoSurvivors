using System.Collections.Generic;
using UnityEngine;

// 그래픽, 오디오, 조작 옵션 저장과 적용
public static class GameSettings
{
    private const string KeyVolume = "settings.volume";
    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyVSync = "settings.vsync";
    private const string KeyWidth = "settings.width";
    private const string KeyHeight = "settings.height";
    private const string KeyAutoAim = "settings.autoaim";
    private const string KeyShake = "settings.shake";
    private const string KeyDamageNumbers = "settings.damagenumbers";

    public static float MasterVolume = 1f;
    public static bool Fullscreen = true;
    public static bool VSync = true;
    public static int Width = 1920;
    public static int Height = 1080;
    public static bool AutoAim = true; // true: 가장 가까운 적 자동 조준, false: 마우스 조준
    public static bool ScreenShake = true;
    public static bool DamageNumbers = true;

    public static void Load()
    {
        MasterVolume = PlayerPrefs.GetFloat(KeyVolume, 1f);
        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        VSync = PlayerPrefs.GetInt(KeyVSync, 1) == 1;
        Width = PlayerPrefs.GetInt(KeyWidth, Screen.width);
        Height = PlayerPrefs.GetInt(KeyHeight, Screen.height);
        AutoAim = PlayerPrefs.GetInt(KeyAutoAim, 1) == 1;
        ScreenShake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
        DamageNumbers = PlayerPrefs.GetInt(KeyDamageNumbers, 1) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        PlayerPrefs.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(KeyVSync, VSync ? 1 : 0);
        PlayerPrefs.SetInt(KeyWidth, Width);
        PlayerPrefs.SetInt(KeyHeight, Height);
        PlayerPrefs.SetInt(KeyAutoAim, AutoAim ? 1 : 0);
        PlayerPrefs.SetInt(KeyShake, ScreenShake ? 1 : 0);
        PlayerPrefs.SetInt(KeyDamageNumbers, DamageNumbers ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : 240;

        if (!Application.isEditor)
        {
            Screen.SetResolution(Width, Height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }

    public static List<Vector2Int> GetResolutions()
    {
        var list = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (r.width >= 800 && !list.Contains(v)) list.Add(v);
        }
        var current = new Vector2Int(Width, Height);
        if (!list.Contains(current)) list.Add(current);
        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }
}
