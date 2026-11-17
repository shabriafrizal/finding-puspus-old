using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Shared helpers for the Jam Starter Kit editor setup.</summary>
internal static class JamSetupUtils
{
    public const string PlaceholderSpritePath = "Assets/Art/PlaceholderSquare.png";

    public static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folderName = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, folderName);
    }

    /// <summary>
    /// Returns a scene that generated objects can live in. When the active
    /// scene is a real asset we create an additive temp scene so the user's
    /// scene is never dirtied. In batch mode the active scene is untitled,
    /// which can be used directly (NewScene cannot be called additively from
    /// an unsaved scene).
    /// </summary>
    public static Scene BeginWorkScene(out Scene previousScene, out bool createdTemporaryScene)
    {
        previousScene = SceneManager.GetActiveScene();

        if (string.IsNullOrEmpty(previousScene.path))
        {
            createdTemporaryScene = false;
            return previousScene;
        }

        createdTemporaryScene = true;
        Scene tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(tempScene);
        return tempScene;
    }

    public static void EndWorkScene(Scene workScene, Scene previousScene, bool createdTemporaryScene)
    {
        if (!createdTemporaryScene)
            return;

        if (previousScene.IsValid())
            SceneManager.SetActiveScene(previousScene);

        EditorSceneManager.CloseScene(workScene, true);
    }

    public static void SetObjectField(Object target, string propertyName, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[Jam] '{propertyName}' was not found on {target.GetType().Name}.");
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetStringField(Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[Jam] '{propertyName}' was not found on {target.GetType().Name}.");
            return;
        }

        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetBoolField(Object target, string propertyName, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[Jam] '{propertyName}' was not found on {target.GetType().Name}.");
            return;
        }

        property.boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetFloatField(Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[Jam] '{propertyName}' was not found on {target.GetType().Name}.");
            return;
        }

        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetIntField(Object target, string propertyName, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"[Jam] '{propertyName}' was not found on {target.GetType().Name}.");
            return;
        }

        property.intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static TMP_FontAsset GetFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    /// <summary>Creates a 1x1-metre white sprite asset used by the demo scene.</summary>
    public static Sprite GetOrCreatePlaceholderSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        if (existing != null)
            return existing;

        EnsureFolder("Assets/Art");

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(255, 255, 255, 255);

        texture.SetPixels32(pixels);
        texture.Apply();

        File.WriteAllBytes(PlaceholderSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(PlaceholderSpritePath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = size;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
    }

    public static Sprite GetBuiltinUISprite(string spriteName)
    {
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>($"UI/Skin/{spriteName}.psd");
        return sprite != null ? sprite : GetOrCreatePlaceholderSprite();
    }

    public static DefaultControls.Resources GetDefaultControlResources()
    {
        return new DefaultControls.Resources
        {
            standard = GetBuiltinUISprite("UISprite"),
            background = GetBuiltinUISprite("Background"),
            inputField = GetBuiltinUISprite("InputFieldBackground"),
            knob = GetBuiltinUISprite("Knob"),
            checkmark = GetBuiltinUISprite("Checkmark"),
            dropdown = GetBuiltinUISprite("DropdownArrow"),
            mask = GetBuiltinUISprite("UIMask")
        };
    }

    public static GameObject CreateCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return go;
    }

    public static GameObject CreateContainer(Transform parent, string name, bool startActive = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        go.SetActive(startActive);
        return go;
    }

    public static GameObject CreatePanel(Transform parent, string name, Color color, bool startActive = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        go.SetActive(startActive);
        return go;
    }

    public static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        string content,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size,
        Vector2 pivot,
        bool bold = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = GetFont();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        if (bold)
            text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = false;

        return text;
    }

    public static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size,
        int fontSize = 28)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = GetBuiltinUISprite("UISprite");
        image.type = Image.Type.Sliced;
        image.color = new Color(0.20f, 0.25f, 0.38f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;

        TextMeshProUGUI text = CreateText(
            go.transform, "Label", label, fontSize, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero,
            size - new Vector2(16f, 8f), new Vector2(0.5f, 0.5f));

        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(8f, 4f);
        text.rectTransform.offsetMax = new Vector2(-8f, -4f);
        text.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        return button;
    }

    public static Slider CreateSlider(
        Transform parent,
        string name,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        GameObject go = DefaultControls.CreateSlider(GetDefaultControlResources());
        go.name = name;
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = OptionsManager.MinVolume;
        slider.maxValue = 1f;
        return slider;
    }

    public static Toggle CreateToggle(
        Transform parent,
        string name,
        string label,
        Vector2 anchor,
        Vector2 anchoredPosition,
        int fontSize = 26)
    {
        GameObject go = DefaultControls.CreateToggle(GetDefaultControlResources());
        go.name = name;
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(280f, 32f);

        // Replace the legacy uGUI label with a TMP label so the demo uses one font.
        Transform legacyLabel = go.transform.Find("Label");
        if (legacyLabel != null)
            Object.DestroyImmediate(legacyLabel.gameObject);

        CreateText(
            go.transform, "Label", label, fontSize, Color.white,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f),
            new Vector2(42f, 0f), new Vector2(220f, 30f), new Vector2(0f, 0.5f));

        Toggle toggle = go.GetComponent<Toggle>();
        toggle.isOn = true;
        return toggle;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }
}
