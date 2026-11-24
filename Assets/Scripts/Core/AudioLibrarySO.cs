using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One named sound in <see cref="AudioLibrarySO"/>.</summary>
[Serializable]
public class AudioEntry
{
    public string name;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0f, 1f)] public float pitchVariation = 0.05f;
    public bool loop;
}

/// <summary>
/// Inspector-authored sound catalogue grouped by owner. Entries are cached in a
/// dictionary on first use, so lookup by name is O(1) at runtime.
/// Use the context menu (or Reset) to (re)add the template entries without
/// touching clips you have already assigned.
/// </summary>
[CreateAssetMenu(menuName = "Finding Puspus/Audio Library", fileName = "AudioLibrary")]
public class AudioLibrarySO : ScriptableObject
{
    [Header("Player")]
    [SerializeField] private AudioEntry[] playerSfx = Array.Empty<AudioEntry>();

    [Header("Melee Enemy")]
    [SerializeField] private AudioEntry[] meleeSfx = Array.Empty<AudioEntry>();

    [Header("Ranged Enemy")]
    [SerializeField] private AudioEntry[] rangedSfx = Array.Empty<AudioEntry>();

    [Header("Tank Enemy")]
    [SerializeField] private AudioEntry[] tankSfx = Array.Empty<AudioEntry>();

    [Header("Boss")]
    [SerializeField] private AudioEntry[] bossSfx = Array.Empty<AudioEntry>();

    [Header("Music (BGM)")]
    [SerializeField] private AudioEntry[] music = Array.Empty<AudioEntry>();

    private Dictionary<string, AudioEntry> cache;

    private static readonly string[] PlayerNames =
    {
        AudioNames.Player_Hit, AudioNames.Player_Charge,
        AudioNames.Player_Attack, AudioNames.Player_Walk
    };

    private static readonly string[] MeleeNames =
    {
        AudioNames.Melee_Walk, AudioNames.Melee_Hit,
        AudioNames.Melee_Attack, AudioNames.Melee_Die
    };

    private static readonly string[] RangedNames =
    {
        AudioNames.Range_Walk, AudioNames.Range_Hit,
        AudioNames.Range_Attack, AudioNames.Range_Die
    };

    private static readonly string[] TankNames =
    {
        AudioNames.Tank_Walk, AudioNames.Tank_Hit,
        AudioNames.Tank_Attack, AudioNames.Tank_Die
    };

    private static readonly string[] BossNames =
    {
        AudioNames.Boss_Walk, AudioNames.Boss_Hit,
        AudioNames.Boss_Attack, AudioNames.Boss_Die
    };

    private static readonly string[] MusicNames =
    {
        AudioNames.Music_Lobby, AudioNames.Music_Arena_Training,
        AudioNames.Music_Arena_Stage1, AudioNames.Music_Arena_Stage2,
        AudioNames.Music_Arena_Stage3, AudioNames.Music_Arena_Stage4,
        AudioNames.Music_Arena_Stage5, AudioNames.Music_Arena_Stage6,
        AudioNames.Music_Arena_Stage7, AudioNames.Music_Arena_Stage8,
        AudioNames.Music_Arena_Stage9, AudioNames.Music_Arena_Stage10,
        AudioNames.Music_BossStage
    };

    /// <summary>Fast lookup used by AudioManager. Returns false for unknown/empty names.</summary>
    public bool TryGetEntry(string soundName, out AudioEntry entry)
    {
        if (string.IsNullOrEmpty(soundName))
        {
            entry = null;
            return false;
        }

        if (cache == null)
            RebuildCache();

        return cache.TryGetValue(soundName, out entry);
    }

    /// <summary>Rebuilds the runtime dictionary and reports duplicate names.</summary>
    public void RebuildCache()
    {
        cache = new Dictionary<string, AudioEntry>(StringComparer.Ordinal);

        AddEntries(playerSfx);
        AddEntries(meleeSfx);
        AddEntries(rangedSfx);
        AddEntries(tankSfx);
        AddEntries(bossSfx);
        AddEntries(music);
    }

    /// <summary>
    /// Adds template entries that are missing. Existing entries (and their
    /// clips, volumes and pitch settings) are never modified.
    /// </summary>
    [ContextMenu("Populate Missing Default Entries")]
    public void PopulateDefaults()
    {
        EnsureEntries(ref playerSfx, PlayerNames, false);
        EnsureEntries(ref meleeSfx, MeleeNames, false);
        EnsureEntries(ref rangedSfx, RangedNames, false);
        EnsureEntries(ref tankSfx, TankNames, false);
        EnsureEntries(ref bossSfx, BossNames, false);
        EnsureEntries(ref music, MusicNames, true);
        cache = null;
    }

    private void AddEntries(AudioEntry[] entries)
    {
        if (entries == null)
            return;

        foreach (AudioEntry entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.name))
                continue;

            if (cache.ContainsKey(entry.name))
            {
                Debug.LogWarning($"[AudioLibrary] Duplicate audio name '{entry.name}'. The first entry wins.");
                continue;
            }

            cache.Add(entry.name, entry);
        }
    }

    private static void EnsureEntries(ref AudioEntry[] entries, string[] names, bool isMusic)
    {
        List<AudioEntry> list = entries != null
            ? new List<AudioEntry>(entries)
            : new List<AudioEntry>();

        bool changed = false;
        foreach (string name in names)
        {
            if (list.Exists(entry => entry != null && entry.name == name))
                continue;

            list.Add(new AudioEntry
            {
                name = name,
                volume = isMusic ? 0.7f : 1f,
                pitchVariation = isMusic ? 0f : 0.05f,
                loop = isMusic
            });
            changed = true;
        }

        if (changed)
            entries = list.ToArray();
    }

    private void OnEnable()
    {
        cache = null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        cache = null;
    }
#endif

    private void Reset()
    {
        PopulateDefaults();
    }
}
