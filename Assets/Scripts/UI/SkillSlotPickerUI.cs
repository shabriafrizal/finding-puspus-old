using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Slot and keybind menu. When a new skill is picked it asks which slot the
/// skill should go into (replacing whatever is there). Every slot's key can
/// also be rebound: click a key button, then press the new key.
///
/// The layout is authored in Assets/Prefabs/UI/SkillSlotPicker.prefab (an
/// inactive instance under the Canvas, like the HUD); this script only binds
/// the children by name. Scenes without that instance still get the
/// runtime-built panel, so the menu never goes missing.
/// </summary>
public class SkillSlotPickerUI : MonoBehaviour
{
    [SerializeField] private SkillSlotController skillSlots;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private Image pendingIcon;

    private readonly Button[] slotButtons = new Button[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly Button[] keyButtons = new Button[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] keyLabels = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly Image[] slotIcons = new Image[SkillSlotController.SlotCount];

    private SkillData pendingSkill;
    private Action onChosen;
    private int listeningSlot = -1;
    private float previousTimeScale = 1f;
    private bool built;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;
    public bool HasPendingSkill => pendingSkill != null;

    public static SkillSlotPickerUI EnsureFor(SkillSlotController controller)
    {
        return EnsureFor(controller, null);
    }

    public static SkillSlotPickerUI EnsureFor(SkillSlotController controller, Transform parent)
    {
        SkillSlotPickerUI existing = Object.FindAnyObjectByType<SkillSlotPickerUI>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.Initialize(controller);
            return existing;
        }

        Transform canvasTransform = parent != null ? parent : SkillUIUtility.GetOrCreateCanvas().transform;

        GameObject panel = new GameObject("SkillSlotPicker", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasTransform, false);
        panel.transform.SetAsLastSibling();

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.02f, 0.025f, 0.06f, 0.97f);
        background.raycastTarget = true;

        panel.SetActive(false);
        SkillSlotPickerUI picker = panel.AddComponent<SkillSlotPickerUI>();
        picker.Initialize(controller);
        return picker;
    }

    public void Initialize(SkillSlotController controller)
    {
        skillSlots = controller;
        panelRoot = gameObject;
        BuildIfNeeded();
        panelRoot.SetActive(false);
    }

    private void Awake()
    {
        if (skillSlots == null)
            skillSlots = Object.FindAnyObjectByType<SkillSlotController>();

        if (panelRoot == null)
            panelRoot = gameObject;

        BuildIfNeeded();
    }

    private void BuildIfNeeded()
    {
        if (built)
            return;

        built = true;

        // An authored prefab starts inactive, so Awake has not run yet.
        if (panelRoot == null)
            panelRoot = gameObject;

        if (BindAuthoredPanel())
            return;

        // Fallback: build the panel for scenes that have no authored instance.
        titleText = SkillUIUtility.CreateText(
            transform, "Title", "KEYBINDS", 46, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1200f, 60f), true);

        subtitleText = SkillUIUtility.CreateText(
            transform, "Subtitle", "", 22, new Color(1f, 1f, 1f, 0.65f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 245f), new Vector2(1200f, 40f));

        pendingIcon = SkillUIUtility.CreateImage(
            transform, "PendingIcon", new Vector2(0.5f, 0.5f),
            new Vector2(0f, 390f), new Vector2(96f, 96f), Color.white);
        pendingIcon.preserveAspect = true;
        pendingIcon.enabled = false;

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            float y = 120f - i * 120f;

            slotButtons[i] = SkillUIUtility.CreateButton(
                transform, $"Slot_{i + 1}", "", new Vector2(0.5f, 0.5f),
                new Vector2(-110f, y), new Vector2(760f, 72f), 24);

            int index = i;
            slotButtons[i].onClick.AddListener(() => OnSlotClicked(index));

            keyButtons[i] = SkillUIUtility.CreateButton(
                transform, $"Key_{i + 1}", "", new Vector2(0.5f, 0.5f),
                new Vector2(370f, y), new Vector2(160f, 72f), 26);

            keyButtons[i].onClick.AddListener(() => BeginListening(index));

            slotLabels[i] = slotButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            keyLabels[i] = keyButtons[i].GetComponentInChildren<TextMeshProUGUI>();

            // Room for the skill icon on the left of the slot row.
            if (slotLabels[i] != null)
            {
                RectTransform labelRect = slotLabels[i].rectTransform;
                labelRect.offsetMin = new Vector2(72f, 3f);
                labelRect.offsetMax = new Vector2(-12f, -3f);
                slotLabels[i].alignment = TextAlignmentOptions.MidlineLeft;
            }

            slotIcons[i] = SkillUIUtility.CreateImage(
                slotButtons[i].transform, "Icon", new Vector2(0.5f, 0.5f),
                new Vector2(-340f, 0f), new Vector2(48f, 48f), Color.white);
            slotIcons[i].preserveAspect = true;
            slotIcons[i].transform.SetAsFirstSibling();
        }

        SkillUIUtility.CreateText(
            transform, "Hint",
            "Click a slot to equip the chosen skill. Click a key button, then press a key, mouse button or wheel. Esc cancels.",
            20, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(1250f, 36f));

        Button back = SkillUIUtility.CreateButton(
            transform, "Back", "BACK", new Vector2(0.5f, 0.5f),
            new Vector2(0f, -305f), new Vector2(200f, 56f), 22);
        back.onClick.AddListener(Close);
    }

    /// <summary>
    /// Binds the authored prefab children by name. Returns false when any of
    /// them is missing so the caller builds the panel instead.
    /// </summary>
    private bool BindAuthoredPanel()
    {
        TextMeshProUGUI title = FindChild<TextMeshProUGUI>(transform, "Title");
        var slots = new Button[SkillSlotController.SlotCount];
        var keys = new Button[SkillSlotController.SlotCount];

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            slots[i] = FindChild<Button>(transform, $"Slot_{i + 1}");
            keys[i] = FindChild<Button>(transform, $"Key_{i + 1}");
        }

        bool complete = title != null;

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
            complete &= slots[i] != null && keys[i] != null;

        if (!complete)
        {
            if (title != null || slots[0] != null)
                Debug.LogWarning("SkillSlotPicker: authored panel is incomplete, building it at runtime instead.");

            return false;
        }

        titleText = title;
        subtitleText = FindChild<TextMeshProUGUI>(transform, "Subtitle");
        pendingIcon = FindChild<Image>(transform, "PendingIcon");

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            int index = i;
            slotButtons[i] = slots[i];
            keyButtons[i] = keys[i];
            slotLabels[i] = slots[i].GetComponentInChildren<TextMeshProUGUI>();
            keyLabels[i] = keys[i].GetComponentInChildren<TextMeshProUGUI>();
            slotIcons[i] = FindChild<Image>(slots[i].transform, "Icon");
            slots[i].onClick.AddListener(() => OnSlotClicked(index));
            keys[i].onClick.AddListener(() => BeginListening(index));
        }

        Button back = FindChild<Button>(transform, "Back");
        if (back != null)
            back.onClick.AddListener(Close);

        return true;
    }

    private static T FindChild<T>(Transform parent, string name) where T : Component
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<T>() : null;
    }

    public void Open(SkillData skill, Action onChosenCallback)
    {
        OpenInternal(skill, onChosenCallback);
    }

    public void OpenBindings()
    {
        OpenBindings(-1);
    }

    /// <summary>Opens the keybind menu, optionally listening for a specific slot's new key.</summary>
    public void OpenBindings(int slotToRebind)
    {
        OpenInternal(null, null);

        if (slotToRebind >= 0 && slotToRebind < SkillSlotController.SlotCount && IsOpen)
            BeginListening(slotToRebind);
    }

    private void OnSlotClicked(int index)
    {
        // With a skill waiting, the slot is the target. Otherwise clicking the
        // slot (including an occupied/active one) starts rebinding its key.
        if (pendingSkill != null)
            ChooseSlot(index);
        else
            BeginListening(index);
    }

    private void OpenInternal(SkillData skill, Action callback)
    {
        if (skillSlots == null)
            skillSlots = Object.FindAnyObjectByType<SkillSlotController>();

        if (skillSlots == null)
        {
            callback?.Invoke();
            return;
        }

        pendingSkill = skill;
        onChosen = callback;
        listeningSlot = -1;

        BuildIfNeeded();
        Refresh();

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(false);

        panelRoot.SetActive(true);
    }

    private void ChooseSlot(int index)
    {
        if (pendingSkill == null)
            return;

        skillSlots.AssignSkill(index, pendingSkill);

        Action callback = onChosen;
        Close();
        callback?.Invoke();
    }

    private void BeginListening(int index)
    {
        listeningSlot = index;
        Refresh();
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (listeningSlot >= 0)
        {
            BindingInputResult result = SkillUIUtility.ReadBindingInput(out SkillBinding binding);

            if (result == BindingInputResult.Cancelled)
            {
                listeningSlot = -1;
                Refresh();
            }
            else if (result == BindingInputResult.Captured)
            {
                skillSlots.SetSlotBinding(listeningSlot, binding);
                listeningSlot = -1;
                Refresh();
            }

            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void Refresh()
    {
        if (skillSlots == null)
            return;

        if (titleText != null)
        {
            titleText.text = pendingSkill != null
                ? $"EQUIP {pendingSkill.skillName.ToUpperInvariant()}"
                : "KEYBINDS";
        }

        if (subtitleText != null)
        {
            subtitleText.text = pendingSkill != null
                ? "Choose a slot for this skill. Click a key to rebind that slot."
                : "Click a slot or its key to rebind it.";
        }

        if (pendingIcon != null)
        {
            Sprite icon = pendingSkill != null ? UpgradeLibrary.GetSkillIcon(pendingSkill) : null;
            pendingIcon.sprite = icon;
            pendingIcon.enabled = icon != null;
        }

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            SkillSlotState slot = skillSlots.GetSlot(i);
            string keyLabel = SkillUIUtility.BindingLabel(skillSlots.GetSlotBinding(i));

            Sprite icon = slot != null && !slot.IsEmpty ? UpgradeLibrary.GetSkillIcon(slot.Skill) : null;
            if (slotIcons[i] != null)
            {
                slotIcons[i].sprite = icon;
                slotIcons[i].enabled = icon != null;
            }

            string slotText;
            if (slot == null || slot.IsEmpty)
            {
                slotText = $"[{keyLabel}]   Empty slot";
            }
            else
            {
                slotText = $"[{keyLabel}]   {slot.Skill.skillName}  Lv {slot.Level}/{slot.Skill.maxLevel}";
                if (pendingSkill != null)
                    slotText += "   (replace)";
            }

            if (slotLabels[i] != null)
                slotLabels[i].text = slotText;

            if (slotButtons[i] != null)
                slotButtons[i].interactable = true;

            if (keyLabels[i] != null)
                keyLabels[i].text = listeningSlot == i ? "PRESS..." : keyLabel;
        }
    }

    private void Close()
    {
        if (panelRoot == null || !panelRoot.activeSelf)
            return;

        panelRoot.SetActive(false);

        pendingSkill = null;
        onChosen = null;
        listeningSlot = -1;

        Time.timeScale = previousTimeScale;

        if (GameManager.Instance != null && previousTimeScale > 0f)
            GameManager.Instance.SetPauseInputEnabled(true);
    }

    private void OnDisable()
    {
        if (panelRoot != null && panelRoot.activeSelf)
            Close();
    }
}
