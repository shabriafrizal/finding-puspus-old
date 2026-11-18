using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fires when the player reaches this trigger: loads the next level, or ends
/// the run when no next scene is set. Kept disabled by StageController until
/// the stage reward has been picked. While unlocked and off-screen it shows a
/// pulsing HUD arrow pointing at the exit.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GoalZone : MonoBehaviour
{
    [Tooltip("Next level scene. Leave empty to finish the run.")]
    [SerializeField] private string nextSceneName;

    [SerializeField] private bool onlyOnce = true;

    [Header("Off-screen arrow")]
    [Tooltip("Arrow image, drawn pointing up. Empty uses a generated triangle placeholder.")]
    [SerializeField] private Sprite arrowSprite;
    [SerializeField] private Color arrowColor = new Color(0.35f, 1f, 0.45f, 1f);
    [SerializeField] private float arrowSize = 96f;
    [SerializeField] private float arrowPulseSpeed = 4f;
    [SerializeField, Range(0f, 0.5f)] private float arrowPulseAmount = 0.15f;

    private static Sprite placeholderArrow;

    private bool fired;

    private RectTransform arrow;
    private RectTransform arrowCanvas;
    private Image arrowImage;
    private Camera viewCamera;

    private static Sprite PlaceholderArrow
    {
        get
        {
            // A plain 32px up-pointing triangle until a real arrow image is assigned.
            if (placeholderArrow != null)
                return placeholderArrow;

            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < size; y++)
            {
                float halfWidth = (1f - y / (float)size) * size * 0.5f;

                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, Mathf.Abs(x - size * 0.5f) <= halfWidth ? Color.white : Color.clear);
            }

            texture.Apply();
            placeholderArrow = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            placeholderArrow.hideFlags = HideFlags.HideAndDontSave;
            return placeholderArrow;
        }
    }

    private void OnEnable()
    {
        if (arrow == null)
            CreateArrow();

        SetArrowVisible(false);
    }

    private void OnDisable()
    {
        SetArrowVisible(false);
    }

    private void OnDestroy()
    {
        if (arrow != null)
            Destroy(arrow.gameObject);
    }

    private void LateUpdate()
    {
        if (arrow == null)
            return;

        if (fired || Time.timeScale == 0f
            || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
        {
            SetArrowVisible(false);
            return;
        }

        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera == null)
            return;

        Vector3 viewport = viewCamera.WorldToViewportPoint(transform.position);
        bool onScreen = viewport.z > 0f
            && viewport.x > 0.05f && viewport.x < 0.95f
            && viewport.y > 0.05f && viewport.y < 0.95f;

        SetArrowVisible(!onScreen);

        if (onScreen)
            return;

        // Screen-space direction from the screen centre, so the arrow matches what the player sees.
        Vector2 direction = (Vector2)viewCamera.WorldToScreenPoint(transform.position)
            - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.up;

        direction.Normalize();

        // Distance from the centre to the screen edge along that direction, kept inside the canvas.
        Vector2 halfSize = arrowCanvas.rect.size * 0.5f - Vector2.one * (arrowSize * 0.5f + 16f);
        float edge = Mathf.Min(
            halfSize.x / Mathf.Max(Mathf.Abs(direction.x), 0.0001f),
            halfSize.y / Mathf.Max(Mathf.Abs(direction.y), 0.0001f));

        arrow.anchoredPosition = direction * Mathf.Max(edge, 0f);

        // The arrow image points up, so rotate it from "up" onto the target direction.
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);

        float pulse = 1f + Mathf.Sin(Time.time * arrowPulseSpeed) * arrowPulseAmount;
        arrow.localScale = new Vector3(pulse, pulse, 1f);
    }

    private void CreateArrow()
    {
        Canvas canvas = SkillUIUtility.GetOrCreateCanvas();
        arrowCanvas = canvas.GetComponent<RectTransform>();

        arrowImage = SkillUIUtility.CreateImage(
            canvas.transform, "GoalArrow", new Vector2(0.5f, 0.5f), Vector2.zero,
            Vector2.one * arrowSize, arrowColor);

        arrowImage.sprite = arrowSprite != null ? arrowSprite : PlaceholderArrow;
        arrowImage.preserveAspect = true;
        arrow = arrowImage.rectTransform;
        arrow.SetAsLastSibling();
        SetArrowVisible(false);
    }

    private void SetArrowVisible(bool visible)
    {
        if (arrow != null && arrow.gameObject.activeSelf != visible)
            arrow.gameObject.SetActive(visible);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (fired && onlyOnce)
            return;

        // The top-down player uses PlayerStats; the platformer demo uses PlayerHealth.
        PlayerStats player = other.GetComponentInParent<PlayerStats>();

        if (player == null && other.GetComponentInParent<PlayerHealth>() == null)
            return;

        fired = true;

        // Carry the current health into the next level.
        if (player != null)
            RunState.CaptureHealth(player.CurrentHealth, player.GetMaxHealth());

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            if (GameManager.Instance != null)
                GameManager.Instance.LoadLevel(nextSceneName);
            else if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(nextSceneName);
            else
                SceneManager.LoadScene(nextSceneName);

            return;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.TriggerVictory();
    }

    private void OnDrawGizmos()
    {
        if (TryGetComponent(out BoxCollider2D box))
        {
            Gizmos.color = new Color(0.35f, 1f, 0.45f, 0.25f);
            Gizmos.DrawCube(box.bounds.center, box.bounds.size);
        }
    }
}
