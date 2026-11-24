using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Squeeze-and-stretch juice for UI buttons: hovering stretches the button
/// wider, clicking squashes it flat, and a spring bounces it back. Attached
/// automatically to every Button in the scene (see <see cref="AttachAll"/>) and
/// to buttons built at runtime via <see cref="Attach"/>. Uses unscaled time so
/// pause-menu buttons still animate while the game is paused.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonJuice : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Squeeze & Stretch")]
    [Tooltip("Scale multiplier while hovered.")]
    [SerializeField] private float hoverScale = 1.06f;

    [Tooltip("Extra width on hover; the height gets the same amount less.")]
    [SerializeField] private float hoverStretch = 0.04f;

    [Tooltip("Width multiplier while the button is held down.")]
    [SerializeField] private float pressStretch = 0.14f;

    [Tooltip("Height multiplier while the button is held down.")]
    [SerializeField] private float pressSquash = 0.85f;

    [Header("Spring")]
    [Tooltip("How hard the scale is pulled toward its target. Higher = snappier.")]
    [Min(1f)]
    [SerializeField] private float stiffness = 260f;

    [Tooltip("How fast the wobble dies out. Lower = more overshoot.")]
    [Min(0f)]
    [SerializeField] private float damping = 14f;

    private Button button;
    private Vector3 baseScale = Vector3.one;
    private Vector2 current = Vector2.one;
    private Vector2 velocity;
    private bool hovered;
    private bool pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
    }

    private void OnDisable()
    {
        // Panels get switched off mid-wobble; leave the button at rest size.
        hovered = false;
        pressed = false;
        current = Vector2.one;
        velocity = Vector2.zero;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        if (button == null || !button.IsInteractable())
        {
            hovered = false;
            pressed = false;
        }

        Vector2 target = TargetScale;
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float pull = stiffness * deltaTime;

        // Semi-implicit spring: ease toward the target, overshoot, settle.
        velocity += (target - current) * pull;
        velocity *= 1f / (1f + damping * deltaTime);
        current += velocity * deltaTime;

        transform.localScale = new Vector3(
            baseScale.x * current.x,
            baseScale.y * current.y,
            baseScale.z);
    }

    private Vector2 TargetScale
    {
        get
        {
            if (pressed)
                return new Vector2(1f + pressStretch, pressSquash);

            if (hovered)
                return new Vector2(hoverScale + hoverStretch, hoverScale - hoverStretch);

            return Vector2.one;
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && button.IsInteractable())
            pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) => pressed = false;

    /// <summary>Adds the juice to one button; safe to call repeatedly.</summary>
    public static void Attach(Button target)
    {
        if (target != null && !target.TryGetComponent(out UIButtonJuice _))
            target.gameObject.AddComponent<UIButtonJuice>();
    }

    /// <summary>Adds the juice to every Button in the loaded scenes, panels included.</summary>
    public static void AttachAll()
    {
        foreach (Button target in FindObjectsByType<Button>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
            Attach(target);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Enter Play Mode can skip the domain reload, so drop the stale handler.
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        AttachAll();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => AttachAll();
}
