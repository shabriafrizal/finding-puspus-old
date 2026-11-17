using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Persists volume and fullscreen settings in PlayerPrefs, then applies them
/// to an AudioMixer (or falls back to AudioSource volumes if no mixer exists).
/// Sliders are expected to output 0..1; values are converted to decibels.
/// </summary>
public class OptionsManager : Singleton<OptionsManager>
{
    public const string MasterKey = "MasterVol";
    public const string BgmKey = "BGMVol";
    public const string SfxKey = "SFXVol";
    public const string FullscreenKey = "Fullscreen";

    public const float DefaultVolume = 0.8f;
    public const float MinVolume = 0.0001f;

    [SerializeField] private AudioMixer mainMixer;

    public float MasterVolume { get; private set; } = DefaultVolume;
    public float BgmVolume { get; private set; } = DefaultVolume;
    public float SfxVolume { get; private set; } = DefaultVolume;
    public bool IsFullscreen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetInstance();
    }

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        MasterVolume = Mathf.Clamp(PlayerPrefs.GetFloat(MasterKey, DefaultVolume), MinVolume, 1f);
        BgmVolume = Mathf.Clamp(PlayerPrefs.GetFloat(BgmKey, DefaultVolume), MinVolume, 1f);
        SfxVolume = Mathf.Clamp(PlayerPrefs.GetFloat(SfxKey, DefaultVolume), MinVolume, 1f);
        IsFullscreen = PlayerPrefs.HasKey(FullscreenKey)
            ? PlayerPrefs.GetInt(FullscreenKey, 1) == 1
            : Screen.fullScreen;
    }

    private void Start()
    {
        if (Instance != this)
            return;

        ApplyVolumes();
        Screen.fullScreen = IsFullscreen;
    }

    public void SetMasterVolume(float sliderValue)
    {
        MasterVolume = ClampVolume(sliderValue);
        PlayerPrefs.SetFloat(MasterKey, MasterVolume);
        ApplyVolumes();
    }

    public void SetBgmVolume(float sliderValue)
    {
        BgmVolume = ClampVolume(sliderValue);
        PlayerPrefs.SetFloat(BgmKey, BgmVolume);
        ApplyVolumes();
    }

    public void SetSfxVolume(float sliderValue)
    {
        SfxVolume = ClampVolume(sliderValue);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        ApplyVolumes();
    }

    public void SetFullscreen(bool fullscreen)
    {
        IsFullscreen = fullscreen;
        Screen.fullScreen = fullscreen;
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
    }

    public void ResetToDefaults()
    {
        SetMasterVolume(DefaultVolume);
        SetBgmVolume(DefaultVolume);
        SetSfxVolume(DefaultVolume);
        SetFullscreen(true);
    }

    /// <summary>0..1 slider value converted to the -80..0 dB range used by mixers.</summary>
    public static float ToDecibels(float linearValue)
    {
        return Mathf.Log10(Mathf.Clamp(linearValue, MinVolume, 1f)) * 20f;
    }

    private void ApplyVolumes()
    {
        if (mainMixer != null)
        {
            mainMixer.SetFloat(MasterKey, ToDecibels(MasterVolume));
            mainMixer.SetFloat(BgmKey, ToDecibels(BgmVolume));
            mainMixer.SetFloat(SfxKey, ToDecibels(SfxVolume));
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetFallbackVolumes(MasterVolume, BgmVolume, SfxVolume);
        }
    }

    private static float ClampVolume(float value)
    {
        return Mathf.Clamp(value, MinVolume, 1f);
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
}
