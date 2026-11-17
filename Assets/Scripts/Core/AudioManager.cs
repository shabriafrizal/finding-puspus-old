using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Two AudioSources: one looping BGM channel and one SFX channel with
/// per-shot pitch randomisation. Both are routed to mixer groups when the
/// generated mixer is present.
/// </summary>
public class AudioManager : Singleton<AudioManager>
{
    [Header("Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Mixer (optional)")]
    [SerializeField] private AudioMixer mixer;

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

        if (bgmSource == null)
            bgmSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;

        AssignMixerGroups();
    }

    /// <summary>
    /// Mixer group references are resolved by name at runtime. This keeps the
    /// prefab working even if the generated mixer asset is recreated.
    /// </summary>
    private void AssignMixerGroups()
    {
        if (mixer == null)
            return;

        if (bgmSource.outputAudioMixerGroup == null)
            bgmSource.outputAudioMixerGroup = FindGroup("BGM");

        if (sfxSource.outputAudioMixerGroup == null)
            sfxSource.outputAudioMixerGroup = FindGroup("SFX");
    }

    private AudioMixerGroup FindGroup(string groupName)
    {
        AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);
        if (groups != null && groups.Length > 0)
            return groups[0];

        groups = mixer.FindMatchingGroups($"Master/{groupName}");
        return groups != null && groups.Length > 0 ? groups[0] : null;
    }

    public void PlayBGM(AudioClip clip, bool loop = true, bool restartIfSame = false)
    {
        if (clip == null || bgmSource == null)
            return;

        if (!restartIfSame && bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null)
            bgmSource.Stop();
    }

    public void PlaySFX(AudioClip clip, float volume = 1f, float pitchVariance = 0.08f)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void PlaySFX(AudioClip[] clips, float volume = 1f, float pitchVariance = 0.08f)
    {
        if (clips == null || clips.Length == 0)
            return;

        PlaySFX(clips[Random.Range(0, clips.Length)], volume, pitchVariance);
    }

    /// <summary>
    /// Used when no AudioMixer is assigned. When a mixer is present the mixer
    /// groups handle volume instead, so this is only a safety net.
    /// </summary>
    public void SetFallbackVolumes(float master, float bgm, float sfx)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(master * bgm);
        if (sfxSource != null)
            sfxSource.volume = Mathf.Clamp01(master * sfx);
    }
}
