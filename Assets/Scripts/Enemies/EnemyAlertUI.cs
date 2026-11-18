using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// World-space "!" alert icon above an enemy. Decoupled from AI logic: it only
/// subscribes to <see cref="EnemyBase.StateChanged"/> and reacts to
/// <see cref="EnemyState.Standby"/>. If no canvas/icon is assigned it builds a
/// small world-space canvas at runtime, so a prefab only needs this component.
///
/// The icon pops in exactly once per Idle → Standby edge (never on Attack, so
/// walking in and out of range cannot spam it), reports its pop duration to the
/// enemy so standby waits for the animation, and then reports when the pop has
/// finished. It stays put for <see cref="displayDuration"/> seconds, fades out,
/// and always billboards toward <see cref="Camera.main"/> in LateUpdate.
/// </summary>
public class EnemyAlertUI : MonoBehaviour
{
    private enum VisualState
    {
        Hidden,
        Popping,
        Holding,
        Fading
    }

    [Header("Binding")]
    [Tooltip("Enemy to follow. Auto-finds an EnemyBase on this object or a parent.")]
    [SerializeField] private EnemyBase enemy;

    [Header("Visuals (auto-created when empty)")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform iconRoot;
    [SerializeField] private TMP_Text iconText;

    [Header("Icon")]
    [SerializeField] private string alertGlyph = "!";
    [SerializeField] private Color alertColor = new Color(1f, 0.35f, 0.1f, 1f);
    [Min(1f)]
    [SerializeField] private float fontSize = 72f;
    [SerializeField] private int sortingOrder = 210;

    [Header("Placement")]
    [Tooltip("World-space offset from the enemy pivot. +Y puts the icon above the head.")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.9f, 0f);

    [SerializeField] private bool faceCamera = true;

    [Header("Animation")]
    [Min(0f)]
    [SerializeField] private float popDuration = 0.18f;

    [Tooltip("Peak scale multiplier during the pop.")]
    [Min(1f)]
    [SerializeField] private float popScale = 1.35f;

    [Tooltip("Seconds visible after the pop. 0 = stay visible while Standby/Attack.")]
    [Min(0f)]
    [SerializeField] private float displayDuration = 1.5f;

    [Tooltip("Hide the icon as soon as the enemy commits to the attack, instead of letting " +
             "displayDuration finish. Keeps the chase visually clean.")]
    [SerializeField] private bool hideWhenAttacking;

    [Min(0f)]
    [SerializeField] private float fadeDuration = 0.2f;

    private VisualState visualState = VisualState.Hidden;
    private float stateTime;
    private Camera cachedCamera;
    private bool subscribed;

    private void Awake()
    {
        ResolveEnemy();
        EnsureVisuals();
    }

    private void OnEnable()
    {
        ResolveEnemy();
        EnsureVisuals();
        Subscribe();
        ReportPopDurationToEnemy();

        if (enemy != null && enemy.State == EnemyState.Standby)
            Show();
        else
            HideImmediately();
    }

    private void OnDisable()
    {
        Unsubscribe();

        // Reset the animation so a re-enable during Standby pops again instead
        // of restoring an invisible "Holding" icon.
        visualState = VisualState.Hidden;
        stateTime = 0f;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        if (visualState == VisualState.Hidden || canvasGroup == null || iconRoot == null)
            return;

        // Unscaled time keeps the feedback responsive while the game is paused.
        stateTime += Time.unscaledDeltaTime;

        switch (visualState)
        {
            case VisualState.Popping:
                UpdatePop();
                break;

            case VisualState.Holding:
                iconRoot.localScale = Vector3.one;

                if (displayDuration > 0f && stateTime >= displayDuration)
                {
                    visualState = VisualState.Fading;
                    stateTime = 0f;
                }

                break;

            case VisualState.Fading:
                float fadeProgress = fadeDuration > 0f
                    ? Mathf.Clamp01(stateTime / fadeDuration)
                    : 1f;

                canvasGroup.alpha = 1f - fadeProgress;

                if (fadeProgress >= 1f)
                {
                    visualState = VisualState.Hidden;
                    canvasGroup.alpha = 0f;
                }

                break;
        }
    }

    private void LateUpdate()
    {
        if (enemy == null || canvasGroup == null)
            return;

        Transform canvasTransform = canvasGroup.transform;
        canvasTransform.position = enemy.transform.position + worldOffset;

        if (!faceCamera)
            return;

        if (cachedCamera == null)
            cachedCamera = Camera.main;

        if (cachedCamera != null)
            canvasTransform.rotation = cachedCamera.transform.rotation;
    }

    private void HandleStateChanged(EnemyState state)
    {
        if (canvasGroup == null)
            return;

        switch (state)
        {
            case EnemyState.Standby:
                // One "!" per alert. Attack never re-shows it, so ranging in and
                // out of the attack distance cannot spam the indicator.
                Show();
                break;

            case EnemyState.Idle:
            case EnemyState.Dead:
                HideImmediately();
                break;

            case EnemyState.Attack:
                if (hideWhenAttacking)
                    HideImmediately();

                // Otherwise keep the current pop/hold running. displayDuration
                // decides when it disappears; with 0 it stays for the fight.
                break;
        }
    }

    private void UpdatePop()
    {
        if (iconRoot == null)
            return;

        float progress = popDuration > 0f ? Mathf.Clamp01(stateTime / popDuration) : 1f;

        if (progress >= 1f)
        {
            visualState = VisualState.Holding;
            stateTime = 0f;
            iconRoot.localScale = Vector3.one;

            // Tell the AI the ! has finished playing; Standby uses this instead
            // of guessing how long the animation takes.
            if (enemy != null)
                enemy.OnAlertIndicatorShown();

            return;
        }

        // Start at 1x, bulge to popScale at the midpoint, settle back to 1x.
        float scale = 1f + Mathf.Sin(progress * Mathf.PI) * Mathf.Max(0f, popScale - 1f);
        iconRoot.localScale = Vector3.one * scale;
    }

    private void Show()
    {
        if (canvasGroup == null)
            return;

        // Re-entrant shows (domain reload off, re-enable, alert broadcast on the
        // same frame) must not restart the pop and look like a spam burst.
        if (visualState == VisualState.Popping || visualState == VisualState.Holding)
            return;

        visualState = VisualState.Popping;
        stateTime = 0f;
        canvasGroup.alpha = 1f;

        if (iconRoot != null)
            iconRoot.localScale = Vector3.one;
    }

    private void HideImmediately()
    {
        visualState = VisualState.Hidden;
        stateTime = 0f;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (iconRoot != null)
            iconRoot.localScale = Vector3.one;
    }

    private void ResolveEnemy()
    {
        if (enemy == null)
            enemy = GetComponentInParent<EnemyBase>();
    }

    /// <summary>
    /// Lets the enemy's Standby state wait for the real pop animation length
    /// instead of a hard-coded guess.
    /// </summary>
    private void ReportPopDurationToEnemy()
    {
        if (enemy != null)
            enemy.SetAlertIndicatorDuration(popDuration);
    }

    private void Subscribe()
    {
        if (subscribed || enemy == null)
            return;

        enemy.StateChanged += HandleStateChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed)
            return;

        if (enemy != null)
            enemy.StateChanged -= HandleStateChanged;

        subscribed = false;
    }

    /// <summary>
    /// Resolves the optional serialized references. Anything missing is built
    /// under this transform so the component has zero mandatory wiring.
    /// </summary>
    private void EnsureVisuals()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            Transform existing = transform.Find("EnemyAlertCanvas");
            if (existing != null)
                canvasGroup = existing.GetComponent<CanvasGroup>();
        }

        if (canvasGroup == null)
            CreateWorldSpaceCanvas();

        if (canvasGroup == null)
            return;

        if (iconRoot == null)
        {
            Transform found = canvasGroup.transform.Find("AlertIcon");
            iconRoot = found as RectTransform;

            if (iconRoot == null)
                CreateIcon();
        }

        if (iconText == null && iconRoot != null)
            iconText = iconRoot.GetComponent<TMP_Text>();

        if (iconText == null && iconRoot != null)
            iconText = iconRoot.GetComponentInChildren<TMP_Text>(true);

        if (iconText == null)
            return;

        iconText.text = alertGlyph;
        iconText.color = alertColor;
        iconText.fontSize = fontSize;
    }

    private void CreateWorldSpaceCanvas()
    {
        GameObject canvasObject = new GameObject(
            "EnemyAlertCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup));

        canvasObject.transform.SetParent(transform, false);

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(64f, 64f);
        canvasRect.localScale = Vector3.one * 0.01f;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localPosition = Vector3.zero;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        canvasGroup = canvasObject.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        CreateIcon();
    }

    private void CreateIcon()
    {
        if (canvasGroup == null)
            return;

        GameObject iconObject = new GameObject(
            "AlertIcon",
            typeof(RectTransform),
            typeof(TextMeshProUGUI));

        iconObject.transform.SetParent(canvasGroup.transform, false);

        iconRoot = iconObject.GetComponent<RectTransform>();
        iconRoot.anchorMin = new Vector2(0.5f, 0.5f);
        iconRoot.anchorMax = new Vector2(0.5f, 0.5f);
        iconRoot.pivot = new Vector2(0.5f, 0.5f);
        iconRoot.anchoredPosition = Vector2.zero;
        iconRoot.sizeDelta = new Vector2(64f, 64f);

        iconText = iconObject.GetComponent<TextMeshProUGUI>();
        iconText.text = alertGlyph;
        iconText.fontSize = fontSize;
        iconText.color = alertColor;
        iconText.fontStyle = FontStyles.Bold;
        iconText.alignment = TextAlignmentOptions.Center;
        iconText.raycastTarget = false;

        if (TMP_Settings.defaultFontAsset != null)
            iconText.font = TMP_Settings.defaultFontAsset;
        else
            Debug.LogWarning($"{name}: TMP Essentials are missing; import them for the alert icon font.", this);
    }
}
