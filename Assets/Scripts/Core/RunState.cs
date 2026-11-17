using UnityEngine;

/// <summary>
/// Run-wide data that must survive a level scene load: purchased stat bonuses
/// and the skill loadout. Static because each level rebuilds its player object;
/// <see cref="GameManager.StartNewGame"/> clears it for a fresh run.
/// </summary>
public static class RunState
{
    private static readonly StatBlock statBonuses = new StatBlock();
    private static readonly SkillData[] skills = new SkillData[SkillSlotController.SlotCount];
    private static readonly int[] skillLevels = new int[SkillSlotController.SlotCount];
    private static readonly SkillBinding[] bindings = new SkillBinding[SkillSlotController.SlotCount];
    private static bool hasLoadout;

    // Domain Reload is disabled, so the previous play session's run must not leak.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Reset();
    }

    public static void Reset()
    {
        statBonuses.Clear();

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            skills[i] = null;
            skillLevels[i] = 0;
            bindings[i] = default;
        }

        hasLoadout = false;
    }

    public static void CaptureBonuses(StatBlock source)
    {
        statBonuses.CopyFrom(source);
    }

    public static void ApplyBonuses(StatBlock target)
    {
        if (target != null)
            target.CopyFrom(statBonuses);
    }

    public static void CaptureLoadout(SkillSlotState[] slots, SkillBinding[] slotBindings)
    {
        if (slots == null || slots.Length < SkillSlotController.SlotCount)
            return;

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            skills[i] = slots[i].Skill;
            skillLevels[i] = slots[i].Level;

            if (slotBindings != null && i < slotBindings.Length)
                bindings[i] = slotBindings[i];
        }

        hasLoadout = true;
    }

    public static void ApplyLoadout(SkillSlotState[] slots, SkillBinding[] slotBindings)
    {
        if (!hasLoadout || slots == null || slots.Length < SkillSlotController.SlotCount)
            return;

        for (int i = 0; i < SkillSlotController.SlotCount; i++)
        {
            slots[i].Skill = skills[i];
            slots[i].Level = skillLevels[i];
            slots[i].CooldownRemaining = 0f;
            slots[i].ActiveRemaining = 0f;

            if (slotBindings != null && i < slotBindings.Length)
                slotBindings[i] = bindings[i];
        }
    }
}
