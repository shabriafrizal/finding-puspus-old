using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD skill bar: three 160x220 cards at the bottom, authored in the scene as
/// "SkillBar" under the HUD. Every card is a dark frame with a header tab (skill
/// name), a beige panel (icon or letter + level) and a small bottom badge with
/// the keybind. Empty cards show a cross on a dark panel and no badge. A vertical
/// shade drains over the panel while the skill is on cooldown.
///
/// The card look lives in Assets/Prefabs/UI/SkillCard.prefab (three instances,
/// Slot_1..3), so it is edited in the prefab instead of in code. Scenes that
/// still have the old icon-only slots get the card skin built at runtime, and a
/// missing slot is spawned from <see cref="cardPrefab"/> when one is assigned.
/// </summary>
public class SkillBarUI : MonoBehaviour
{
    private const float CardWidth = 160f;
    private const float CardHeight = 220f;
    private const float CardGap = 174f;

    [SerializeField] private SkillSlotController skillSlots;

    [Tooltip("Card authored in Assets/Prefabs/UI/SkillCard.prefab. Optional: when empty, the old slots are skinned in code.")]
    [SerializeField] private RectTransform cardPrefab;

    [Header("Card Colors (runtime fallback)")]
    [SerializeField] private Color outlineColor = new Color(0.16f, 0.13f, 0.09f, 1f);
    [SerializeField] private Color frameColor = new Color(0.37f, 0.31f, 0.23f, 1f);
    [SerializeField] private Color panelColor = new Color(0.85f, 0.81f, 0.76f, 1f);
    [SerializeField] private Color emptyPanelColor = new Color(0.23f, 0.20f, 0.15f, 1f);
    [SerializeField] private Color textColor = new Color(0.96f, 0.93f, 0.88f, 1f);
    [SerializeField] private Color activeTint = new Color(0.62f, 0.88f, 0.98f, 1f);

    private readonly Transform[] slotTransforms = new Transform[SkillSlotController.SlotCount];
    private readonly Image[] panels = new Image[SkillSlotController.SlotCount];
    private readonly Image[] cooldownFills = new Image[SkillSlotController.SlotCount];
    private readonly Image[] icons = new Image[SkillSlotController.SlotCount];
    private readonly Image[] crossLinesA = new Image[SkillSlotController.SlotCount];
    private readonly Image[] crossLinesB = new Image[SkillSlotController.SlotCount];
    private readonly GameObject[] badges = new GameObject[SkillSlotController.SlotCount];
    private readonly GameObject[] keyBackings = new GameObject[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] glyphTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] keyTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] nameTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] levelTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly Color[] basePanelColors = new Color[SkillSlotController.SlotCount];
    private float resolveTimer;

    private void Awake()
    {
        if (skillSlots == null)
            skillSlots = FindAnyObjectByType<SkillSlotController>();

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
            PrepareCard(i);
    }

    private void PrepareCard(int index)
    {
        Transform slot = transform.Find($"Slot_{index + 1}");

        if (slot == null && cardPrefab != null)
        {
            RectTransform created = Instantiate(cardPrefab, transform);
            created.name = $"Slot_{index + 1}";
            created.anchorMin = created.anchorMax = new Vector2(0.5f, 0.5f);
            created.pivot = new Vector2(0.5f, 0.5f);
            created.sizeDelta = new Vector2(CardWidth, CardHeight);
            created.anchoredPosition = new Vector2((index - 1) * CardGap, 0f);
            slot = created;
        }

        if (slot == null)
            return;

        slotTransforms[index] = slot;
        BindCard(index, slot);

        // Slots authored before the card prefab have no Panel: skin them in code.
        if (FindChild<Image>(slot, "Panel") == null)
            BuildCard(index);
    }

    private void Update()
    {
        // StageUpgradeUI can add SkillSlotController after this Awake, so keep looking.
        if (skillSlots == null)
        {
            resolveTimer -= Time.unscaledDeltaTime;
            if (resolveTimer > 0f)
                return;

            resolveTimer = 0.25f;
            skillSlots = FindAnyObjectByType<SkillSlotController>();
            if (skillSlots == null)
                return;
        }

        Refresh();
    }

    private void BindCard(int index, Transform slot)
    {
        panels[index] = FindChild<Image>(slot, "Panel");
        icons[index] = FindChild<Image>(slot, "Icon");
        glyphTexts[index] = FindChild<TextMeshProUGUI>(slot, "Glyph");
        cooldownFills[index] = FindChild<Image>(slot, "Cooldown");
        keyTexts[index] = FindChild<TextMeshProUGUI>(slot, "Key");
        nameTexts[index] = FindChild<TextMeshProUGUI>(slot, "Name");
        levelTexts[index] = FindChild<TextMeshProUGUI>(slot, "Status");
        crossLinesA[index] = FindChild<Image>(slot, "CrossA");
        crossLinesB[index] = FindChild<Image>(slot, "CrossB");

        Transform badge = FindDeepChild(slot, "Badge");
        badges[index] = badge != null ? badge.gameObject : null;

        Transform keyBacking = FindDeepChild(slot, "KeyBacking");
        keyBackings[index] = keyBacking != null ? keyBacking.gameObject : null;

        if (panels[index] != null)
            basePanelColors[index] = panels[index].color;
    }

    // The prefab nests the parts (Icon under Panel, Name under Header, ...).
    private static T FindChild<T>(Transform parent, string name) where T : Component
    {
        Transform child = FindDeepChild(parent, name);
        return child != null ? child.GetComponent<T>() : null;
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        Transform direct = parent.Find(name);
        if (direct != null)
            return direct;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeepChild(parent.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }

    private void BuildCard(int index)
    {
        Transform slot = slotTransforms[index];
        if (slot == null)
            return;

        RectTransform card = (RectTransform)slot;
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(CardWidth, CardHeight);
        card.anchoredPosition = new Vector2((index - 1) * CardGap, 0f);

        Image cardOutline = slot.GetComponent<Image>();
        if (cardOutline != null)
        {
            cardOutline.sprite = SkillUIUtility.RoundedSprite(22);
            cardOutline.type = Image.Type.Sliced;
            cardOutline.color = outlineColor;
        }

        CreatePlate(slot, "Frame", Vector2.zero,
            new Vector2(CardWidth - 10f, CardHeight - 10f), 20, frameColor, 0f);

        panels[index] = CreatePlate(slot, "Panel", new Vector2(0f, -2f),
            new Vector2(128f, 186f), 18, panelColor, 4f);
        basePanelColors[index] = panelColor;

        Image headerFill = CreatePlate(slot, "Header", new Vector2(0f, CardHeight * 0.5f + 12f),
            new Vector2(108f, 34f), 13, frameColor, 4f);

        RectTransform badge = CreateGroup(slot, "Badge", new Vector2(0.5f, 0.5f),
            new Vector2(0f, -CardHeight * 0.5f - 9f), new Vector2(46f, 30f));
        Image badgeFill = CreatePlate(badge, "BadgePlate", Vector2.zero,
            new Vector2(46f, 30f), 9, textColor, 4f);
        badges[index] = badge.gameObject;

        if (keyBackings[index] != null)
            keyBackings[index].SetActive(false);

        StyleCooldown(index, panels[index].transform);
        StyleIcon(index, panels[index].transform);
        StyleGlyph(index, panels[index].transform);
        StyleLevel(index, panels[index].transform);
        StyleName(index, headerFill.transform);
        StyleKey(index, badgeFill.transform);

        crossLinesA[index] = CreateCrossLine(panels[index].transform, "CrossA", 45f);
        crossLinesB[index] = CreateCrossLine(panels[index].transform, "CrossB", -45f);
        crossLinesA[index].enabled = false;
        crossLinesB[index].enabled = false;
    }

    private static RectTransform CreateGroup(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private Image CreatePlate(Transform parent, string name, Vector2 position, Vector2 size, int radius, Color color, float inset)
    {
        if (inset <= 0f)
            return CreateRounded(parent, name, position, size, radius, color);

        Image outline = CreateRounded(parent, name + "Outline", position, size, radius, outlineColor);
        Image fill = CreateRounded(parent, name, position, size - Vector2.one * (inset * 2f),
            Mathf.Max(1, radius - (int)inset), color);
        return fill;
    }

    private static Image CreateRounded(Transform parent, string name, Vector2 position, Vector2 size, int radius, Color color)
    {
        Image image = SkillUIUtility.CreateImage(parent, name, new Vector2(0.5f, 0.5f), position, size, color);
        image.sprite = SkillUIUtility.RoundedSprite(radius);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
        return image;
    }

    private void StyleCooldown(int index, Transform parent)
    {
        Image cooldown = cooldownFills[index];
        if (cooldown == null)
            return;

        cooldown.transform.SetParent(parent, false);
        cooldown.rectTransform.SetAsFirstSibling();
        cooldown.rectTransform.anchorMin = Vector2.zero;
        cooldown.rectTransform.anchorMax = Vector2.one;
        cooldown.rectTransform.offsetMin = Vector2.zero;
        cooldown.rectTransform.offsetMax = Vector2.zero;
        cooldown.type = Image.Type.Filled;
        cooldown.sprite = SkillUIUtility.RoundedSprite(16);
        cooldown.fillMethod = Image.FillMethod.Vertical;
        cooldown.fillOrigin = (int)Image.OriginVertical.Bottom;
        cooldown.color = new Color(0f, 0f, 0f, 0.35f);
    }

    private void StyleIcon(int index, Transform parent)
    {
        Image icon = icons[index];
        if (icon == null)
            return;

        icon.transform.SetParent(parent, false);
        SetCenter(icon.rectTransform, new Vector2(0f, 12f), new Vector2(80f, 80f));
        icon.preserveAspect = true;
    }

    private void StyleGlyph(int index, Transform parent)
    {
        TextMeshProUGUI glyph = glyphTexts[index];
        if (glyph == null)
            return;

        glyph.transform.SetParent(parent, false);
        SetCenter(glyph.rectTransform, new Vector2(0f, 14f), new Vector2(90f, 90f));
        glyph.fontSize = 46f;
        glyph.fontStyle = FontStyles.Bold;
        glyph.color = frameColor;
        glyph.alignment = TextAlignmentOptions.Center;
    }

    private void StyleLevel(int index, Transform parent)
    {
        TextMeshProUGUI level = levelTexts[index];
        if (level == null)
            return;

        level.transform.SetParent(parent, false);
        RectTransform rect = level.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 3f);
        rect.sizeDelta = new Vector2(0f, 26f);
        level.fontSize = 14f;
        level.fontStyle = FontStyles.Bold;
        level.color = frameColor;
        level.alignment = TextAlignmentOptions.Center;
    }

    private void StyleName(int index, Transform parent)
    {
        TextMeshProUGUI name = nameTexts[index];
        if (name == null)
            return;

        name.transform.SetParent(parent, false);
        SetStretch(name.rectTransform, 4f, 4f, 0f, 0f);
        name.enableAutoSizing = true;
        name.fontSizeMin = 9f;
        name.fontSizeMax = 16f;
        name.fontStyle = FontStyles.Bold;
        name.color = textColor;
        name.alignment = TextAlignmentOptions.Center;
    }

    private void StyleKey(int index, Transform parent)
    {
        TextMeshProUGUI key = keyTexts[index];
        if (key == null)
            return;

        key.transform.SetParent(parent, false);
        SetStretch(key.rectTransform, 2f, 2f, 0f, 0f);
        key.enableAutoSizing = true;
        key.fontSizeMin = 8f;
        key.fontSizeMax = 16f;
        key.fontStyle = FontStyles.Bold;
        key.color = frameColor;
        key.alignment = TextAlignmentOptions.Center;
    }

    private Image CreateCrossLine(Transform parent, string name, float angle)
    {
        Image line = SkillUIUtility.CreateImage(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(82f, 7f), textColor);
        line.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        return line;
    }

    private static void SetCenter(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetStretch(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private void Refresh()
    {
        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            SkillSlotState slot = skillSlots != null ? skillSlots.GetSlot(i) : null;
            bool empty = slot == null || slot.IsEmpty;

            SetText(keyTexts[i], SkillUIUtility.BindingLabel(
                skillSlots != null ? skillSlots.GetSlotBinding(i) : default, true));

            // The reference only shows the key badge on equipped skills.
            if (badges[i] != null)
                badges[i].SetActive(!empty);

            if (empty)
            {
                SetText(nameTexts[i], "Empty");
                SetText(levelTexts[i], "");
                SetText(glyphTexts[i], "");
                SetActive(icons[i], false);
                SetEnabled(crossLinesA[i], true);
                SetEnabled(crossLinesB[i], true);
                SetFill(cooldownFills[i], 0f);
                SetColor(panels[i], emptyPanelColor);
                continue;
            }

            SetText(nameTexts[i], slot.Skill.skillName);

            Sprite icon = UpgradeLibrary.GetSkillIcon(slot.Skill);
            bool hasIcon = icon != null;
            if (icons[i] != null)
                icons[i].sprite = icon;

            SetActive(icons[i], hasIcon);

            SetText(glyphTexts[i], hasIcon ? "" : GetGlyph(slot.Skill));
            SetEnabled(crossLinesA[i], false);
            SetEnabled(crossLinesB[i], false);
            SetColor(panels[i], slot.IsActive ? Color.Lerp(basePanelColors[i], activeTint, 0.55f) : basePanelColors[i]);

            if (slot.IsActive)
            {
                SetText(levelTexts[i], $"ACTIVE {slot.ActiveRemaining:0.0}s");
                SetFill(cooldownFills[i], 0f);
                continue;
            }

            SetText(levelTexts[i], $"Level {slot.Level}");

            float totalCooldown = slot.Skill.GetCooldown(slot.Level);
            SetFill(cooldownFills[i],
                slot.CooldownRemaining > 0f && totalCooldown > 0f ? slot.CooldownRemaining / totalCooldown : 0f);
        }
    }

    private static string GetGlyph(SkillData skill)
    {
        return string.IsNullOrEmpty(skill.skillName) ? "?" : skill.skillName.Substring(0, 1).ToUpperInvariant();
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
            text.text = value;
    }

    private static void SetFill(Image image, float amount)
    {
        if (image != null)
            image.fillAmount = Mathf.Clamp01(amount);
    }

    private static void SetColor(Image image, Color color)
    {
        if (image != null)
            image.color = color;
    }

    private static void SetActive(Component component, bool active)
    {
        if (component != null && component.gameObject.activeSelf != active)
            component.gameObject.SetActive(active);
    }

    private static void SetEnabled(Image image, bool enabled)
    {
        if (image != null && image.enabled != enabled)
            image.enabled = enabled;
    }

#if UNITY_EDITOR
    /// <summary>Editor hook for SkillCardPrefabSetup: skins the authored Slot_N children in place.</summary>
    public void AuthorCards()
    {
        for (int i = 0; i < SkillSlotController.SlotCount; i++)
            PrepareCard(i);
    }
#endif
}
