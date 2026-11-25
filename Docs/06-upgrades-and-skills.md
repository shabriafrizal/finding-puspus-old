# 06 — Upgrades & Skills

Two draft-able reward types share one screen: **stat cards** (permanent run bonuses) and
**skill cards** (active abilities bound to keys). Everything stacks **additively on the
base value** — nothing ever compounds. Crit Rate adds flat chance points instead of a
percentage of its base.

## Stat model (`Assets/Scripts/Stats`)

`StatType` enumerates the **only** seven upgradable stats:

```csharp
public enum StatType { MaxHealth, AttackDamage, MoveSpeed, BulletSpeed, BulletSize, CritRate, CritDamage }
```

`StatBlock` is the bonus pool — a `Dictionary<StatType, float>` with:

```csharp
float GetBonus(StatType)        // Σ picked percentages, e.g. 0.20 for two +10% picks
float GetMultiplier(StatType)   // 1 + bonus
void  AddBonus(StatType, float) // accumulate
void  Clear()
```

> `final = base × (1 + Σ bonuses)` — two +10% picks give ×1.20, never ×1.21.
> Crit Rate is the exception: `final = base + Σ bonuses` (10% base + 5% per pick).
> `StatBlock` has no Unity dependency; the math is unit-testable outside the editor.

## The seven stat upgrades (`StatUpgradeDefinition.All`)

Pure data, shared by the runtime fallback pool and the editor installer:

| Card | Bonus | Note |
| --- | --- | --- |
| +15% Max Health | 0.15 | Also heals the gained amount |
| +10% Attack Damage | 0.10 | |
| +10% Move Speed | 0.10 | |
| +10% Bullet Speed | 0.10 | |
| +15% Bullet Size | 0.15 | |
| +5% Crit Rate | 0.05 | Flat +5% chance; base 10% → two picks = 20% |
| +20% Crit Damage | 0.20 | × base 150% → two picks = 210% |

## UpgradeData & UpgradeLibrary (`Assets/Scripts/Upgrades`)

`UpgradeData` (ScriptableObject, `Roguelike/Upgrade Data`):

| Field | Used when |
| --- | --- |
| `upgradeName`, `description`, `icon` | Always — card presentation |
| `category` | `Stat` or `Active` |
| `statType`, `percentBonus` | `category == Stat` (Crit Rate stores flat chance points, e.g. `0.05` = +5%) |
| `abilityID`, `skill` | `category == Active` (`skill` preferred; `abilityID` resolves legacy assets) |

`UpgradeLibrary` (static) resolves and validates the pool:

- `ContentVersion = 2` — bump whenever the supported stat/skill set changes.
- `GetPool(serializedPool, sceneContentVersion)` returns the scene's serialized pool
  **only** when its version matches and every entry is supported; otherwise it returns
  `GetDefaults()`. A stale scene can therefore never offer removed stats or dead skill
  cards.
- `GetDefaults()` returns the `UpgradeData` assets under `Resources/Upgrades` (scanned via
  `Resources.LoadAll<UpgradeData>("Upgrades")`), so editing a card's `icon`, name or
  description in the Inspector shows up in the draft immediately. When no asset exists
  yet it builds the 7 stats + 3 skills in memory instead, and it rebuilds the cache if
  any entry was destroyed (no-domain-reload safety).
- `CreateStatUpgrade(...)` / `CreateSkillUpgrade(skill)` create runtime instances
  (also used by the installer to author real assets). Both assign the
  `Resources/UI/StatDamage` fallback sprite; the authored upgrade and skill assets
  carry their own icons from `Assets/Resources/UI/Skills/`.

## The draft flow (`StageUpgradeUI`)

`StageController` calls `OpenUpgradeScreen()` when the last dummy or enemy dies (or the
Win Stage button calls it):

1. Resolves the pool (`UpgradeLibrary.GetPool`), filters to *selectable* cards
   (stat cards always; skill cards only when new or upgradeable), and picks 3 at random
   without replacement.
2. Stores `previousTimeScale`, sets `Time.timeScale = 0`, and disables
   `GameManager.PauseInputEnabled` so `Esc` can't stack pause on top.
3. Fills each `UpgradeCardUI` with name, category label and a generated description.
4. On pick:
   - **Stat** → `PlayerStats.ApplyUpgrade`.
   - **Skill, unowned** → `SkillSlotPickerUI` asks for a slot; picking a slot assigns the
     skill at level 1 (replacing whatever was there).
   - **Skill, owned** → `SkillSlotController.UpgradeSkill` (+1 level, clamped to max).
5. `CloseUpgradeScreen()` restores the previous time scale, re-enables pause input and
   raises `OnUpgradeApplied(UpgradeData)`.

Card labels are just the category: `STAT` or `ACTIVE`. Skill card descriptions show
concrete numbers (dash distance, shield duration, bullet count, cooldown) at the current
and next level, with `->` between the two values.

Picks are saved to `RunState`: `PlayerStats.ApplyUpgrade` captures the stat bonus block,
and `SkillSlotController` captures the three slots (skill, level, keybinds) on every
assign/upgrade/rebind. The next level's player object restores both in `Awake`, so a run
keeps its build across scenes. `GoalZone` also captures the current health before loading,
so the player arrives at the next level with the same HP (clamped to the new max). Shield
charges and Multi Shot/cooldown timers still reset per level. `GameManager.StartNewGame`
resets `RunState` for a new run.

---

## Skills (`Assets/Scripts/Skills`)

### Definitions

`SkillType { Dash, BubbleShield, MultiShot }`. `SkillDefinition.Get(type)` holds the spec
values; `SkillData` assets and runtime fallbacks are both built from them:

| Skill | Cooldown | Duration | Effect value | Per level (additive) | Max level |
| --- | --- | --- | --- | --- | --- |
| **Dash** | 10 s | 0.15 s dash | 4 distance | +1.5 distance | 3 |
| **Bubble Shield** | 20 s | 10 s | 1 hit covered | +50% duration | 3 |
| **Multi Shot** | 15 s | 5 s | 2 bullets/shot | +1 bullet | 3 |

### Level math (`SkillMath`, Unity-free)

```
steps    = clamp(level, 1, maxLevel) - 1
cooldown = max(0.1, base × (1 - reductionPerLevel × steps))   // reduction capped at 75% by the asset
duration = base × (1 + bonusPerLevel × steps)
value    = base + perLevel × steps                            // IntValue rounds away from zero
```

Level 3 never compounds on level 2.

### SkillData (ScriptableObject, `Roguelike/Skill Data`)

Fields: `skillName`, `description`, `icon`, `type`, `maxLevel` (≥1),
`baseCooldown` + `cooldownReductionPerLevel` (0..0.75), `baseDuration` +
`durationBonusPerLevel` (0..1), `baseValue` + `valuePerLevel`.

Convenience: `ClampLevel`, `GetCooldown(level)`, `GetDuration(level)`, `GetValue(level)`,
`GetIntValue(level)` — all pure `SkillMath` calls.

**Value meaning by type:** Dash = distance · Bubble Shield = hits covered · Multi Shot =
bullets per shot.

### SkillLibrary (static)

Single source of truth for `SkillData`:

1. Scans `Resources.LoadAll<SkillData>("Skills")` once (assets authored by the
   installer live in `Assets/Resources/Skills/`).
2. Falls back to in-memory instances from `SkillDefinition` when assets are missing.

Also `Resolve(UpgradeData)` (skill reference or legacy `abilityID` string, tolerant of
spaces/underscores/case) and `CreateDefault(SkillType)`. `ContentVersion = 2`, stamped
into scenes by the installer. Cache clears on `SubsystemRegistration`.

### SkillSlotController (on the player)

Three slots, each a `SkillSlotState { Skill, Level, CooldownRemaining, ActiveRemaining }`
with `IsEmpty / IsReady / IsActive`.

- **Keybinds** — `slotBindings` defaults to `Digit1/2/3`. Each `SkillBinding` is a keyboard
  key, a mouse button (right, middle, back, forward — left click stays reserved for
  shooting) or a wheel direction (up / down). `SetSlotBinding(index, binding)` rebinds;
  if the binding is already used, the two slots **swap** bindings, keeping them unique.
  `IndexOfBinding`, `GetSlotBinding` support the UI; `SkillBinding.WasPressedThisFrame()`
  reads the matching keyboard/mouse input.
- **Activation** — `TryActivate(index)` when ready: starts the cooldown, then by type:
  - *Dash* → `movement.Dash(input.Move, distance, duration)` (aim direction when still).
  - *Bubble Shield* → `stats.SetShieldCharges(value)`, runs the duration timer, shows a
    bubble sprite child using `Resources/UI/ShieldBubble.png` (tinted by `shieldColor`,
    scaled by `shieldScale`, sorting order 175; a plain white square is the fallback if
    the sprite is missing). A blocked hit consumes one charge; at 0 charges the effect
    ends early (via `PlayerStats.OnShieldBlocked`).
  - *Multi Shot* → `stats.SetMultiShotCount(value)`, runs the duration timer.
- **Timers** tick in `Update` and freeze with `Time.timeScale = 0`. `EndEffect` cleans up
  shields/multishot when the active timer expires or the slot is cleared.
- **Management** — `AssignSkill` (level 1, replacing the slot and removing the skill from
  any other slot), `UpgradeSkill` (+1, clamped), `ClearSlot`, `FindSlot`, `IsOwned`,
  `GetLevel`, `CanUpgrade`.
- **HUD** — the scene's `SkillBar` object carries `SkillBarUI`, which binds to the player's
  `SkillSlotController`. The controller may be added later by `StageUpgradeUI`, so the bar
  retries the lookup every 0.25 s until it finds it.

### Skill UI

- **`SkillBarUI`** - card-style HUD bar authored in the level scenes (`SkillBar` under `HUD`):
  three 160×220 cards (`Slot_1..3`, 174 px apart, anchored at y=80). The card look lives in
  `Assets/Prefabs/UI/SkillCard.prefab`, and `SkillBarUI` spawns three instances under
  `SkillBar` (the **Create Skill Card Prefab** menu can bake them in for an in-editor
  preview), so restyling that one prefab updates every card. `Awake` binds the `Icon`,
  `Glyph`, `Cooldown`, `Key`, `Name`, `Status`, `Panel`,
  `Badge` and `CrossA`/`CrossB` children by name (the prefab nests them, e.g. `Icon` under
  `Panel`) and hides `KeyBacking`. Slots that predate the prefab (no `Panel` child) still get the
  card skin built at runtime from the card colour fields, and a missing slot is spawned from
  `cardPrefab` when it is assigned. The card is a dark frame, a top header tab with the skill
  name, a beige panel with the icon (or initial-letter glyph when `SkillData.icon` is empty) and
  `Level n`, plus a bottom keybind badge (`1`, `RMB`, `W↑`, …) hidden on empty slots. All icon
  art lives in `Assets/Resources/UI/Skills/`: actives use `Skill_Shield`,
  `Skill_Multishot`, `Skill_Dash`; stats use `Stat_MaxHealth`, `Stat_MoveSpeed`,
  `Stat_AttackDamage`, `Stat_CritDamage`, `Stat_CritRate`, `Stat_BulletSize` and
  `Stat_BulletSpeed` (Attack Damage/Crit Damage and Bullet Size/Crit Rate share the
  starburst and slash art). The draft card and the HUD both draw their icon from the
  `UpgradeData` asset (`UpgradeLibrary.GetSkillIcon` maps a `SkillData` to its Active
  card), so one icon per skill covers both views; `SkillData.icon` is only the fallback
  when no card exists. The skill assets live in `Assets/Resources/Skills/` and the
  card assets in `Assets/Resources/Upgrades/`, which is what the two libraries load.
  Empty slots show a dark
  panel and a cross. A vertical shade drains over the panel during cooldown; active skills
  tint the panel and read `ACTIVE x.x s` on the level line.
- **Keybinds** — rebound from the pause/options panel (`OptionsUI` builds a **SKILL
  KEYBINDS** column at runtime: slot name + binding button). Click a binding button, then
  press a key, mouse button or wheel direction; `Esc` cancels while pause input is locked.
  Duplicate bindings swap slots.
- **`SkillSlotPickerUI`** — full-screen modal. *Equip mode* (a new skill is waiting):
  click a slot to assign. *Keybind mode*: click a slot or its binding button, then press the
  new key, mouse button or wheel direction (`Esc` cancels the listen, or closes the menu).
  Pauses the game and locks pause input like the draft screen. The layout is authored in
  `Assets/Prefabs/UI/SkillSlotPicker.prefab` (an inactive instance is nested in
  `UpgradePanel.prefab`; **Tools > Roguelike Kit > Create Skill Slot Picker Prefab** places
  one under any `Level_*` Canvas that lacks it): `Title`, `Subtitle`, `PendingIcon` (the
  chosen skill's art in equip mode), `Slot_1..3` (skill icon from
  `UpgradeLibrary.GetSkillIcon`, name + level), `Key_1..3`, `Hint` and `Back`. The script
  binds those children
  by name; only when they are missing does it build the same panel through `SkillUIUtility`
  (canvas, buttons, texts, event system, white sprite, `KeyLabel` / `BindingLabel` formatting
  like `Digit1 → "1"`).
