using TMPro;
using UnityEngine;

/// <summary>
/// Spawns floating damage numbers in a dedicated world-space canvas. Call
/// <see cref="Spawn"/> from any damage source. Default and Critical hits use
/// separate <see cref="DamageTextStyle"/> settings, so criticals can be larger,
/// a different colour and use a more dramatic pop/shake animation.
/// </summary>
public class FloatingDamageTextSystem : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_FontAsset font;

    [Header("Spawn")]
    [SerializeField] private float canvasScale = 0.01f;
    [Tooltip("Random horizontal offset in world units so rapid hits do not overlap perfectly.")]
    [SerializeField] private float horizontalJitter = 0.15f;

    [Header("Default Damage")]
    [SerializeField] private DamageTextStyle defaultStyle = new DamageTextStyle();

    [Header("Critical Damage")]
    [SerializeField] private DamageTextStyle criticalStyle = new DamageTextStyle
    {
        fontSize = 64f,
        color = new Color32(0x64, 0x3C, 0x29, 0xFF),
        fontStyle = FontStyles.Bold,
        lifetime = 1.1f,
        riseDistance = 1.8f,
        fadeStart = 0.68f,
        scaleCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.10f, 1.65f),
            new Keyframe(0.25f, 0.90f),
            new Keyframe(0.42f, 1.18f),
            new Keyframe(0.65f, 1f)),
        shakeAmplitude = 0.12f,
        shakeFrequency = 32f,
        rotationAmplitude = 9f
    };

    private static FloatingDamageTextSystem instance;

    private Canvas runtimeCanvas;

    public static FloatingDamageTextSystem Instance
    {
        get
        {
            if (instance == null)
                instance = FindAnyObjectByType<FloatingDamageTextSystem>();

            if (instance == null)
                instance = CreateRuntimeInstance();

            return instance;
        }
    }

    /// <summary>
    /// Shows a damage number at a world position.
    /// </summary>
    public static void Spawn(Vector3 worldPosition, float amount, DamageMode mode)
    {
        if (amount <= 0f)
            return;

        Instance.SpawnInternal(worldPosition, amount, mode);
    }

    /// <summary>Shows a damage number for a <see cref="DamageInfo"/> payload.</summary>
    public static void Spawn(Vector3 worldPosition, DamageInfo damage)
    {
        Spawn(worldPosition, damage.Amount, damage.Mode);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        EnsureCanvas();
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        instance = null;

        if (runtimeCanvas != null)
            Destroy(runtimeCanvas.gameObject);
    }

    private void SpawnInternal(Vector3 worldPosition, float amount, DamageMode mode)
    {
        EnsureCanvas();

        DamageTextStyle style = mode == DamageMode.Critical ? criticalStyle : defaultStyle;
        if (style == null)
            style = defaultStyle != null ? defaultStyle : new DamageTextStyle();

        Vector3 jitter = Vector3.right * Random.Range(-horizontalJitter, horizontalJitter);
        Vector3 spawnPosition = worldPosition + jitter;

        GameObject textObject = new GameObject("DamageText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.SetActive(false);
        textObject.transform.SetParent(runtimeCanvas.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(320f, 120f);
        rect.position = spawnPosition;

        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.text = Mathf.Max(1, Mathf.RoundToInt(amount)).ToString();
        label.fontSize = style.fontSize;
        label.color = style.color;
        label.fontStyle = style.fontStyle;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.enableAutoSizing = false;

        FloatingDamageText popup = textObject.AddComponent<FloatingDamageText>();
        popup.Initialize(label, style, spawnPosition);

        textObject.SetActive(true);
    }

    private void EnsureCanvas()
    {
        if (runtimeCanvas != null)
            return;

        GameObject canvasObject = new GameObject("Floating Damage Text Canvas",
            typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.position = Vector3.zero;
        canvasObject.transform.rotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * canvasScale;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        // Above the health bars (200) and alert icons (210).
        canvas.sortingOrder = 300;

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1f, 1f);
        runtimeCanvas = canvas;
    }

    private static FloatingDamageTextSystem CreateRuntimeInstance()
    {
        GameObject systemObject = new GameObject("Floating Damage Text System");
        return systemObject.AddComponent<FloatingDamageTextSystem>();
    }
}
