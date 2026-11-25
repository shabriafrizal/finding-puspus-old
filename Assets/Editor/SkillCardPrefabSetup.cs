using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Turns the HUD skill cards into authored UI:
///
///   Assets/Prefabs/UI/SkillCard.prefab
///
/// The prefab is built once from the runtime card layout, so the script stays
/// the single source of the layout; after that the prefab is what you edit.
/// HUD.prefab's SkillBar gets three instances (Slot_1..3) and SkillBarUI's
/// cardPrefab is wired, so a scene without those instances still spawns cards.
///
/// Run from Tools > Roguelike Kit > Create Skill Card Prefab.
/// Safe to re-run: an existing prefab and existing instances are reused.
/// </summary>
public static class SkillCardPrefabSetup
{
    private const string MenuPath = "Tools/Roguelike Kit/Create Skill Card Prefab";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string PrefabPath = PrefabFolder + "/SkillCard.prefab";
    private const string HudPath = PrefabFolder + "/HUD.prefab";
    private const string CardSpritePath = "Assets/Art/UI/CardRounded.png";
    private const float CardWidth = 160f;
    private const float CardHeight = 220f;
    private const float CardGap = 174f;

    [MenuItem(MenuPath, false, 7)]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Skill Card Prefab", "Exit Play Mode first.", "OK");
            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Skill Card Prefab", "Close Prefab Mode first.", "OK");
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (prefab == null)
            prefab = BuildPrefab();

        if (prefab == null)
            return;

        if (!UpgradeHud(prefab))
            return;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Skill Card] Prefab ready at {PrefabPath}; edit it to restyle every HUD skill card.");
    }

    /// <summary>Copies the legacy Slot_1, skins it with the runtime card layers and saves it.</summary>
    private static GameObject BuildPrefab()
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);

        if (hudPrefab == null)
        {
            Debug.LogError($"[Skill Card] Missing {HudPath}.");
            return null;
        }

        JamSetupUtils.EnsureFolder(PrefabFolder);

        Scene workScene = JamSetupUtils.BeginWorkScene(out Scene previousScene, out bool createdTemporaryScene);
        GameObject hud = null;
        GameObject root = null;

        try
        {
            hud = Object.Instantiate(hudPrefab);
            root = new GameObject("SkillCardBuild", typeof(RectTransform));

            Transform slot = hud.transform.Find("SkillBar/Slot_1");
            GameObject card;

            if (slot != null)
            {
                card = Object.Instantiate(slot.gameObject, root.transform, false);
            }
            else
            {
                // HUD.prefab was already converted (or its slots were removed):
                // start from an empty card and let AuthorCards() build the layers.
                card = BuildCardSkeleton(root.transform);
            }

            card.name = "Slot_1";

            SkillBarUI builder = root.AddComponent<SkillBarUI>();
            builder.AuthorCards();

            // The runtime builder only disables the old key backing; the card does not use it.
            Transform keyBacking = FindDeepChild(card.transform, "KeyBacking");

            if (keyBacking != null)
                Object.DestroyImmediate(keyBacking.gameObject);

            SwapGeneratedSprites(card);

            card.name = "SkillCard";
            ((RectTransform)card.transform).anchoredPosition = Vector2.zero;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(card, PrefabPath, out bool success);
            return success ? saved : null;
        }
        finally
        {
            if (root != null)
                Object.DestroyImmediate(root);

            if (hud != null)
                Object.DestroyImmediate(hud);

            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    /// <summary>
    /// Empty card with the leaves SkillBarUI binds (Icon/Glyph/Cooldown/Name/
    /// Status/Key). AuthorCards() adds the frame, panel, header, badge and crosses.
    /// </summary>
    private static GameObject BuildCardSkeleton(Transform parent)
    {
        GameObject card = new GameObject("Slot_1", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);

        Vector2 center = new Vector2(0.5f, 0.5f);
        Transform slot = card.transform;

        SkillUIUtility.CreateImage(slot, "Icon", center, Vector2.zero, new Vector2(80f, 80f), Color.white);
        SkillUIUtility.CreateImage(slot, "Cooldown", center, Vector2.zero, new Vector2(120f, 178f), Color.white);
        SkillUIUtility.CreateText(slot, "Glyph", "", 46, Color.white, TextAlignmentOptions.Center, center, Vector2.zero, new Vector2(90f, 90f));
        SkillUIUtility.CreateText(slot, "Name", "", 16, Color.white, TextAlignmentOptions.Center, center, Vector2.zero, new Vector2(100f, 26f));
        SkillUIUtility.CreateText(slot, "Status", "", 14, Color.white, TextAlignmentOptions.Center, center, Vector2.zero, new Vector2(120f, 26f));
        SkillUIUtility.CreateText(slot, "Key", "", 16, Color.white, TextAlignmentOptions.Center, center, Vector2.zero, new Vector2(38f, 22f));

        return card;
    }

    /// <summary>
    /// The runtime skin uses generated sprites, which cannot live in a prefab.
    /// Swap them for the builtin UI sprite so every layer references a real
    /// asset you can replace in the prefab Inspector.
    /// </summary>
    private static void SwapGeneratedSprites(GameObject card)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardSpritePath);

        if (sprite == null)
            sprite = JamSetupUtils.GetBuiltinUISprite("UISprite");

        foreach (Image image in card.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null || AssetDatabase.Contains(image.sprite))
                continue;

            image.sprite = sprite;

            if (image.name.StartsWith("Cross"))
                image.type = Image.Type.Simple;
            else if (image.type != Image.Type.Filled)
                image.type = Image.Type.Sliced;
        }
    }

    /// <summary>Replaces the legacy Slot_N with card instances and wires SkillBarUI.cardPrefab.</summary>
    private static bool UpgradeHud(GameObject cardPrefab)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(HudPath);

        if (contents == null)
        {
            Debug.LogError($"[Skill Card] Could not open {HudPath}.");
            return false;
        }

        try
        {
            Transform bar = contents.transform.Find("SkillBar");

            if (bar == null)
            {
                Debug.LogError("[Skill Card] HUD.prefab has no SkillBar.");
                return false;
            }

            for (int i = 0; i < SkillSlotController.SlotCount; i++)
            {
                Transform legacy = bar.Find($"Slot_{i + 1}");

                if (legacy != null && !PrefabUtility.IsPartOfPrefabInstance(legacy.gameObject))
                    Object.DestroyImmediate(legacy.gameObject);
            }

            for (int i = 0; i < SkillSlotController.SlotCount; i++)
            {
                string name = $"Slot_{i + 1}";

                if (bar.Find(name) != null)
                    continue;

                GameObject created = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, bar);
                created.name = name;
                created.transform.SetSiblingIndex(i);

                RectTransform rect = created.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(CardWidth, CardHeight);
                rect.anchoredPosition = new Vector2((i - 1) * CardGap, 0f);
            }

            SkillBarUI barUI = bar.GetComponent<SkillBarUI>();

            if (barUI == null)
                barUI = bar.gameObject.AddComponent<SkillBarUI>();

            JamSetupUtils.SetObjectField(barUI, "cardPrefab", cardPrefab.GetComponent<RectTransform>());

            return PrefabUtility.SaveAsPrefabAsset(contents, HudPath, out bool success) != null && success;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        Transform direct = parent.Find(name);
        if (direct != null)
            return direct;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeepChild(parent.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }
}
