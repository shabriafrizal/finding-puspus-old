using UnityEngine;

/// <summary>
/// Depth-sorts one world sprite by the Y of an anchor transform, so a character
/// standing lower on screen draws in front of one standing higher. Fixed orders
/// (player 10, enemies 5) made the player always render on top of enemies no
/// matter where they stood.
///
/// Character orders live in the 36..164 band at the arena's Y range and sit
/// above the arena floor, walls and bullets. HUD orders are above the band:
/// floating health bars 200, alert icons 210, damage text 300.
/// </summary>
public class SpriteYSorter : MonoBehaviour
{
    /// <summary>Order a character sprite gets at Y = 0. Shared so they interleave.</summary>
    public const int CharacterBaseOrder = 100;

    [Tooltip("Sprite whose sorting order is written. Defaults to this object's SpriteRenderer.")]
    [SerializeField] private SpriteRenderer targetRenderer;

    [Tooltip("Transform providing the Y key. Defaults to this transform.")]
    [SerializeField] private Transform sortAnchor;

    [Tooltip("Sorting order at Y = 0.")]
    [SerializeField] private int baseOrder = CharacterBaseOrder;

    [Tooltip("Sorting orders per world unit of height. 8 covers a 16-unit arena in 128 orders.")]
    [SerializeField] private float ordersPerUnit = 8f;

    /// <summary>
    /// Adds (or reuses) a sorter on the renderer's object and points it at the
    /// given anchor. Safe to call on every spawn; the caller's values win.
    /// </summary>
    public static SpriteYSorter Attach(SpriteRenderer renderer, Transform anchor, int baseOrder)
    {
        if (renderer == null)
            return null;

        SpriteYSorter sorter = renderer.GetComponent<SpriteYSorter>();

        if (sorter == null)
            sorter = renderer.gameObject.AddComponent<SpriteYSorter>();

        sorter.targetRenderer = renderer;
        sorter.sortAnchor = anchor != null ? anchor : renderer.transform;
        sorter.baseOrder = baseOrder;
        return sorter;
    }

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();

        if (sortAnchor == null)
            sortAnchor = transform;
    }

    private void LateUpdate()
    {
        if (targetRenderer == null)
            return;

        // Smaller Y = closer to the camera = drawn last.
        targetRenderer.sortingOrder =
            baseOrder - Mathf.RoundToInt(sortAnchor.position.y * ordersPerUnit);
    }

    private void OnValidate()
    {
        ordersPerUnit = Mathf.Max(0.1f, ordersPerUnit);
    }
}
