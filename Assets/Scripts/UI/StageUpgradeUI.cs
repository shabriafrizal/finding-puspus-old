using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows three random upgrades when a stage is cleared. Pauses the game and
/// applies the picked card. Stat cards stack additively on PlayerStats.
/// Skill cards upgrade an owned skill or open the slot/keybind menu to equip a
/// new one. Only the seven supported stats and three supported skills can ever
/// be offered, even if the scene still holds an older upgrade pool.
/// </summary>
public class StageUpgradeUI : MonoBehaviour
{
    public event Action<UpgradeData> OnUpgradeApplied;

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private SkillSlotController skillSlots;
    [SerializeField] private SkillSlotPickerUI slotPicker;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private UpgradeCardUI[] cardButtons;

    [Header("Upgrade Pool")]
    [Tooltip("0 = not set up yet; the supported default pool is used. The editor installer stamps the current version.")]
    [SerializeField] private int contentVersion;
    [SerializeField] private List<UpgradeData> upgradePool = new List<UpgradeData>();

    public bool IsOpen { get; private set; }

    private float previousTimeScale = 1f;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void ResolveReferences()
    {
        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();

        if (skillSlots == null && playerStats != null)
        {
            skillSlots = playerStats.GetComponent<SkillSlotController>();
            if (skillSlots == null)
                skillSlots = playerStats.gameObject.AddComponent<SkillSlotController>();
        }

        if (skillSlots == null)
            skillSlots = FindAnyObjectByType<SkillSlotController>();

        if (slotPicker == null)
            slotPicker = FindAnyObjectByType<SkillSlotPickerUI>(FindObjectsInactive.Include);
    }

    /// <summary>Call this when all enemies in a stage are defeated.</summary>
    public void OpenUpgradeScreen()
    {
        if (IsOpen)
            return;

        if (panelRoot == null || cardButtons == null || cardButtons.Length == 0)
        {
            Debug.LogWarning("StageUpgradeUI: panel or cards are not assigned.");
            return;
        }

        ResolveReferences();

        List<UpgradeData> pool = UpgradeLibrary.GetPool(upgradePool, contentVersion);
        List<UpgradeData> randomChoices = GetRandomUpgrades(cardButtons.Length, pool);
        if (randomChoices.Count == 0)
        {
            Debug.LogWarning("StageUpgradeUI: upgrade pool is empty.");
            return;
        }

        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(false);

        panelRoot.SetActive(true);

        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (cardButtons[i] == null)
                continue;

            bool hasChoice = i < randomChoices.Count;
            cardButtons[i].gameObject.SetActive(hasChoice);

            if (hasChoice)
            {
                UpgradeData choice = randomChoices[i];
                cardButtons[i].Setup(choice, GetCardLabel(choice), GetCardDescription(choice), OnCardPicked);
            }
        }
    }

    private void OnCardPicked(UpgradeData chosenUpgrade)
    {
        if (!IsOpen)
            return;

        SkillData skill = ResolveSkill(chosenUpgrade);
        if (skill != null && skillSlots != null)
        {
            if (skillSlots.IsOwned(skill))
            {
                skillSlots.UpgradeSkill(skill);
                FinishPick(chosenUpgrade);
                return;
            }

            if (slotPicker == null)
                slotPicker = SkillSlotPickerUI.EnsureFor(skillSlots, panelRoot.transform.parent);

            if (slotPicker != null)
            {
                // The picker closes the upgrade screen through the callback.
                slotPicker.Open(skill, () => FinishPick(chosenUpgrade));
                return;
            }

            skillSlots.AssignSkill(0, skill);
            FinishPick(chosenUpgrade);
            return;
        }

        if (playerStats != null)
            playerStats.ApplyUpgrade(chosenUpgrade);

        FinishPick(chosenUpgrade);
    }

    private void FinishPick(UpgradeData chosenUpgrade)
    {
        CloseUpgradeScreen();
        OnUpgradeApplied?.Invoke(chosenUpgrade);
    }

    public void CloseUpgradeScreen()
    {
        if (!IsOpen)
            return;

        IsOpen = false;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        Time.timeScale = previousTimeScale;

        if (GameManager.Instance != null)
            GameManager.Instance.SetPauseInputEnabled(true);
    }

    private SkillData ResolveSkill(UpgradeData upgrade)
    {
        if (upgrade == null || upgrade.category != UpgradeCategory.Active)
            return null;

        return SkillLibrary.Resolve(upgrade);
    }

    private string GetCardLabel(UpgradeData upgrade)
    {
        SkillData skill = ResolveSkill(upgrade);
        if (skill == null)
            return upgrade.category.ToString().ToUpper();

        if (skillSlots == null || !skillSlots.IsOwned(skill))
            return "ACTIVE  •  NEW";

        int level = skillSlots.GetLevel(skill);
        return $"ACTIVE  •  LV {level} → {level + 1}";
    }

    private string GetCardDescription(UpgradeData upgrade)
    {
        SkillData skill = ResolveSkill(upgrade);
        if (skill == null)
            return upgrade.description;

        int level = skillSlots != null ? skillSlots.GetLevel(skill) : 0;
        if (level <= 0)
            return $"{skill.description} Cooldown {skill.GetCooldown(1):0}s.";

        int next = skill.ClampLevel(level + 1);

        switch (skill.type)
        {
            case SkillType.Dash:
                return $"Dash distance {skill.GetValue(level):0.#} → {skill.GetValue(next):0.#}. " +
                       $"Cooldown {skill.GetCooldown(next):0}s.";

            case SkillType.BubbleShield:
                return $"Covers 1 hit. Duration {skill.GetDuration(level):0.#}s → {skill.GetDuration(next):0.#}s. " +
                       $"Cooldown {skill.GetCooldown(next):0}s.";

            default:
                return $"Bullets per shot {skill.GetIntValue(level)} → {skill.GetIntValue(next)}. " +
                       $"Duration {skill.GetDuration(level):0.#}s → {skill.GetDuration(next):0.#}s. " +
                       $"Cooldown {skill.GetCooldown(next):0}s.";
        }
    }

    private bool IsSelectable(UpgradeData upgrade)
    {
        SkillData skill = ResolveSkill(upgrade);
        if (skill == null)
            return upgrade.category == UpgradeCategory.Stat;

        if (skillSlots == null || !skillSlots.IsOwned(skill))
            return true;

        return skillSlots.CanUpgrade(skill);
    }

    private List<UpgradeData> GetRandomUpgrades(int count, List<UpgradeData> pool)
    {
        var available = new List<UpgradeData>();
        foreach (UpgradeData upgrade in pool)
        {
            if (upgrade != null && IsSelectable(upgrade))
                available.Add(upgrade);
        }

        var picked = new List<UpgradeData>();
        for (int i = 0; i < count && available.Count > 0; i++)
        {
            int index = UnityEngine.Random.Range(0, available.Count);
            picked.Add(available[index]);
            available.RemoveAt(index);
        }

        return picked;
    }

    private void OnDisable()
    {
        if (IsOpen)
            CloseUpgradeScreen();
    }
}
