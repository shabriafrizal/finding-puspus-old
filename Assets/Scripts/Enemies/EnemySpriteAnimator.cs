using UnityEngine;

/// <summary>
/// Frame-by-frame sprite animation for one enemy archetype. <see cref="EnemyBase"/>
/// drives it through <see cref="Play"/>, which replaces the color-placeholder tint
/// whenever this component is present. Idle and walk are swapped by actual speed so
/// roaming (which stays in <see cref="EnemyState.Idle"/>) still walks.
///
/// There is no death art, so <see cref="EnemyVisualState.Die"/> freezes on the
/// current frame until the object is destroyed. Assign the frame arrays on the
/// prefab variant: Dog on EnemyMelee, Rabbit on EnemyRanged, Beetle on EnemyTanker. The boss keeps
/// this component on its visual child (Resources/Boss/BossVisual) with the Turtle
/// pirate clips, so the Rigidbody2D is looked up on the parent.
/// </summary>
public class EnemySpriteAnimator : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;

    [Tooltip("Plays once per attack and holds the last frame until EnemyBase returns to walk.")]
    [SerializeField] private Sprite[] attackFrames;

    [Header("Playback")]
    [Min(1f)]
    [SerializeField] private float framesPerSecond = 12f;

    [Tooltip("Speed (units/s) above which the idle clip switches to the walk clip.")]
    [Min(0f)]
    [SerializeField] private float walkSpeedThreshold = 0.15f;

    [Tooltip("Optional renderer override. Defaults to the first SpriteRenderer in children.")]
    [SerializeField] private SpriteRenderer targetRenderer;

    private Rigidbody2D body;
    private EnemyVisualState state = EnemyVisualState.Idle;
    private Sprite[] clip;
    private float frameTimer;
    private int frameIndex;
    private bool oneShot;
    private bool frozen;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        // The boss keeps this on the visual child; its Rigidbody2D is on the root.
        if (body == null)
            body = GetComponentInParent<Rigidbody2D>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<SpriteRenderer>();

        // The prefab variants were authored for the color-placeholder look.
        if (targetRenderer != null && HasClips)
            targetRenderer.color = Color.white;

        // EnemyBase.Awake may already have called Play before this renderer was resolved.
        clip = null;
        Play(EnemyVisualState.Idle);
    }

    /// <summary>Switches to the clip for <paramref name="visualState"/>. Called by EnemyBase.</summary>
    public void Play(EnemyVisualState visualState)
    {
        state = visualState;

        if (visualState == EnemyVisualState.Die)
        {
            frozen = true;
            return;
        }

        frozen = false;
        oneShot = visualState == EnemyVisualState.Attack;

        switch (visualState)
        {
            case EnemyVisualState.Walk:
                SetClip(walkFrames);
                break;
            case EnemyVisualState.Attack:
                SetClip(attackFrames);
                break;
            default:
                SetClip(idleFrames);
                break;
        }
    }

    private void Update()
    {
        if (frozen || Time.timeScale == 0f || targetRenderer == null)
            return;

        if (!oneShot && (state == EnemyVisualState.Idle || state == EnemyVisualState.Walk))
        {
            bool moving = body != null &&
                body.linearVelocity.sqrMagnitude > walkSpeedThreshold * walkSpeedThreshold;
            SetClip(moving ? walkFrames : idleFrames);
        }

        AdvanceFrames(Time.deltaTime);
    }

    /// <summary>True once any clip has frames. An animator with empty arrays falls back to the tint.</summary>
    public bool HasClips =>
        (idleFrames != null && idleFrames.Length > 0) ||
        (walkFrames != null && walkFrames.Length > 0) ||
        (attackFrames != null && attackFrames.Length > 0);

    private void SetClip(Sprite[] frames)
    {
        if (targetRenderer == null || frames == null || frames.Length == 0 || frames == clip)
            return;

        clip = frames;
        frameIndex = 0;
        frameTimer = 0f;
        targetRenderer.sprite = clip[0];
    }

    private void AdvanceFrames(float deltaTime)
    {
        if (clip == null || clip.Length <= 1)
            return;

        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        frameTimer += deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= clip.Length)
            {
                if (oneShot)
                {
                    frameIndex = clip.Length - 1;
                    frameTimer = 0f;
                    break;
                }

                frameIndex = 0;
            }

            targetRenderer.sprite = clip[frameIndex];
        }
    }
}
