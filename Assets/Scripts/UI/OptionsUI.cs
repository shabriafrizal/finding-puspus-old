using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Binds sliders/toggle to OptionsManager. Put it on the options panel: when
/// the panel is enabled it refreshes from saved values, and while it is open
/// every change is applied and stored immediately.
/// Also builds the skill keybind rows at runtime (slot name + key button), so
/// skill keys are rebound from the Options panel instead of the HUD.
/// </summary>
public class OptionsUI : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Mute Toggles")]
    [SerializeField] private Toggle masterMuteToggle;
    [SerializeField] private Toggle bgmMuteToggle;
    [SerializeField] private Toggle sfxMuteToggle;

    [Header("Toggle")]
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Optional Panel Root")]
    [SerializeField] private GameObject panelRoot;

    [Header("Skill Keybinds (optional parent)")]
    [SerializeField] private Transform keybindContainer;

    private const float KeybindColumnX = 600f;

    private SkillSlotController skillSlots;
    private GameObject keybindRoot;
    private readonly TextMeshProUGUI[] keybindNames = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private readonly TextMeshProUGUI[] keybindKeys = new TextMeshProUGUI[SkillSlotController.SlotCount];
    private bool keybindsBuilt;
    private int listeningSlot = -1;
    private bool pauseInputWasEnabled = true;
    private bool pendingPauseRestore;
    private bool pendingPauseValue;

    private void OnEnable()
    {
        Refresh();
        AddListeners();
        EnsureKeybindSection();
        RefreshKeybinds();
    }

    private void OnDisable()
    {
        RemoveListeners();

        // LateUpdate never runs while the panel is hidden, so restore pause
        // input immediately when the panel closes mid-rebind.
        if (listeningSlot >= 0)
        {
            listeningSlot = -1;

            if (GameManager.Instance != null)
                GameManager.Instance.SetPauseInputEnabled(pauseInputWasEnabled);

            RefreshKeybinds();
        }
        else if (pendingPauseRestore)
        {
            pendingPauseRestore = false;

            if (GameManager.Instance != null)
                GameManager.Instance.SetPauseInputEnabled(pendingPauseValue);
        }
    }

    private void AddListeners()
    {
        if (masterSlider != null) masterSlider.onValueChanged.AddListener(HandleMasterChanged);
        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(HandleBgmChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
        if (masterMuteToggle != null) masterMuteToggle.onValueChanged.AddListener(HandleMasterMuteChanged);
        if (bgmMuteToggle != null) bgmMuteToggle.onValueChanged.AddListener(HandleBgmMuteChanged);
        if (sfxMuteToggle != null) sfxMuteToggle.onValueChanged.AddListener(HandleSfxMuteChanged);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(HandleFullscreenChanged);
    }

    private void RemoveListeners()
    {
        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(HandleMasterChanged);
        if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(HandleBgmChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
        if (masterMuteToggle != null) masterMuteToggle.onValueChanged.RemoveListener(HandleMasterMuteChanged);
        if (bgmMuteToggle != null) bgmMuteToggle.onValueChanged.RemoveListener(HandleBgmMuteChanged);
        if (sfxMuteToggle != null) sfxMuteToggle.onValueChanged.RemoveListener(HandleSfxMuteChanged);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(HandleFullscreenChanged);
    }

    public void Refresh()
    {
        if (OptionsManager.Instance == null)
            return;

        OptionsManager options = OptionsManager.Instance;

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(options.MasterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(options.BgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(options.SfxVolume);
        if (masterMuteToggle != null) masterMuteToggle.SetIsOnWithoutNotify(options.IsMasterMuted);
        if (bgmMuteToggle != null) bgmMuteToggle.SetIsOnWithoutNotify(options.IsBgmMuted);
        if (sfxMuteToggle != null) sfxMuteToggle.SetIsOnWithoutNotify(options.IsSfxMuted);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(options.IsFullscreen);
    }

    public void Show()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (listeningSlot >= 0)
            CancelListening();

        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void TogglePanel()
    {
        if (panelRoot != null) panelRoot.SetActive(!panelRoot.activeSelf);
    }

    private void EnsureKeybindSection()
    {
        if (skillSlots == null)
            skillSlots = Object.FindAnyObjectByType<SkillSlotController>(FindObjectsInactive.Include);

        if (!keybindsBuilt)
            BuildKeybindSection();

        if (keybindRoot != null)
            keybindRoot.SetActive(skillSlots != null);
    }

    private void BuildKeybindSection()
    {
        if (keybindsBuilt)
            return;

        Transform parent = keybindContainer != null ? keybindContainer : transform;
        if (parent == null)
            return;

        keybindsBuilt = true;

        // The pause prefab authors the rows; only build them when they are missing.
        if (BindAuthoredKeybinds(parent))
        {
            keybindRoot = parent.gameObject;
            return;
        }

        CreateKeybindSection(parent);
    }

    private bool BindAuthoredKeybinds(Transform parent)
    {
        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            Transform name = parent.Find($"Slot_{i + 1}");
            Transform key = parent.Find($"Key_{i + 1}");

            if (name == null || name.GetComponent<TextMeshProUGUI>() == null ||
                key == null || key.GetComponent<Button>() == null)
                return false;
        }

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            TextMeshProUGUI nameText = parent.Find($"Slot_{i + 1}").GetComponent<TextMeshProUGUI>();
            Button keyButton = parent.Find($"Key_{i + 1}").GetComponent<Button>();

            int index = i;
            keyButton.onClick.AddListener(() => BeginListening(index));

            keybindNames[i] = nameText;
            keybindKeys[i] = keyButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        return true;
    }

    private void CreateKeybindSection(Transform parent)
    {
        keybindRoot = new GameObject("SkillKeybinds", typeof(RectTransform));
        keybindRoot.transform.SetParent(parent, false);

        RectTransform rect = keybindRoot.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        SkillUIUtility.CreateText(
            keybindRoot.transform, "Title", "SKILL KEYBINDS", 24, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(KeybindColumnX, 145f), new Vector2(420f, 32f), true);

        SkillUIUtility.CreateText(
            keybindRoot.transform, "Hint", "Press a key, mouse button or wheel. Esc cancels.",
            15, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(KeybindColumnX, 115f), new Vector2(480f, 36f));

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            float y = 64f - i * 62f;

            keybindNames[i] = SkillUIUtility.CreateText(
                keybindRoot.transform, $"Skill_{i + 1}", "", 18, Color.white,
                TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
                new Vector2(KeybindColumnX - 120f, y), new Vector2(260f, 34f));

            Button keyButton = SkillUIUtility.CreateButton(
                keybindRoot.transform, $"Key_{i + 1}", "", new Vector2(0.5f, 0.5f),
                new Vector2(KeybindColumnX + 90f, y), new Vector2(140f, 46f), 20);

            int index = i;
            keyButton.onClick.AddListener(() => BeginListening(index));

            keybindKeys[i] = keyButton.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void RefreshKeybinds()
    {
        if (skillSlots == null)
            return;

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            SkillSlotState slot = skillSlots.GetSlot(i);
            string keyLabel = SkillUIUtility.BindingLabel(skillSlots.GetSlotBinding(i));

            if (keybindNames[i] != null)
            {
                keybindNames[i].text = slot == null || slot.IsEmpty
                    ? $"Slot {i + 1}  -  Empty"
                    : $"{slot.Skill.skillName}  Lv {slot.Level}";
            }

            if (keybindKeys[i] != null)
                keybindKeys[i].text = listeningSlot == i ? "PRESS..." : keyLabel;
        }
    }

    private void BeginListening(int index)
    {
        if (skillSlots == null)
            return;

        // Only capture the previous pause state when starting a fresh listen;
        // switching rows while already listening keeps the original value.
        if (listeningSlot < 0)
        {
            pauseInputWasEnabled = GameManager.Instance == null || GameManager.Instance.PauseInputEnabled;

            if (GameManager.Instance != null)
                GameManager.Instance.SetPauseInputEnabled(false);
        }

        listeningSlot = index;
        RefreshKeybinds();
    }

    private void CancelListening()
    {
        if (listeningSlot < 0)
            return;

        listeningSlot = -1;

        // Restore on the next LateUpdate so the Escape press that cancelled
        // listening cannot also toggle pause in this frame.
        pendingPauseValue = pauseInputWasEnabled;
        pendingPauseRestore = true;

        RefreshKeybinds();
    }

    private void Update()
    {
        if (listeningSlot < 0)
            return;

        BindingInputResult result = SkillUIUtility.ReadBindingInput(out SkillBinding binding);
        if (result == BindingInputResult.Cancelled)
        {
            CancelListening();
            return;
        }

        if (result != BindingInputResult.Captured)
            return;

        if (listeningSlot < SkillSlotController.SlotCount)
            skillSlots.SetSlotBinding(listeningSlot, binding);

        CancelListening();
    }

    private void LateUpdate()
    {
        if (!pendingPauseRestore)
            return;

        pendingPauseRestore = false;

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(pendingPauseValue);
    }

    private void HandleMasterChanged(float value)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetMasterVolume(value);
    }

    private void HandleBgmChanged(float value)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetBgmVolume(value);
    }

    private void HandleSfxChanged(float value)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetSfxVolume(value);
    }

    private void HandleMasterMuteChanged(bool muted)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetMasterMuted(muted);
    }

    private void HandleBgmMuteChanged(bool muted)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetBgmMuted(muted);
    }

    private void HandleSfxMuteChanged(bool muted)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetSfxMuted(muted);
    }

    private void HandleFullscreenChanged(bool value)
    {
        if (OptionsManager.Instance != null) OptionsManager.Instance.SetFullscreen(value);
    }
}
