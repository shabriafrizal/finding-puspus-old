using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent audio front end. Sounds are resolved by name from an
/// <see cref="AudioLibrarySO"/> (O(1) dictionary lookup), music runs on a
/// dedicated crossfading channel, and SFX use a small pool so overlapping
/// combat sounds never cut each other off.
/// </summary>
[DisallowMultipleComponent]
public class AudioManager : Singleton<AudioManager>
{
    [Header("Library")]
    [SerializeField] private AudioLibrarySO library;

    [Header("Music Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource bgmSourceB;

    [Header("SFX Pool")]
    [SerializeField, Min(1)] private int sfxPoolSize = 8;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 25f;

    [Header("Mixer (optional)")]
    [SerializeField] private AudioMixer mixer;

    private AudioSource[] sfxPool;
    private string[] sfxNames;
    private int nextSfxIndex;

    private AudioSource activeMusic;
    private string currentMusicName;
    private float musicBaseVolume = 1f;
    private Coroutine musicRoutine;

    // OptionsManager feeds these only when no mixer is assigned; with a mixer
    // its groups own the volume so source volumes must stay unscaled.
    private float masterFallback = 1f;
    private float musicFallback = 1f;
    private float sfxFallback = 1f;

    private static readonly HashSet<string> WarnedOnce = new HashSet<string>();

    private static readonly string[] StageTracks =
    {
        AudioNames.Music_Arena_Stage1, AudioNames.Music_Arena_Stage2, AudioNames.Music_Arena_Stage3,
        AudioNames.Music_Arena_Stage4, AudioNames.Music_Arena_Stage5, AudioNames.Music_Arena_Stage6,
        AudioNames.Music_Arena_Stage7, AudioNames.Music_Arena_Stage8, AudioNames.Music_Arena_Stage9
    };

    private float MusicScale => mixer != null ? 1f : Mathf.Clamp01(masterFallback * musicFallback);
    private float SfxScale => mixer != null ? 1f : Mathf.Clamp01(masterFallback * sfxFallback);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetInstance();
        WarnedOnce.Clear();
    }

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        // DontDestroyOnLoad only accepts root objects.
        if (transform.parent != null)
            transform.SetParent(null);

        DontDestroyOnLoad(gameObject);

        EnsureMusicSources();
        BuildSfxPool();
        AssignMixerGroups();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        // [SYSTEMS] order puts AudioManager before OptionsManager, so re-apply
        // the saved volumes now that the options component has loaded them.
        if (OptionsManager.Instance != null)
            OptionsManager.Instance.ApplyVolumes();

        // The first scene loads before this object exists, so sceneLoaded missed it.
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.name);
    }

    private void PlayMusicForScene(string sceneName)
    {
        string track = MusicForScene(sceneName);
        if (track != null)
            PlayMusic(track);
    }

    /// <summary>Scene to track: MainMenu lobby, Level_00 training, Level_01-09 stages, Level_10 boss.</summary>
    private static string MusicForScene(string sceneName)
    {
        if (sceneName == "MainMenu")
            return AudioNames.Music_Lobby;

        if (sceneName == "Level_00")
            return AudioNames.Music_Arena_Training;

        if (sceneName == "Level_10")
            return AudioNames.Music_BossStage;

        if (sceneName.StartsWith("Level_") && int.TryParse(sceneName.Substring(6), out int level)
            && level >= 1 && level <= StageTracks.Length)
            return StageTracks[level - 1];

        return null;
    }

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>Plays a 2D one-shot by library name.</summary>
    public void PlaySFX(string soundName)
    {
        if (!TryResolve(soundName, out AudioEntry entry))
            return;

        PlaySfxEntry(soundName, entry, null, null);
    }

    /// <summary>Plays a library sound at a world position (3D falloff).</summary>
    public void PlaySFX(string soundName, Vector3 worldPosition)
    {
        if (!TryResolve(soundName, out AudioEntry entry))
            return;

        PlaySfxEntry(soundName, entry, worldPosition, null);
    }

    /// <summary>Plays a library sound, overriding its loop setting for this call.</summary>
    public void PlaySFX(string soundName, bool loop)
    {
        if (!TryResolve(soundName, out AudioEntry entry))
            return;

        PlaySfxEntry(soundName, entry, null, loop);
    }

    /// <summary>Plays a looping/one-shot library sound at a world position.</summary>
    public void PlaySFX(string soundName, Vector3 worldPosition, bool loop)
    {
        if (!TryResolve(soundName, out AudioEntry entry))
            return;

        PlaySfxEntry(soundName, entry, worldPosition, loop);
    }

    /// <summary>
    /// Starts a music track with a crossfade. Calling it with the track that is
    /// already playing does nothing.
    /// </summary>
    public void PlayMusic(string musicName, float fadeDuration = 0.5f)
    {
        if (!TryResolve(musicName, out AudioEntry entry))
            return;

        if (currentMusicName == musicName && activeMusic != null && activeMusic.isPlaying)
            return;

        StartMusic(musicName, entry, fadeDuration);
    }

    /// <summary>Fades the current track out and stops it.</summary>
    public void StopMusic(float fadeDuration = 0.25f)
    {
        AudioSource source = activeMusic;
        activeMusic = null;
        currentMusicName = null;

        if (musicRoutine != null)
        {
            StopCoroutine(musicRoutine);
            musicRoutine = null;
        }

        // A crossfade may have left the previous channel playing.
        AudioSource other = source == bgmSource ? bgmSourceB : bgmSource;
        if (other != null && other != source)
            other.Stop();

        if (source == null)
            return;

        if (fadeDuration <= 0f)
        {
            source.Stop();
            return;
        }

        musicRoutine = StartCoroutine(FadeOutMusic(source, fadeDuration));
    }

    /// <summary>Stops every pooled SFX currently playing under this name.</summary>
    public void StopSFX(string soundName)
    {
        if (sfxPool == null || string.IsNullOrEmpty(soundName))
            return;

        for (int i = 0; i < sfxPool.Length; i++)
        {
            if (sfxNames[i] != soundName)
                continue;

            if (sfxPool[i] != null)
                sfxPool[i].Stop();

            sfxNames[i] = null;
        }
    }

    /// <summary>Legacy direct-clip overload used by scene components.</summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, float pitchVariance = 0.08f)
    {
        if (clip == null)
            return;

        PlaySfxEntry(clip.name, new AudioEntry
        {
            clip = clip,
            volume = volume,
            pitchVariation = pitchVariance
        }, null, null);
    }

    /// <summary>Legacy overload: picks a random non-null clip from the array.</summary>
    public void PlaySFX(AudioClip[] clips, float volume = 1f, float pitchVariance = 0.08f)
    {
        if (clips == null || clips.Length == 0)
            return;

        int validCount = 0;
        foreach (AudioClip clip in clips)
        {
            if (clip != null)
                validCount++;
        }

        if (validCount == 0)
            return;

        int pick = Random.Range(0, validCount);
        foreach (AudioClip clip in clips)
        {
            if (clip == null)
                continue;

            if (pick-- == 0)
            {
                PlaySFX(clip, volume, pitchVariance);
                return;
            }
        }
    }

    /// <summary>Legacy direct-clip music call.</summary>
    public void PlayBGM(AudioClip clip, bool loop = true, bool restartIfSame = false)
    {
        if (clip == null)
            return;

        if (!restartIfSame && activeMusic != null && activeMusic.clip == clip && activeMusic.isPlaying)
            return;

        StartMusic(clip.name, new AudioEntry
        {
            clip = clip,
            volume = 1f,
            pitchVariation = 0f,
            loop = loop
        }, 0.5f);
    }

    /// <summary>Legacy instant music stop.</summary>
    public void StopBGM()
    {
        StopMusic(0f);
    }

    /// <summary>0..1 channel volumes used when no AudioMixer is assigned.</summary>
    public void SetFallbackVolumes(float master, float bgm, float sfx)
    {
        masterFallback = Mathf.Clamp01(master);
        musicFallback = Mathf.Clamp01(bgm);
        sfxFallback = Mathf.Clamp01(sfx);

        if (activeMusic != null && musicRoutine == null)
            activeMusic.volume = Mathf.Clamp01(musicBaseVolume) * MusicScale;
    }

    // ------------------------------------------------------------------
    // Playback internals
    // ------------------------------------------------------------------

    private void PlaySfxEntry(string soundName, AudioEntry entry, Vector3? worldPosition, bool? loopOverride)
    {
        if (sfxPool == null || sfxPool.Length == 0)
            BuildSfxPool();

        int index = PickSfxSource();
        AudioSource source = sfxPool[index];
        if (source == null)
            return;

        float pitchVariation = Mathf.Clamp01(entry.pitchVariation);
        bool loop = loopOverride ?? entry.loop;

        source.Stop();
        source.clip = entry.clip;
        source.loop = loop;
        source.pitch = pitchVariation <= 0f
            ? 1f
            : Mathf.Max(0.01f, 1f + Random.Range(-pitchVariation, pitchVariation));
        source.volume = Mathf.Clamp01(entry.volume) * SfxScale;
        source.spatialBlend = worldPosition.HasValue ? 1f : 0f;

        if (worldPosition.HasValue)
            source.transform.position = worldPosition.Value;

        source.Play();
        sfxNames[index] = soundName;
    }

    private void StartMusic(string musicName, AudioEntry entry, float fadeDuration)
    {
        EnsureMusicSources();
        if (bgmSource == null || bgmSourceB == null)
            return;

        if (musicRoutine != null)
        {
            StopCoroutine(musicRoutine);
            musicRoutine = null;
        }

        AudioSource from = activeMusic;
        AudioSource to = from == bgmSource ? bgmSourceB : bgmSource;

        // If there was no active track, the other channel may still be fading
        // out from a previous StopMusic call.
        if (from == null)
        {
            AudioSource stray = to == bgmSource ? bgmSourceB : bgmSource;
            if (stray != null)
                stray.Stop();
        }

        to.Stop();
        to.clip = entry.clip;
        to.loop = entry.loop;
        to.pitch = 1f;
        to.spatialBlend = 0f;
        to.volume = 0f;
        to.time = 0f;
        to.Play();

        activeMusic = to;
        currentMusicName = musicName;
        musicBaseVolume = Mathf.Clamp01(entry.volume);

        float target = musicBaseVolume * MusicScale;

        if (fadeDuration <= 0f)
        {
            if (from != null && from != to)
                from.Stop();

            to.volume = target;
            return;
        }

        musicRoutine = StartCoroutine(CrossfadeMusic(from, to, fadeDuration));
    }

    private IEnumerator CrossfadeMusic(AudioSource from, AudioSource to, float duration)
    {
        float fromStart = from != null ? from.volume : 0f;
        float toStart = to.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);

            if (from != null)
                from.volume = Mathf.Lerp(fromStart, 0f, eased);

            if (to != null)
                to.volume = Mathf.Lerp(toStart, musicBaseVolume * MusicScale, eased);

            yield return null;
        }

        if (from != null && from != to)
            from.Stop();

        if (to != null)
            to.volume = musicBaseVolume * MusicScale;

        musicRoutine = null;
    }

    private IEnumerator FadeOutMusic(AudioSource source, float duration)
    {
        float start = source.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            source.volume = Mathf.Lerp(start, 0f, eased);
            yield return null;
        }

        source.Stop();
        source.volume = 0f;
        musicRoutine = null;
    }

    private int PickSfxSource()
    {
        int length = sfxPool.Length;

        // Prefer a free channel so a burst of combat sounds overlaps cleanly.
        for (int offset = 0; offset < length; offset++)
        {
            int index = (nextSfxIndex + offset) % length;
            if (sfxPool[index] != null && !sfxPool[index].isPlaying)
            {
                nextSfxIndex = (index + 1) % length;
                return index;
            }
        }

        // All busy: steal the oldest (round-robin) channel.
        int steal = nextSfxIndex;
        nextSfxIndex = (nextSfxIndex + 1) % length;
        return steal;
    }

    // ------------------------------------------------------------------
    // Setup and resolution
    // ------------------------------------------------------------------

    private void BuildSfxPool()
    {
        sfxPoolSize = Mathf.Max(1, sfxPoolSize);
        sfxPool = new AudioSource[sfxPoolSize];
        sfxNames = new string[sfxPoolSize];

        for (int i = 0; i < sfxPoolSize; i++)
        {
            AudioSource source = CreateSource($"SFX Source {i + 1}", false);
            source.spatialBlend = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = Mathf.Max(0.01f, sfxMinDistance);
            source.maxDistance = Mathf.Max(source.minDistance, sfxMaxDistance);
            sfxPool[i] = source;
        }
    }

    private void EnsureMusicSources()
    {
        if (bgmSource == null)
            bgmSource = CreateSource("Music Source A", true);

        if (bgmSourceB == null || bgmSourceB == bgmSource)
            bgmSourceB = CreateSource("Music Source B", true);
    }

    private AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.outputAudioMixerGroup = loop ? FindGroup("BGM") : FindGroup("SFX");
        return source;
    }

    private void AssignMixerGroups()
    {
        if (mixer == null)
            return;

        AudioMixerGroup bgmGroup = FindGroup("BGM");
        AudioMixerGroup sfxGroup = FindGroup("SFX");

        if (bgmSource != null && bgmSource.outputAudioMixerGroup == null)
            bgmSource.outputAudioMixerGroup = bgmGroup;

        if (bgmSourceB != null && bgmSourceB.outputAudioMixerGroup == null)
            bgmSourceB.outputAudioMixerGroup = bgmGroup;

        if (sfxPool == null)
            return;

        foreach (AudioSource source in sfxPool)
        {
            if (source != null && source.outputAudioMixerGroup == null)
                source.outputAudioMixerGroup = sfxGroup;
        }
    }

    private AudioMixerGroup FindGroup(string groupName)
    {
        if (mixer == null)
            return null;

        AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);
        if (groups != null && groups.Length > 0)
            return groups[0];

        groups = mixer.FindMatchingGroups($"Master/{groupName}");
        return groups != null && groups.Length > 0 ? groups[0] : null;
    }

    private bool TryResolve(string soundName, out AudioEntry entry)
    {
        entry = null;

        if (library == null)
        {
            WarnOnce("no-library",
                "[AudioManager] No AudioLibrarySO assigned. Assign one on the [SYSTEMS] prefab " +
                "or run Tools > Jam Starter Kit > Setup Project.");
            return false;
        }

        if (!library.TryGetEntry(soundName, out entry))
        {
            WarnOnce($"missing-entry:{soundName}",
                $"[AudioManager] No sound named '{soundName}' in {library.name}. Check AudioNames spelling.");
            return false;
        }

        if (entry.clip == null)
        {
            WarnOnce($"missing-clip:{soundName}",
                $"[AudioManager] Sound '{soundName}' has no AudioClip assigned in {library.name}.");
            return false;
        }

        return true;
    }

    private static void WarnOnce(string key, string message)
    {
        if (WarnedOnce.Add(key))
            Debug.LogWarning(message);
    }
}
