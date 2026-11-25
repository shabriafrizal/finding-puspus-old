using System.Collections;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Final-boss level flow for <c>Level_10</c>. It is created automatically when
/// the scene loads (no scene wiring required) and:
/// <list type="number">
/// <item>spawns the runtime-built <see cref="BossEnemy"/>,</item>
/// <item>pans/zooms the Cinemachine camera in for a close-up and plays a
/// letterboxed title-card cutscene with the boss name,</item>
/// <item>returns control, shows the large HUD boss health bar and starts the fight,</item>
/// <item>shows the victory screen with the run's stats and skills when the boss dies,</item>
/// <item>returns to the main menu from that screen.</item>
/// </list>
/// The intro locks player control without stopping the clock so the camera can
/// move; the victory screen freezes time with <c>Time.timeScale</c>. Both match
/// the pause/upgrade modals. The intro, HUD bar and victory screens are authored
/// prefabs in <c>Resources/Boss/</c>, so they can be edited without this script.
/// </summary>
public class BossEncounter : MonoBehaviour
{
    public const string BossSceneName = "Level_10";
    public const string BossDisplayName = "THE WARDEN";
    public const string BossTitle = "GUARDIAN OF PUSPUS";

    private const string BossVisualResourcePath = "Boss/BossVisual";
    private const string BossIntroResourcePath = "Boss/BossIntro";
    private const string BossBarResourcePath = "Boss/BossHealthBar";
    private const string BossVictoryResourcePath = "Boss/BossVictory";

    // Extra scale on the authored boss visual; the art reads a little small at prefab size.
    private const float BossVisualScale = 1.2f;

    [Tooltip("Orthographic size the intro camera zooms to for the boss close-up.")]
    [Min(1f)]
    [SerializeField] private float closeUpOrthographicSize = 3.2f;

    [Tooltip("Seconds the boss stays idle after the cutscene before it starts fighting.")]
    [Min(0f)]
    [SerializeField] private float postCutsceneIdleSeconds = 1.2f;

    private BossEnemy boss;
    private bool finished;
    private float startedAt;

    private GameObject bossBarRoot;
    private Image bossBarFill;
    private TMP_Text bossBarValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        // Domain Reload can be off; subtract first so the handler is only ever
        // registered once per play session.
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        TryStart(SceneManager.GetActiveScene());
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryStart(scene);
    }

    private static void TryStart(Scene scene)
    {
        if (scene.name != BossSceneName)
            return;

        if (FindAnyObjectByType<BossEncounter>() != null)
            return;

        new GameObject("BossEncounter").AddComponent<BossEncounter>();
    }

    private void Start()
    {
        startedAt = Time.unscaledTime;

        // The final level ends through this screen, not the upgrade draft.
        foreach (StageController stage in FindObjectsByType<StageController>())
            stage.RewardOnClear = false;

        StartCoroutine(RunEncounter());
    }

    private void OnEnable()
    {
        GameManager.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        GameManager.OnStateChanged -= HandleStateChanged;
    }

    /// <summary>Keeps the boss bar out of the pause / game-over / victory panels' way.</summary>
    private void HandleStateChanged(GameState state)
    {
        if (bossBarRoot == null)
            return;

        bossBarRoot.SetActive(state == GameState.Playing && boss != null && !boss.IsDead);
    }

    private IEnumerator RunEncounter()
    {
        boss = SpawnBoss();
        boss.Died += HandleBossDied;
        boss.HealthChanged += HandleBossHealthChanged;

        yield return PlayIntro();

        if (finished)
            yield break;

        // The boss stays idle for a short beat after the cutscene, then wakes.
        boss.BeginFight(postCutsceneIdleSeconds);
        BuildBossBar();
    }

    private void HandleBossDied(EnemyBase deadBoss)
    {
        if (finished)
            return;

        // A same-frame player death keeps the game-over screen; it must not be
        // overwritten by the victory summary.
        PlayerStats player = FindAnyObjectByType<PlayerStats>();
        if (player != null && player.IsDead)
            return;

        finished = true;

        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(1000);

        StartCoroutine(ShowVictory());
    }

    private IEnumerator ShowVictory()
    {
        if (bossBarRoot != null)
            bossBarRoot.SetActive(false);

        // Freeze immediately so the player cannot keep shooting the corpse,
        // then give the death beat half a second of real time.
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(0.6f);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPauseInputEnabled(false);
            GameManager.Instance.TriggerVictory();
        }

        // TriggerVictory sets timeScale to 1; keep the summary frozen.
        Time.timeScale = 0f;
        BuildVictoryScreen();
    }

    // ------------------------------------------------------------------
    // Boss spawn
    // ------------------------------------------------------------------

    private static BossEnemy SpawnBoss()
    {
        EnemyStatsSO stats = EnemyStatsSO.CreateRuntime(
            maxHealth: 160f,
            moveSpeed: 3.4f,
            detectionRadius: 30f,
            deaggroRadius: 70f,
            attackRange: 8.5f,
            attackDamage: 6f,
            attackCooldown: 0.55f,
            mass: 3f,
            knockbackResistance: 0.45f);

        GameObject root = new GameObject("Boss - " + BossDisplayName);
        root.SetActive(false);
        root.transform.position = new Vector3(1.5f, 0f, 0f);

        CreateBossVisual(root.transform);

        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.linearDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.radius = 1.05f;

        // Configure while inactive: EnemyBase.Awake then reads the injected
        // stats and builds the health bar.
        BossEnemy bossEnemy = root.AddComponent<BossEnemy>();
        bossEnemy.Configure(stats);

        root.SetActive(true);
        return bossEnemy;
    }

    /// <summary>
    /// Turtle pirate flipbook prefab (idle/walk/attack clips wired in the asset).
    /// Falls back to the old white square so a missing art asset cannot make
    /// the boss invisible and unwinnable-looking.
    /// </summary>
    private static GameObject CreateBossVisual(Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>(BossVisualResourcePath);

        if (prefab != null)
        {
            GameObject instance = Instantiate(prefab, parent);
            instance.transform.localScale *= BossVisualScale;
            return instance;
        }

        Debug.LogWarning($"BossEncounter: no Resources/{BossVisualResourcePath}.prefab; using the placeholder square.");

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(parent, false);
        visual.transform.localScale = Vector3.one * (2f * BossVisualScale);

        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = BossEnemy.SolidSprite;
        renderer.color = new Color(0.62f, 0.22f, 0.8f, 1f);
        renderer.sortingOrder = 5;
        return visual;
    }

    // ------------------------------------------------------------------
    // Intro title card
    // ------------------------------------------------------------------

    private IEnumerator PlayIntro()
    {
        Canvas canvas = SkillUIUtility.GetOrCreateCanvas();

        PlayerTopDownMovement movement = FindAnyObjectByType<PlayerTopDownMovement>();
        PlayerChargeShooter shooter = FindAnyObjectByType<PlayerChargeShooter>();
        SkillSlotController skills = FindAnyObjectByType<SkillSlotController>();
        Rigidbody2D playerBody = movement != null ? movement.GetComponent<Rigidbody2D>() : null;

        bool movementWasEnabled = movement != null && movement.enabled;
        bool shooterWasEnabled = shooter != null && shooter.enabled;
        bool skillsWereEnabled = skills != null && skills.enabled;

        // Freeze the player without stopping the clock, so Cinemachine can
        // still pan and zoom for the close-up.
        if (movement != null)
            movement.enabled = false;
        if (shooter != null)
            shooter.enabled = false;
        if (skills != null)
            skills.enabled = false;
        if (playerBody != null)
            playerBody.linearVelocity = Vector2.zero;

        AimCameraTarget aimTarget = FindAnyObjectByType<AimCameraTarget>();
        CinemachineCamera virtualCamera = FindAnyObjectByType<CinemachineCamera>();
        bool aimWasEnabled = aimTarget != null && aimTarget.enabled;
        LensSettings originalLens = virtualCamera != null ? virtualCamera.Lens : LensSettings.Default;
        float originalSize = originalLens.OrthographicSize;

        Vector3 playerView = movement != null ? movement.transform.position : Vector3.zero;
        Vector3 bossView = boss.transform.position;

        if (aimTarget != null)
        {
            playerView.z = aimTarget.transform.position.z;
            bossView.z = playerView.z;
            aimTarget.enabled = false;
            aimTarget.transform.position = bossView;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(false);

        GameObject panel = SpawnUI(BossIntroResourcePath, canvas.transform);
        CanvasGroup group = panel != null ? panel.GetComponent<CanvasGroup>() : null;

        // Zoom in on the boss while the title fades in.
        StartCoroutine(Fade(group, 0f, 1f, 0.5f));
        yield return ZoomCamera(virtualCamera, originalSize, closeUpOrthographicSize, 1f);

        yield return new WaitForSecondsRealtime(1.6f);
        yield return Fade(group, 1f, 0f, 0.5f);

        // Pull back to the player before handing control back.
        if (aimTarget != null)
            aimTarget.transform.position = playerView;

        yield return ZoomCamera(virtualCamera, closeUpOrthographicSize, originalSize, 0.8f);

        if (aimTarget != null)
            aimTarget.enabled = aimWasEnabled;

        if (movement != null)
            movement.enabled = movementWasEnabled;
        if (shooter != null)
            shooter.enabled = shooterWasEnabled;
        if (skills != null)
            skills.enabled = skillsWereEnabled;

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(true);

        if (panel != null)
            Destroy(panel);
    }

    /// <summary>Lerps the Cinemachine lens orthographic size on unscaled time.</summary>
    private static IEnumerator ZoomCamera(CinemachineCamera virtualCamera, float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            if (virtualCamera != null)
            {
                LensSettings lens = virtualCamera.Lens;
                lens.OrthographicSize = Mathf.Lerp(from, to, progress);
                virtualCamera.Lens = lens;
            }

            yield return null;
        }

        if (virtualCamera == null)
            yield break;

        LensSettings finalLens = virtualCamera.Lens;
        finalLens.OrthographicSize = to;
        virtualCamera.Lens = finalLens;
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null)
            yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        group.alpha = to;
    }

    // ------------------------------------------------------------------
    // Boss health bar (HUD, final level only)
    // ------------------------------------------------------------------

    private void HandleBossHealthChanged(EnemyBase enemy, float current, float max)
    {
        if (enemy != boss)
            return;

        UpdateBossBar(current, max);
    }

    private void BuildBossBar()
    {
        Canvas canvas = SkillUIUtility.GetOrCreateCanvas();
        bossBarRoot = SpawnUI(BossBarResourcePath, canvas.transform);

        if (bossBarRoot == null)
            return;

        Transform fill = bossBarRoot.transform.Find("Fill");
        if (fill != null)
            bossBarFill = fill.GetComponent<Image>();

        Transform value = bossBarRoot.transform.Find("BossHealthValue");
        if (value != null)
            bossBarValue = value.GetComponent<TMP_Text>();

        UpdateBossBar(boss.CurrentHealth, boss.MaxHealth);
    }

    private void UpdateBossBar(float current, float max)
    {
        if (bossBarFill != null)
            bossBarFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (bossBarValue != null)
            bossBarValue.text = $"{current:0} / {max:0}";
    }

    // ------------------------------------------------------------------
    // Victory screen
    // ------------------------------------------------------------------

    private void BuildVictoryScreen()
    {
        Canvas canvas = SkillUIUtility.GetOrCreateCanvas();
        GameObject panel = SpawnUI(BossVictoryResourcePath, canvas.transform);

        if (panel == null)
            return;

        SetChildText(panel.transform, "StatsBody", BuildStatsText());
        SetChildText(panel.transform, "SkillsBody", BuildSkillsText());
        SetChildText(panel.transform, "Score", BuildFooterText());
    }

    private static void SetChildText(Transform parent, string childName, string value)
    {
        Transform child = parent.Find(childName);

        if (child != null && child.TryGetComponent(out TMP_Text text))
            text.text = value;
    }

    private string BuildStatsText()
    {
        PlayerStats player = FindAnyObjectByType<PlayerStats>();

        if (player == null)
            return "No player stats found.";

        StringBuilder text = new StringBuilder();
        text.AppendLine($"MAX HEALTH      {player.GetMaxHealth():0}");
        text.AppendLine($"ATTACK DAMAGE   {player.GetAttackDamage():0.0}");
        text.AppendLine($"MOVE SPEED      {player.GetMoveSpeed():0.0}");
        text.AppendLine($"BULLET SPEED    {player.GetBulletSpeed():0.0}");
        text.AppendLine($"BULLET SIZE     {player.GetBulletSize():0.00}");
        text.AppendLine($"CRIT CHANCE     {player.GetCritChance() * 100f:0}%");
        text.Append($"CRIT DAMAGE     {player.GetCritDamage() * 100f:0}%");
        return text.ToString();
    }

    private static string BuildSkillsText()
    {
        SkillSlotController slots = FindAnyObjectByType<SkillSlotController>();

        if (slots == null)
            return "No skills equipped.";

        StringBuilder text = new StringBuilder();

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            SkillSlotState slot = slots.GetSlot(i);
            string key = SkillUIUtility.BindingLabel(slots.GetSlotBinding(i));

            if (slot == null || slot.IsEmpty)
                text.AppendLine($"[{key}]   — empty —");
            else
                text.AppendLine($"[{key}]   {slot.Skill.skillName}  Lv {slot.Level}/{slot.Skill.maxLevel}");
        }

        return text.ToString().TrimEnd();
    }

    private string BuildFooterText()
    {
        int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
        float elapsed = Mathf.Max(0f, Time.unscaledTime - startedAt);
        return $"SCORE {score}     TIME {elapsed:0.0}s";
    }

    // ------------------------------------------------------------------
    // UI helpers
    // ------------------------------------------------------------------

    /// <summary>Instantiates an authored boss UI prefab and puts it on top of the HUD.</summary>
    private static GameObject SpawnUI(string resourcePath, Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>(resourcePath);

        if (prefab == null)
        {
            Debug.LogError($"BossEncounter: missing Resources/{resourcePath}.prefab; boss UI is disabled.");
            return null;
        }

        GameObject instance = Instantiate(prefab, parent, false);
        instance.transform.SetAsLastSibling();
        return instance;
    }
}
