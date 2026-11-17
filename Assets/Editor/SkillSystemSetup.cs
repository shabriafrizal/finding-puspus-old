using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Optional editor setup. Creates the skill assets in Resources/Skills (so they
/// load at runtime), rebuilds the seven stat upgrades plus the three skill
/// upgrades, deletes the removed stats, adds SkillSlotController to the player
/// prefab and stamps the current content version and pool into Level_01.
///
/// The game also runs without this menu: missing assets, slots and HUD are
/// created at runtime. Running it simply makes everything editable as assets.
/// </summary>
public static class SkillSystemSetup
{
    private const string ScenePath = "Assets/Scenes/Level_01.unity";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player/RoguelikePlayer.prefab";
    private const string SkillsFolder = "Assets/Resources/Skills";
    private const string UpgradesRoot = "Assets/ScriptableObjects/Upgrades";
    private const string StatsFolder = UpgradesRoot + "/Stats";
    private const string ActiveFolder = UpgradesRoot + "/Active";

    [MenuItem("Tools/Roguelike Kit/Install Skill System", false, 3)]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Skills] Exit Play Mode before installing the skill system.");
            return;
        }

        JamSetupUtils.EnsureFolder(SkillsFolder);
        JamSetupUtils.EnsureFolder(StatsFolder);
        JamSetupUtils.EnsureFolder(ActiveFolder);

        SkillLibrary.ResetCache();
        UpgradeLibrary.ResetCache();

        Dictionary<SkillType, SkillData> skills = CreateSkillAssets();
        DeleteRemovedAssets();

        var pool = new List<UpgradeData>();
        pool.AddRange(CreateStatUpgrades());
        pool.AddRange(new[]
        {
            CreateActiveUpgrade("Upgrade_Dash", skills[SkillType.Dash]),
            CreateActiveUpgrade("Upgrade_BubbleShield", skills[SkillType.BubbleShield]),
            CreateActiveUpgrade("Upgrade_MultiShot", skills[SkillType.MultiShot])
        });

        AddSkillComponentToPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        WireScene(pool);

        SkillLibrary.ResetCache();
        UpgradeLibrary.ResetCache();
        Debug.Log("[Skills] Installed 7 stats + 3 skills. HUD and keybind menu are created at runtime.");
    }

    // ------------------------------------------------------------------
    // Assets
    // ------------------------------------------------------------------

    private static Dictionary<SkillType, SkillData> CreateSkillAssets()
    {
        var skills = new Dictionary<SkillType, SkillData>();

        foreach (SkillType type in System.Enum.GetValues(typeof(SkillType)))
        {
            string path = $"{SkillsFolder}/Skill_{type}.asset";
            SkillData asset = AssetDatabase.LoadAssetAtPath<SkillData>(path);

            if (asset == null)
            {
                asset = SkillLibrary.CreateDefault(type);
                asset.name = $"Skill_{type}";
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                asset.type = type;
                EditorUtility.SetDirty(asset);
            }

            skills[type] = asset;
        }

        return skills;
    }

    private static List<UpgradeData> CreateStatUpgrades()
    {
        var upgrades = new List<UpgradeData>();

        foreach (StatUpgradeDefinition definition in StatUpgradeDefinition.All)
        {
            upgrades.Add(EnsureStatUpgrade(
                $"Upgrade_{definition.Stat}",
                definition.Name,
                definition.Description,
                definition.Stat,
                definition.Bonus));
        }

        return upgrades;
    }

    private static UpgradeData EnsureStatUpgrade(string fileName, string title, string description, StatType stat, float bonus)
    {
        string path = $"{StatsFolder}/{fileName}.asset";
        UpgradeData upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);

        if (upgrade == null)
        {
            upgrade = UpgradeLibrary.CreateStatUpgrade(title, description, stat, bonus);
            upgrade.name = fileName;
            AssetDatabase.CreateAsset(upgrade, path);
            return upgrade;
        }

        upgrade.category = UpgradeCategory.Stat;
        upgrade.statType = stat;
        upgrade.percentBonus = bonus;
        EditorUtility.SetDirty(upgrade);
        return upgrade;
    }

    private static UpgradeData CreateActiveUpgrade(string fileName, SkillData skill)
    {
        string path = $"{ActiveFolder}/{fileName}.asset";
        UpgradeData upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);

        if (upgrade == null)
        {
            upgrade = UpgradeLibrary.CreateSkillUpgrade(skill);
            upgrade.name = fileName;
            AssetDatabase.CreateAsset(upgrade, path);
            return upgrade;
        }

        upgrade.category = UpgradeCategory.Active;
        upgrade.abilityID = skill.type.ToString();
        upgrade.skill = skill;
        upgrade.upgradeName = skill.skillName;
        upgrade.description = skill.description;
        EditorUtility.SetDirty(upgrade);
        return upgrade;
    }

    private static void DeleteRemovedAssets()
    {
        DeleteAsset($"{StatsFolder}/Upgrade_ProjectileSpeed.asset");
        DeleteAsset($"{StatsFolder}/Upgrade_ChargeSpeed.asset");
        DeleteAsset($"{UpgradesRoot}/Passive/Upgrade_LightFooted.asset");

        string passiveFolder = $"{UpgradesRoot}/Passive";
        if (AssetDatabase.IsValidFolder(passiveFolder) && Directory.GetFiles(passiveFolder).Length == 0)
            AssetDatabase.DeleteAsset(passiveFolder);

        AssetDatabase.Refresh();
    }

    private static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }

    // ------------------------------------------------------------------
    // Prefab / scene
    // ------------------------------------------------------------------

    private static void AddSkillComponentToPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null)
            return;

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (root.GetComponent<SkillSlotController>() == null)
                root.AddComponent<SkillSlotController>();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireScene(List<UpgradeData> pool)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogWarning("[Skills] Level_01 does not exist. Run Build Level 01, then Install Skill System.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath);

        PlayerStats player = Object.FindAnyObjectByType<PlayerStats>(FindObjectsInactive.Include);
        StageUpgradeUI upgradeUI = Object.FindAnyObjectByType<StageUpgradeUI>(FindObjectsInactive.Include);

        if (player == null || upgradeUI == null)
        {
            Debug.LogError("[Skills] Level_01 is missing the Player or StageUpgradeUI.");
            return;
        }

        SkillSlotController slots = player.GetComponent<SkillSlotController>();
        if (slots == null)
            slots = player.gameObject.AddComponent<SkillSlotController>();

        SerializedObject serialized = new SerializedObject(upgradeUI);
        serialized.FindProperty("skillSlots").objectReferenceValue = slots;
        serialized.FindProperty("contentVersion").intValue = UpgradeLibrary.ContentVersion;
        serialized.FindProperty("slotPicker").objectReferenceValue = null;

        SerializedProperty poolProperty = serialized.FindProperty("upgradePool");
        poolProperty.arraySize = pool.Count;
        for (int i = 0; i < pool.Count; i++)
            poolProperty.GetArrayElementAtIndex(i).objectReferenceValue = pool[i];

        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
