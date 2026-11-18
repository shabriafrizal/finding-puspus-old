using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Health bar that floats above an enemy. Every hit snaps the bar back to
/// <see cref="visibleAlpha"/> and restarts the inactivity timer. After
/// <see cref="hideDelay"/> seconds without damage the bar's opacity is lerped
/// to <see cref="hiddenAlpha"/> over <see cref="fadeDuration"/> seconds.
///
/// The bar binds to a <see cref="TrainingDummy"/> or to any <see cref="EnemyBase"/>
/// archetype and subscribes to that target's damage/death events. It can also be
/// driven manually through <see cref="ApplyDamage"/> / <see cref="NotifyDamaged"/>.
/// </summary>
public class EnemyHealthBarUI : MonoBehaviour
{
    [Header("Enemy")]
    [Tooltip("Target when the bar belongs to a TrainingDummy.")]
    [SerializeField] private TrainingDummy enemy;

    [Tooltip("Target when the bar belongs to an EnemyBase archetype (Melee, Ranged, Tanker or custom).")]
    [SerializeField] private EnemyBase enemyBase;

    [Header("Visuals")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private string healthFormat = "{0:0}/{1:0}";

    [Header("Damage Visibility")]
    [Tooltip("Seconds without damage before the bar starts fading out.")]
    [SerializeField] private float hideDelay = 3f;

    [Tooltip("Seconds the fade from visible to hidden takes.")]
    [SerializeField] private float fadeDuration = 0.5f;

    [SerializeField, Range(0f, 1f)] private float visibleAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0f;

    [Tooltip("When disabled, the bar stays hidden until the enemy takes its first damage.")]
    [SerializeField] private bool startVisible = false;

    [Header("Floating")]
    [Tooltip("Keep the bar positioned above the follow target every frame.")]
    [SerializeField] private bool followEnemy = true;
    [Tooltip("Defaults to the enemy transform when left empty.")]
    [SerializeField] private Transform followTarget;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private bool faceCamera = true;

    private static Sprite runtimeFillSprite;

    // Above the character Y-sort band (SpriteYSorter), so a bar is never covered
    // by a sprite standing in front of its enemy.
    private const int SortingOrder = 200;

    private float timeSinceDamage;
    private Camera cachedCamera;
    private bool subscribed;

    /// <summary>Current CanvasGroup alpha (0..1).</summary>
    public float Opacity => canvasGroup != null ? canvasGroup.alpha : 0f;

    /// <summary>True once the bar has finished fading to <see cref="hiddenAlpha"/>.</summary>
    public bool IsHidden => Mathf.Approximately(Opacity, hiddenAlpha);

    /// <summary>Seconds elapsed since the last damage event.</summary>
    public float TimeSinceDamage => timeSinceDamage;

    /// <summary>
    /// Builds a simple world-space health bar above a <see cref="TrainingDummy"/>.
    /// Pass an asset sprite when running in the editor so the serialized scene
    /// keeps a valid reference; at runtime a generated white sprite is used.
    /// </summary>
    public static EnemyHealthBarUI CreateWorldSpace(TrainingDummy target, Sprite fillSprite = null,
        TMP_FontAsset font = null)
    {
        if (target == null)
            return null;

        return CreateWorldSpace(target.transform, target.CurrentHealth, target.MaxHealth, fillSprite, font,
            bar => bar.Bind(target));
    }

    /// <summary>
    /// Builds a simple world-space health bar above any <see cref="EnemyBase"/>
    /// archetype. Enemies create one automatically on spawn; the overload is for
    /// editor tooling and custom spawners.
    /// </summary>
    public static EnemyHealthBarUI CreateWorldSpace(EnemyBase target, Sprite fillSprite = null,
        TMP_FontAsset font = null)
    {
        if (target == null)
            return null;

        return CreateWorldSpace(target.transform, target.CurrentHealth, target.MaxHealth, fillSprite, font,
            bar => bar.Bind(target));
    }

    private static EnemyHealthBarUI CreateWorldSpace(Transform target, float currentHealth, float maxHealth,
        Sprite fillSprite, TMP_FontAsset font, Action<EnemyHealthBarUI> bind)
    {
        GameObject barObject = new GameObject("EnemyHealthBar", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        barObject.SetActive(false);
        barObject.transform.SetParent(target, false);

        RectTransform barRect = barObject.GetComponent<RectTransform>();
        barRect.sizeDelta = new Vector2(140f, 20f);
        barRect.localScale = Vector3.one * 0.01f;
        barRect.localPosition = new Vector3(0f, 1.1f, 0f);

        Canvas canvas = barObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = SortingOrder;

        CanvasScaler scaler = barObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        CanvasGroup group = barObject.GetComponent<CanvasGroup>();
        Sprite sprite = fillSprite != null ? fillSprite : GetRuntimeFillSprite();

        GameObject backgroundObject = new GameObject("Background", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(barObject.transform, false);
        Stretch(backgroundObject.GetComponent<RectTransform>());

        Image background = backgroundObject.GetComponent<Image>();
        background.sprite = sprite;
        background.color = new Color(0.04f, 0.05f, 0.08f, 0.9f);
        background.raycastTarget = false;

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(backgroundObject.transform, false);

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        fillRect.pivot = new Vector2(0.5f, 0.5f);

        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = sprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.color = new Color(0.90f, 0.25f, 0.28f, 1f);
        fill.raycastTarget = false;

        GameObject labelObject = new GameObject("HealthText", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(barObject.transform, false);
        Stretch(labelObject.GetComponent<RectTransform>());

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.text = string.Format("{0:0}/{1:0}", currentHealth, maxHealth);
        label.fontSize = 13f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.enableAutoSizing = false;

        EnemyHealthBarUI bar = barObject.AddComponent<EnemyHealthBarUI>();
        bar.canvasGroup = group;
        bar.healthFill = fill;
        bar.healthText = label;
        bar.followEnemy = true;
        bar.followTarget = target;
        bar.followOffset = new Vector3(0f, 1.1f, 0f);
        bar.faceCamera = true;

        bind(bar);
        barObject.SetActive(true);
        return bar;
    }

    private void Awake()
    {
        ResolveReferences();
        RefreshHealth();

        if (startVisible)
            Show();
        else
            HideImmediately();
    }

    private void OnEnable()
    {
        RefreshHealth();
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (canvasGroup == null)
            return;

        timeSinceDamage += Time.deltaTime;

        if (timeSinceDamage < hideDelay)
        {
            // Damage keeps the bar fully visible for the whole delay window.
            SetAlphaIfDifferent(visibleAlpha);
            return;
        }

        if (fadeDuration <= 0f || timeSinceDamage >= hideDelay + fadeDuration)
        {
            SetAlphaIfDifferent(hiddenAlpha);
            return;
        }

        float fadeProgress = Mathf.Clamp01((timeSinceDamage - hideDelay) / fadeDuration);
        canvasGroup.alpha = Mathf.Lerp(visibleAlpha, hiddenAlpha, fadeProgress);
    }

    private void LateUpdate()
    {
        if (!followEnemy)
            return;

        Transform target = followTarget;

        if (target == null)
        {
            if (enemy != null)
                target = enemy.transform;
            else if (enemyBase != null)
                target = enemyBase.transform;
        }

        if (target == null)
            return;

        transform.position = target.position + followOffset;

        if (!faceCamera)
            return;

        if (cachedCamera == null)
            cachedCamera = Camera.main;

        if (cachedCamera != null)
            transform.rotation = cachedCamera.transform.rotation;
    }

    /// <summary>
    /// Rebinds the bar to a <see cref="TrainingDummy"/> and refreshes its display.
    /// </summary>
    public void Bind(TrainingDummy target)
    {
        Unsubscribe();

        enemy = target;
        enemyBase = null;
        followTarget = target != null ? target.transform : null;
        RefreshHealth();

        if (isActiveAndEnabled)
            Subscribe();
    }

    /// <summary>
    /// Rebinds the bar to any <see cref="EnemyBase"/> archetype and refreshes its display.
    /// </summary>
    public void Bind(EnemyBase target)
    {
        Unsubscribe();

        enemyBase = target;
        enemy = null;
        followTarget = target != null ? target.transform : null;
        RefreshHealth();

        if (isActiveAndEnabled)
            Subscribe();
    }

    /// <summary>
    /// Updates the fill and text without touching the visibility timer. Useful
    /// for healing or for custom enemies that do not raise a bound damage event.
    /// </summary>
    public void SetHealth(float current, float max)
    {
        if (healthFill != null)
            healthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (healthText != null)
            healthText.text = string.Format(healthFormat, current, max);
    }

    /// <summary>Restarts the 3-second timer and snaps the bar to full opacity.</summary>
    public void NotifyDamaged()
    {
        Show();
    }

    /// <summary>Convenience call for custom damage sources outside the bound target events.</summary>
    public void ApplyDamage(float current, float max)
    {
        SetHealth(current, max);
        NotifyDamaged();
    }

    /// <summary>Resets the timer and makes the bar fully visible.</summary>
    public void Show()
    {
        timeSinceDamage = 0f;

        if (canvasGroup != null)
            canvasGroup.alpha = visibleAlpha;
    }

    /// <summary>Skips the delay and hides the bar immediately.</summary>
    public void HideImmediately()
    {
        timeSinceDamage = hideDelay + Mathf.Max(0f, fadeDuration);

        if (canvasGroup != null)
            canvasGroup.alpha = hiddenAlpha;
    }

    private void HandleDamaged(TrainingDummy dummy, float current, float max)
    {
        ApplyDamage(current, max);
    }

    private void HandleKilled(TrainingDummy dummy)
    {
        // The dummy destroys itself shortly after dying. Hide the bar now so a
        // detached/standalone bar does not linger while that happens.
        HideImmediately();
    }

    private void HandleEnemyHealthChanged(EnemyBase target, float current, float max)
    {
        ApplyDamage(current, max);
    }

    private void HandleEnemyDied(EnemyBase target)
    {
        // Enemies are removed shortly after dying; hide immediately for the
        // same reason as the dummy variant above.
        HideImmediately();
    }

    private void SetAlphaIfDifferent(float alpha)
    {
        if (!Mathf.Approximately(canvasGroup.alpha, alpha))
            canvasGroup.alpha = alpha;
    }

    private void ResolveReferences()
    {
        if (enemy == null && enemyBase == null)
        {
            enemy = GetComponentInParent<TrainingDummy>();

            if (enemy == null)
                enemyBase = GetComponentInParent<EnemyBase>();
        }

        if (followTarget == null)
        {
            if (enemy != null)
                followTarget = enemy.transform;
            else if (enemyBase != null)
                followTarget = enemyBase.transform;
        }

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        // A CanvasGroup is what actually fades the whole bar (background,
        // fill and optional label).
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Prefab-authored bars keep their own canvas order; force the shared one.
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
            canvas.sortingOrder = SortingOrder;

        if (healthFill == null)
        {
            Transform fill = transform.Find("Fill");
            if (fill == null)
                fill = transform.Find("Background/Fill");

            if (fill != null)
                healthFill = fill.GetComponent<Image>();
        }

        if (healthText == null)
            healthText = GetComponentInChildren<TMP_Text>(true);
    }

    private void RefreshHealth()
    {
        if (enemy != null)
            SetHealth(enemy.CurrentHealth, enemy.MaxHealth);
        else if (enemyBase != null)
            SetHealth(enemyBase.CurrentHealth, enemyBase.MaxHealth);
    }

    private void Subscribe()
    {
        if (subscribed)
            return;

        if (enemy != null)
        {
            enemy.Damaged += HandleDamaged;
            enemy.Killed += HandleKilled;
            subscribed = true;
        }
        else if (enemyBase != null)
        {
            enemyBase.HealthChanged += HandleEnemyHealthChanged;
            enemyBase.Died += HandleEnemyDied;
            subscribed = true;
        }
    }

    private void Unsubscribe()
    {
        if (!subscribed)
            return;

        if (enemy != null)
        {
            enemy.Damaged -= HandleDamaged;
            enemy.Killed -= HandleKilled;
        }
        else if (enemyBase != null)
        {
            enemyBase.HealthChanged -= HandleEnemyHealthChanged;
            enemyBase.Died -= HandleEnemyDied;
        }

        subscribed = false;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static Sprite GetRuntimeFillSprite()
    {
        if (runtimeFillSprite != null)
            return runtimeFillSprite;

        Texture2D texture = Texture2D.whiteTexture;
        runtimeFillSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        runtimeFillSprite.name = "EnemyHealthBarFill";
        runtimeFillSprite.hideFlags = HideFlags.HideAndDontSave;
        return runtimeFillSprite;
    }
}
