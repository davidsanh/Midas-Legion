using System;
using UnityEngine;

/// <summary>Saved player preferences shared by the persistent UI and scene audio.</summary>
public static class GameOptions
{
    public const string PreferenceKey = "Midas.Settings.v1";
    [Serializable]
    public class Data
    {
        public int width, height, mode, quality, textureLimit, filtering, vsync, frameRate;
        public float master = .8f, vfx = .8f, music = .35f, voice = .8f;
        public bool alwaysShowHealthbars;
    }
    public static Data Current { get; private set; }
    public static event Action AudioChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { Current = null; AudioChanged = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        if (Current != null) return;
        Current = Defaults();
        if (PlayerPrefs.HasKey(PreferenceKey))
        {
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(PreferenceKey), Current); }
            catch (Exception) { Current = Defaults(); }
            Current.width = Mathf.Max(640, Current.width);
            Current.height = Mathf.Max(480, Current.height);
            Current.mode = Mathf.Clamp(Current.mode, 0, 2);
            Current.quality = Mathf.Clamp(Current.quality, 0, QualitySettings.names.Length - 1);
            Current.textureLimit = Mathf.Clamp(Current.textureLimit, 0, 3);
            Current.filtering = Mathf.Clamp(Current.filtering, 0, 2);
            Current.vsync = Mathf.Clamp(Current.vsync, 0, 2);
            Current.frameRate = Current.frameRate <= 0 ? -1 : Mathf.Clamp(Current.frameRate, 30, 360);
            ApplyVideo(true);
        }
        ApplyAudio();
    }

    public static Data Defaults() => new Data
    {
        width = Screen.width, height = Screen.height, mode = ModeIndex(Screen.fullScreenMode),
        quality = QualitySettings.GetQualityLevel(), textureLimit = QualitySettings.globalTextureMipmapLimit,
        filtering = (int)QualitySettings.anisotropicFiltering, vsync = QualitySettings.vSyncCount,
        frameRate = Application.targetFrameRate > 0 ? Application.targetFrameRate : 120
    };

    public static int ModeIndex(FullScreenMode mode) => mode == FullScreenMode.Windowed ? 2 :
        mode == FullScreenMode.ExclusiveFullScreen ? 0 : 1;
    public static FullScreenMode DisplayMode(int index) => index == 0 ? FullScreenMode.ExclusiveFullScreen :
        index == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

    public static void ApplyVideo(bool display)
    {
        QualitySettings.SetQualityLevel(Current.quality, true);
        QualitySettings.globalTextureMipmapLimit = Current.textureLimit;
        QualitySettings.anisotropicFiltering = (AnisotropicFiltering)Current.filtering;
        QualitySettings.vSyncCount = Current.vsync;
        Application.targetFrameRate = Current.vsync == 0 ? Current.frameRate : -1;
        if (display) Screen.SetResolution(Current.width, Current.height, DisplayMode(Current.mode));
    }

    public static void ApplyAudio()
    {
        Current.master = Mathf.Clamp01(Current.master);
        Current.vfx = Mathf.Clamp01(Current.vfx);
        Current.music = Mathf.Clamp01(Current.music);
        Current.voice = Mathf.Clamp01(Current.voice);
        AudioListener.volume = Current.master;
        AudioChanged?.Invoke();
    }
    public static void Save() { PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(Current)); PlayerPrefs.Save(); }
}
