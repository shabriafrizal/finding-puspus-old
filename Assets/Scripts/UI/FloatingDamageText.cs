using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Visual and animation settings for one damage-number mode.
/// </summary>
[Serializable]
public class DamageTextStyle
{
    [Header("Text")]
    public float fontSize = 40f;
    public Color color = new Color32(0xD5, 0x8D, 0x5A, 0xFF);
    public FontStyles fontStyle = FontStyles.Normal;

    [Header("Animation")]
    [Min(0.05f)] public float lifetime = 0.85f;
    public float riseDistance = 1.2f;
    [Range(0f, 1f)] public float fadeStart = 0.6f;
    public AnimationCurve scaleCurve = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(0.12f, 1.16f),
        new Keyframe(0.30f, 0.97f),
        new Keyframe(0.55f, 1f));

    [Header("Impact Feel")]
    [Min(0f)] public float shakeAmplitude = 0f;
    [Min(0f)] public float shakeFrequency = 25f;
    [Min(0f)] public float rotationAmplitude = 0f;
}

/// <summary>
/// Animates one floating damage number: rises, pops, fades and then destroys
/// itself. The system creates these at runtime; the component has no scene
/// dependencies.
/// </summary>
public class FloatingDamageText : MonoBehaviour
{
    private TMP_Text label;
    private DamageTextStyle style;
    private Vector3 startPosition;
    private float elapsed;
    private bool playing;

    public void Initialize(TMP_Text text, DamageTextStyle textStyle, Vector3 worldPosition)
    {
        label = text != null ? text : GetComponent<TMP_Text>();
        style = textStyle;
        startPosition = worldPosition;
        elapsed = 0f;
        playing = label != null && style != null;

        if (playing)
            Apply(0f);
    }

    private void Update()
    {
        if (!playing)
            return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, style.lifetime));
        Apply(t);

        if (t >= 1f)
        {
            playing = false;
            Destroy(gameObject);
        }
    }

    private void Apply(float t)
    {
        float eased = Mathf.SmoothStep(0f, 1f, t);
        float decay = 1f - t;

        float shake = style.shakeAmplitude > 0f
            ? Mathf.Sin(elapsed * style.shakeFrequency) * style.shakeAmplitude * decay
            : 0f;

        float rotation = style.rotationAmplitude > 0f
            ? Mathf.Sin(elapsed * style.shakeFrequency * 0.7f) * style.rotationAmplitude * decay
            : 0f;

        transform.position = startPosition + Vector3.up * (style.riseDistance * eased) +
            Vector3.right * shake;
        transform.rotation = Quaternion.Euler(0f, 0f, rotation);

        float scale = style.scaleCurve != null ? style.scaleCurve.Evaluate(t) : 1f;
        transform.localScale = Vector3.one * scale;

        label.alpha = t <= style.fadeStart
            ? 1f
            : 1f - Mathf.InverseLerp(style.fadeStart, 1f, t);
    }
}
