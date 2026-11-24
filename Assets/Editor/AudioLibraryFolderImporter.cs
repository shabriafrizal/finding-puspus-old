using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Assigns the audio clips in a chosen folder to the matching <see cref="AudioLibrarySO"/> entries.
/// A clip maps to the entry with the same file name (without extension), plus two patterns:
///  - "Prefix 1-4" fills Prefix1 … Prefix4 (e.g. Music_Arena_Stage 1-4.mp3).
///  - "Enemy_X" fills Melee_X, Range_X and Tank_X, but only where those entries have no clip yet.
/// </summary>
public static class AudioLibraryFolderImporter
{
    private const string MenuPath = "Tools/Jam Starter Kit/Import Audio From Folder";
    private const string GenericEnemyPrefix = "Enemy_";
    private static readonly string[] EnemyPrefixes = { "Melee_", "Range_", "Tank_" };
    private static readonly Regex RangePattern = new Regex(@"^(?<prefix>.*?)\s*(?<from>\d+)-(?<to>\d+)$");

    [MenuItem(MenuPath, false, 10)]
    public static void Import()
    {
        AudioLibrarySO library = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(JamStarterKitSetup.AudioLibraryPath);
        if (library == null)
        {
            Debug.LogError($"[Audio] {JamStarterKitSetup.AudioLibraryPath} not found. Run Tools > Jam Starter Kit > Setup Project first.");
            return;
        }

        string selected = EditorUtility.OpenFolderPanel("Select audio folder", Application.dataPath, "");
        if (string.IsNullOrEmpty(selected))
            return;

        string projectRoot = Application.dataPath.Replace('\\', '/');
        string folder = selected.Replace('\\', '/');
        if (!folder.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[Audio] The folder must be inside this project's Assets folder.");
            return;
        }

        string assetFolder = "Assets" + folder.Substring(projectRoot.Length);
        library.RebuildCache();

        List<string> clipPaths = AssetDatabase.FindAssets("t:AudioClip", new[] { assetFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .ToList();

        int assigned = 0;
        List<string> unmatched = new List<string>();
        // Generic Enemy_ clips go last so they only fill entries no specific clip claimed.
        foreach (string assetPath in clipPaths.OrderBy(path => IsGenericEnemy(Path.GetFileNameWithoutExtension(path))))
        {
            string clipName = Path.GetFileNameWithoutExtension(assetPath);
            bool generic = IsGenericEnemy(clipName);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);

            int matches = 0;
            foreach (string target in TargetNames(clipName))
            {
                if (!library.TryGetEntry(target, out AudioEntry entry) || (generic && entry.clip != null))
                    continue;

                entry.clip = clip;
                matches++;
            }

            if (matches == 0)
                unmatched.Add(clipName);
            assigned += matches;
        }

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Audio] Assigned {assigned} library entr{(assigned == 1 ? "y" : "ies")} from {assetFolder}.");
        if (unmatched.Count > 0)
            Debug.LogWarning($"[Audio] No library entry for: {string.Join(", ", unmatched)}. Rename those files to an entry name or assign them manually.");
    }

    private static bool IsGenericEnemy(string clipName)
    {
        return clipName.StartsWith(GenericEnemyPrefix, StringComparison.Ordinal);
    }

    private static IEnumerable<string> TargetNames(string clipName)
    {
        Match range = RangePattern.Match(clipName);
        if (range.Success)
        {
            string prefix = range.Groups["prefix"].Value;
            int from = int.Parse(range.Groups["from"].Value);
            int to = int.Parse(range.Groups["to"].Value);
            for (int n = from; n <= to; n++)
                yield return prefix + n;
            yield break;
        }

        if (IsGenericEnemy(clipName))
        {
            string action = clipName.Substring(GenericEnemyPrefix.Length);
            foreach (string enemyPrefix in EnemyPrefixes)
                yield return enemyPrefix + action;
            yield break;
        }

        yield return clipName;
    }
}
