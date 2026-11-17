using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD skill bar: three compact 150x150 icons at the bottom center, authored in
/// the scene as "SkillBar" under the HUD. The skill name, level and cooldown /
/// active status are drawn just above each icon, and a vertical fill shows the
/// remaining cooldown over the icon. Keybinds are rebound from the Options panel.
/// </summary>
public class SkillBarUI : MonoBehaviour
{
    [SerializeField] private SkillSlotController skillSlots;

    [Header("Colors")]
    [SerializeField] private Color readyColor = new Color(0.12f, 0.16f, 0.26f, 0.92f);
    [SerializeField] private Color activeColor = new Color(0.16f, 0.42f, 0.50f, 0.95f);
    [SerializeField] private Color emptyColor = new Color(0.07f, 0.08f, 0.11f, 0.55f);

    private readonly Image[] backgrounds = new Image[SkillSlotController.SlotCount];
    private readonly Image[] cooldownFills = new Image[SkillSlotController.SlotCount];
    private readonly Image[] icons = new Image[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] glyphTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] keyTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] nameTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] statusTexts = new TextMeshProUGUI[SkillSlotController.SlotCount];

    private void Awake()
    {
        if (skillSlots == null)
            skillSlots = FindAnyObjectByType<SkillSlotController>();

        BindSceneHierarchy();
    }

    private void Update()
    {
        if (skillSlots == null)
            return;

        Refresh();
    }

    private void BindSceneHierarchy()
    {
        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            Transform slot = transform.Find($"Slot_{i + 1}");
            if (slot == null)
                continue;

            backgrounds[i] = slot.GetComponent<Image>();
            icons[i] = FindChild<Image>(slot, "Icon");
            glyphTexts[i] = FindChild<TextMeshProUGUI>(slot, "Glyph");
            cooldownFills[i] = FindChild<Image>(slot, "Cooldown");
            keyTexts[i] = FindChild<TextMeshProUGUI>(slot, "Key");
            nameTexts[i] = FindChild<TextMeshProUGUI>(slot, "Name");
            statusTexts[i] = FindChild<TextMeshProUGUI>(slot, "Status");
        }
    }

    private static T FindChild<T>(Transform parent, string name) where T : Component
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<T>() : null;
    }

    private void Refresh()
    {
        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            SkillSlotState slot = skillSlots != null ? skillSlots.GetSlot(i) : null;

            if (keyTexts[i] != null)
                keyTexts[i].text = SkillUIUtility.BindingLabel(
                    skillSlots != null ? skillSlots.GetSlotBinding(i) : default, true);

            if (slot == null || slot.IsEmpty)
            {
                SetText(nameTexts[i], "EMPTY");
                SetText(statusTexts[i], "-");
                SetFill(cooldownFills[i], 0f);
                SetColor(backgrounds[i], emptyColor);
                if (icons[i] != null)
                    icons[i].enabled = false;
                SetText(glyphTexts[i], "");
                continue;
            }

            SetText(nameTexts[i], slot.Skill.skillName);

            if (icons[i] != null)
            {
                icons[i].sprite = slot.Skill.icon;
                icons[i].enabled = slot.Skill.icon != null;
            }

            SetText(glyphTexts[i], slot.Skill.icon != null ? "" : GetGlyph(slot.Skill));

            string level = $"Lv {slot.Level}/{slot.Skill.maxLevel}";

            if (slot.IsActive)
            {
                SetText(statusTexts[i], $"{level}  ·  ACTIVE {slot.ActiveRemaining:0.0}s");
                SetFill(cooldownFills[i], 0f);
                SetColor(backgrounds[i], activeColor);
                continue;
            }

            float totalCooldown = slot.Skill.GetCooldown(slot.Level);
            if (slot.CooldownRemaining > 0f)
            {
                SetText(statusTexts[i], $"{level}  ·  {slot.CooldownRemaining:0.0}s");
                SetFill(cooldownFills[i], totalCooldown > 0f ? slot.CooldownRemaining / totalCooldown : 0f);
                SetColor(backgrounds[i], readyColor);
            }
            else
            {
                SetText(statusTexts[i], $"{level}  ·  READY");
                SetFill(cooldownFills[i], 0f);
                SetColor(backgrounds[i], readyColor);
            }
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
}
