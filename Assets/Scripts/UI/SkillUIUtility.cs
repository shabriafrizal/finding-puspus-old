using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Result of reading input while a keybind is listening.</summary>
public enum BindingInputResult { None, Captured, Cancelled }

/// <summary>
/// Small helpers for UI that is created at runtime. Using these means the
/// skill HUD and keybind menu appear even when the scene was never touched by
/// an editor setup step.
/// </summary>
public static class SkillUIUtility
{
    private static Sprite whiteSprite;
    private static readonly System.Collections.Generic.Dictionary<int, Sprite> roundedSprites = new System.Collections.Generic.Dictionary<int, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        whiteSprite = null;
        roundedSprites.Clear();
    }

    public static Sprite WhiteSprite
    {
        get
        {
            if (whiteSprite != null)
                return whiteSprite;

            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);

            texture.SetPixels32(pixels);
            texture.Apply();

            whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            whiteSprite.hideFlags = HideFlags.HideAndDontSave;
            return whiteSprite;
        }
    }

    /// <summary>
    /// White 9-sliced rounded rectangle with anti-aliased corners. Tint it with
    /// Image.color; the sprite is cached per radius.
    /// </summary>
    public static Sprite RoundedSprite(int radius)
    {
        if (roundedSprites.TryGetValue(radius, out Sprite cached) && cached != null)
            return cached;

        int size = radius * 2 + 16;
        float half = size * 0.5f;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Signed distance to a rounded box; alpha fades over one pixel.
                float px = Mathf.Abs(x + 0.5f - half) - half + radius;
                float py = Mathf.Abs(y + 0.5f - half) - half + radius;
                float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                byte alpha = (byte)(Mathf.Clamp01(0.5f - distance) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        float border = radius + 1f;
        Sprite sprite = Sprite.Create(
            texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        roundedSprites[radius] = sprite;
        return sprite;
    }


    /// <summary>Short display name for a key, e.g. Digit1 -> "1".</summary>
    public static string KeyLabel(Key key)
    {
        if (key == Key.None)
            return "-";

        string name = key.ToString();
        if (name.StartsWith("Digit"))
            return name.Substring(5);

        switch (name)
        {
            case "Space": return "SPACE";
            case "LeftShift": return "L-SHIFT";
            case "RightShift": return "R-SHIFT";
            case "LeftCtrl": return "L-CTRL";
            case "RightCtrl": return "R-CTRL";
            case "LeftAlt": return "L-ALT";
            case "RightAlt": return "R-ALT";
            case "Escape": return "ESC";
            case "Backquote": return "`";
            case "Semicolon": return ";";
            case "Quote": return "'";
            case "Slash": return "/";
            case "Backslash": return "\\";
            case "Comma": return ",";
            case "Period": return ".";
            case "Minus": return "-";
            case "Equals": return "=";
            case "LeftBracket": return "[";
            case "RightBracket": return "]";
            default: return name.ToUpperInvariant();
        }
    }

    /// <summary>Display name for any binding (keyboard, mouse button or wheel).</summary>
    public static string BindingLabel(SkillBinding binding, bool compact = false)
    {
        switch (binding.kind)
        {
            case SkillBindingKind.Key:
                return KeyLabel(binding.key);

            case SkillBindingKind.MouseButton:
                switch (binding.mouseButton)
                {
                    case SkillMouseButton.Right: return "RMB";
                    case SkillMouseButton.Middle: return "MMB";
                    case SkillMouseButton.Back: return "M4";
                    case SkillMouseButton.Forward: return "M5";
                    default: return "MOUSE";
                }

            case SkillBindingKind.ScrollUp:
                return compact ? "W↑" : "WHEEL UP";

            case SkillBindingKind.ScrollDown:
                return compact ? "W↓" : "WHEEL DOWN";

            default:
                return "-";
        }
    }

    /// <summary>
    /// Reads the next key / mouse button / wheel direction pressed this frame
    /// while a keybind is listening. Left click is skipped because it shoots.
    /// </summary>
    public static BindingInputResult ReadBindingInput(out SkillBinding binding)
    {
        binding = default;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            return BindingInputResult.Cancelled;

        if (mouse != null)
        {
            if (mouse.rightButton.wasPressedThisFrame)
            {
                binding = SkillBinding.FromMouseButton(SkillMouseButton.Right);
                return BindingInputResult.Captured;
            }

            if (mouse.middleButton.wasPressedThisFrame)
            {
                binding = SkillBinding.FromMouseButton(SkillMouseButton.Middle);
                return BindingInputResult.Captured;
            }

            if (mouse.backButton.wasPressedThisFrame)
            {
                binding = SkillBinding.FromMouseButton(SkillMouseButton.Back);
                return BindingInputResult.Captured;
            }

            if (mouse.forwardButton.wasPressedThisFrame)
            {
                binding = SkillBinding.FromMouseButton(SkillMouseButton.Forward);
                return BindingInputResult.Captured;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                binding = SkillBinding.FromScroll(scroll > 0f);
                return BindingInputResult.Captured;
            }
        }

        if (keyboard != null)
        {
            foreach (var control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame)
                    continue;

                Key key = control.keyCode;
                if (key == Key.None)
                    continue;

                binding = SkillBinding.FromKey(key);
                return BindingInputResult.Captured;
            }
        }

        return BindingInputResult.None;
    }

    public static Canvas GetOrCreateCanvas()
    {
        // Prefer a screen-space canvas; world-space canvases (e.g. floating
        // damage text) must never host the HUD. The [SYSTEMS] prefab keeps its
        // own full-screen fade canvas alive across scenes (sorting 1000), so
        // pick the canvas that actually owns the HUD, else the lowest sorting
        // order — never the fade overlay.
        Canvas cameraCanvas = null;
        Canvas overlayCanvas = null;

        foreach (Canvas candidate in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (candidate.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                if (candidate.transform.Find("HUD") != null)
                {
                    EnsureEventSystem();
                    return candidate;
                }

                if (overlayCanvas == null || candidate.sortingOrder < overlayCanvas.sortingOrder)
                    overlayCanvas = candidate;
                continue;
            }

            if (cameraCanvas == null && candidate.renderMode == RenderMode.ScreenSpaceCamera)
                cameraCanvas = candidate;
        }

        if (overlayCanvas != null)
        {
            EnsureEventSystem();
            return overlayCanvas;
        }

        if (cameraCanvas != null)
        {
            EnsureEventSystem();
            return cameraCanvas;
        }

        GameObject go = new GameObject("SkillCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static Image CreateImage(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = WhiteSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI CreateText(
        Transform parent, string name, string content, int fontSize, Color color,
        TextAlignmentOptions alignment, Vector2 anchor, Vector2 position, Vector2 size, bool bold = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        if (bold)
            text.fontStyle = FontStyles.Bold;

        return text;
    }

    public static Button CreateButton(
        Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size, int fontSize = 24)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = WhiteSprite;
        image.color = new Color(0.18f, 0.23f, 0.35f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        TextMeshProUGUI text = CreateText(
            go.transform, "Label", label, fontSize, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(12f, 6f));

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(6f, 3f);
        textRect.offsetMax = new Vector2(-6f, -3f);

        UIButtonJuice.Attach(button);
        return button;
    }
}
