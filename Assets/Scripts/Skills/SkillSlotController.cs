using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Runtime state of one skill slot.</summary>
public class SkillSlotState
{
    public SkillData Skill;
    public int Level;
    public float CooldownRemaining;
    public float ActiveRemaining;

    public bool IsEmpty => Skill == null;
    public bool IsReady => Skill != null && CooldownRemaining <= 0f;
    public bool IsActive => ActiveRemaining > 0f;
}

/// <summary>
/// Holds up to three active skills, each bound to a key (1, 2, 3 by default)
/// or a mouse input (right / middle / extra buttons, wheel up / wheel down).
/// Bindings can be changed at runtime through the options menu. Pressing a
/// binding uses that slot's skill if it is off cooldown. Cooldowns and active
/// timers pause with the game. The scene's SkillBarUI binds to this component.
/// </summary>
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerTopDownMovement))]
[RequireComponent(typeof(PlayerInputReader))]
public class SkillSlotController : MonoBehaviour
{
    public const int SlotCount = 3;

    [Header("Keybinds (Slot 1, 2, 3)")]
    [SerializeField] private SkillBinding[] slotBindings =
    {
        SkillBinding.FromKey(Key.Digit1),
        SkillBinding.FromKey(Key.Digit2),
        SkillBinding.FromKey(Key.Digit3)
    };

    [Header("Shield Visual")]
    [SerializeField] private Color shieldColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] private float shieldScale = 1.5f;

    private const string ShieldSpritePath = "UI/ShieldBubble";

    private PlayerStats stats;
    private PlayerTopDownMovement movement;
    private PlayerInputReader input;
    private readonly SkillSlotState[] slots = new SkillSlotState[SlotCount];
    private SpriteRenderer shieldVisual;
    private static Sprite fallbackSprite;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        movement = GetComponent<PlayerTopDownMovement>();
        input = GetComponent<PlayerInputReader>();

        if (slotBindings == null || slotBindings.Length != SlotCount)
        {
            slotBindings = new[]
            {
                SkillBinding.FromKey(Key.Digit1),
                SkillBinding.FromKey(Key.Digit2),
                SkillBinding.FromKey(Key.Digit3)
            };
        }

        for (int i = 0; i < SlotCount; i++)
            slots[i] = new SkillSlotState();

        // The player object is rebuilt for every level; restore the run loadout.
        RunState.ApplyLoadout(slots, slotBindings);
    }

    private void OnEnable()
    {
        stats.OnShieldBlocked += HandleShieldBlocked;
    }

    private void OnDisable()
    {
        stats.OnShieldBlocked -= HandleShieldBlocked;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || stats.IsDead)
            return;

        TickTimers(Time.deltaTime);

        for (int i = 0; i < SlotCount; i++)
        {
            SkillBinding binding = slotBindings[i];
            if (!binding.IsBound || slots[i].IsEmpty)
                continue;

            if (binding.WasPressedThisFrame())
                TryActivate(i);
        }
    }

    private void TickTimers(float deltaTime)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            SkillSlotState slot = slots[i];

            if (slot.CooldownRemaining > 0f)
                slot.CooldownRemaining = Mathf.Max(0f, slot.CooldownRemaining - deltaTime);

            if (slot.IsActive)
            {
                slot.ActiveRemaining -= deltaTime;
                if (slot.ActiveRemaining <= 0f)
                    EndEffect(i);
            }
        }
    }

    public SkillSlotState GetSlot(int index)
    {
        return index >= 0 && index < SlotCount ? slots[index] : null;
    }

    public SkillBinding GetSlotBinding(int index)
    {
        return index >= 0 && index < SlotCount ? slotBindings[index] : default;
    }

    /// <summary>
    /// Rebinds a slot. If the binding is already used by another slot the two
    /// slots swap bindings, so every slot keeps a unique binding.
    /// </summary>
    public void SetSlotBinding(int index, SkillBinding binding)
    {
        if (index < 0 || index >= SlotCount || !binding.IsBound)
            return;

        int other = IndexOfBinding(binding);
        if (other >= 0 && other != index)
            slotBindings[other] = slotBindings[index];

        slotBindings[index] = binding;
        RunState.CaptureLoadout(slots, slotBindings);
    }

    public int IndexOfBinding(SkillBinding binding)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slotBindings[i].SameAs(binding))
                return i;
        }

        return -1;
    }

    public int FindSlot(SkillData skill)
    {
        if (skill == null)
            return -1;

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].Skill == skill)
                return i;
        }

        return -1;
    }

    public bool IsOwned(SkillData skill) => FindSlot(skill) >= 0;

    public int GetLevel(SkillData skill)
    {
        int index = FindSlot(skill);
        return index >= 0 ? slots[index].Level : 0;
    }

    public bool CanUpgrade(SkillData skill)
    {
        return skill != null && IsOwned(skill) && GetLevel(skill) < skill.maxLevel;
    }

    /// <summary>Puts a new skill into a slot at level 1, replacing whatever was there.</summary>
    public void AssignSkill(int index, SkillData skill)
    {
        if (index < 0 || index >= SlotCount || skill == null)
            return;

        int existing = FindSlot(skill);
        if (existing >= 0 && existing != index)
            ClearSlot(existing);

        ClearSlot(index);

        slots[index].Skill = skill;
        slots[index].Level = 1;
        slots[index].CooldownRemaining = 0f;
        slots[index].ActiveRemaining = 0f;
        RunState.CaptureLoadout(slots, slotBindings);
    }

    /// <summary>Upgrades an owned skill by one level, up to its maxLevel.</summary>
    public void UpgradeSkill(SkillData skill)
    {
        int index = FindSlot(skill);
        if (index < 0)
            return;

        slots[index].Level = skill.ClampLevel(slots[index].Level + 1);
        RunState.CaptureLoadout(slots, slotBindings);
    }

    public void ClearSlot(int index)
    {
        if (index < 0 || index >= SlotCount)
            return;

        if (slots[index].IsActive)
            EndEffect(index);

        slots[index].Skill = null;
        slots[index].Level = 0;
        slots[index].CooldownRemaining = 0f;
        slots[index].ActiveRemaining = 0f;
        RunState.CaptureLoadout(slots, slotBindings);
    }

    public bool TryActivate(int index)
    {
        if (index < 0 || index >= SlotCount)
            return false;

        SkillSlotState slot = slots[index];
        if (slot.IsEmpty || !slot.IsReady || stats.IsDead)
            return false;

        SkillData skill = slot.Skill;
        int level = slot.Level;
        slot.CooldownRemaining = skill.GetCooldown(level);

        switch (skill.type)
        {
            case SkillType.Dash:
                movement.Dash(input.Move, skill.GetValue(level), Mathf.Max(0.05f, skill.GetDuration(level)));
                break;

            case SkillType.BubbleShield:
                stats.SetShieldCharges(Mathf.Max(1, skill.GetIntValue(level)));
                slot.ActiveRemaining = Mathf.Max(0.05f, skill.GetDuration(level));
                ShowShield();
                break;

            case SkillType.MultiShot:
                stats.SetMultiShotCount(Mathf.Max(1, skill.GetIntValue(level)));
                slot.ActiveRemaining = Mathf.Max(0.05f, skill.GetDuration(level));
                break;
        }

        return true;
    }

    private void EndEffect(int index)
    {
        SkillSlotState slot = slots[index];
        slot.ActiveRemaining = 0f;

        if (slot.Skill == null)
            return;

        switch (slot.Skill.type)
        {
            case SkillType.BubbleShield:
                stats.SetShieldCharges(0);
                if (shieldVisual != null)
                    shieldVisual.gameObject.SetActive(false);
                break;

            case SkillType.MultiShot:
                stats.SetMultiShotCount(0);
                break;
        }
    }

    private void HandleShieldBlocked()
    {
        if (stats.ShieldCharges > 0)
            return;

        for (int i = 0; i < SlotCount; i++)
        {
            if (!slots[i].IsEmpty && slots[i].Skill.type == SkillType.BubbleShield && slots[i].IsActive)
                EndEffect(i);
        }
    }

    private void ShowShield()
    {
        if (shieldVisual == null)
        {
            GameObject bubble = new GameObject("BubbleShield");
            bubble.transform.SetParent(transform, false);
            bubble.transform.localScale = Vector3.one * shieldScale;
            shieldVisual = bubble.AddComponent<SpriteRenderer>();
            // Above the character Y-sort band so the bubble is never hidden by a sprite.
            shieldVisual.sortingOrder = 175;
        }

        Sprite sprite = Resources.Load<Sprite>(ShieldSpritePath);
        shieldVisual.sprite = sprite != null ? sprite : GetFallbackSprite();
        shieldVisual.color = shieldColor;
        shieldVisual.gameObject.SetActive(true);
    }

    private static Sprite GetFallbackSprite()
    {
        if (fallbackSprite != null)
            return fallbackSprite;

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        fallbackSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return fallbackSprite;
    }
}
