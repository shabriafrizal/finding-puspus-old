# 07 — UI Systems

All UI code lives in `Assets/Scripts/UI`. Scene UI sits on the `UI Canvas` in each scene;
persistent fade UI is a child of `[SYSTEMS]`; the skill HUD is authored in the HUD prefab
(or the scene before extraction), while skill menus and floating damage text are created at
runtime when missing.

## UI prefabs (level scenes)

Run **Tools > Roguelike Kit > Extract UI Prefabs** once to turn the four Canvas children
into prefab assets under `Assets/Prefabs/UI/` and replace them with prefab instances in both
levels. Each button-bearing panel carries its own `GameFlowUI`, so button targets stay inside
the prefab. After that, editing a prefab updates every level; `SceneUIManager` and
`StageUpgradeUI` on the Canvas keep references to the instances.

## Canvas organization (level scenes)

```text
UI Canvas                     screen-space UI only
├── UI Systems                SceneUIManager / StageUpgradeUI (GameFlowUI lives on the panels)
├── HUD                       prefab instance — health, score, Pause button, SkillBar
├── PausePanel                prefab instance — resume / restart / menu / options sliders
├── GameOverPanel             prefab instance — retry / main menu
└── UpgradePanel              prefab instance — 3-card draft (3 × UpgradeCardUI)
```

Gameplay managers never live on the Canvas. **Tools > Organize Level Scene** restores
this layout if the Hierarchy gets messy.

## Screen & panel controllers

### SceneUIManager

Subscribes to `GameManager.OnStateChanged` / `OnScoreChanged` and toggles the four
panels (`hudPanel`, `pausePanel`, `gameOverPanel`, `victoryPanel`) plus the score text
(`scoreFormat`, default `"Score: {0}"`). Re-syncs in `Start` from the current
state/score, so mid-session scene loads render correctly.

### GameFlowUI

Reusable button handlers — drop on the Canvas and wire `OnClick` in the Inspector, no
per-menu scripts:

| Handler | Behavior |
| --- | --- |
| `StartNewGame()` | `GameManager.StartNewGame(firstLevelSceneName)` (default `Level_01`) |
| `RestartLevel()` | Resets time scale; restart via GameManager → SceneLoader → SceneManager fallback |
| `ResumeGame()` / `PauseGame()` | Pause state in/out |
| `LoadMainMenu()` | Resets time scale; loads `mainMenuSceneName` (default `MainMenu`) |
| `LoadScene(string)` | Sets `Playing`, loads via SceneLoader |
| `QuitGame()` | Saves PlayerPrefs; stops Play Mode in the editor, `Application.Quit` in builds |

### OptionsUI

Binds three sliders + fullscreen toggle to `OptionsManager`. Refreshes from saved values
in `OnEnable` (`SetValueWithoutNotify`), applies-and-stores on every change, removes
listeners in `OnDisable`. Optional `panelRoot` with `Show()` / `Hide()` / `TogglePanel()`.

Also builds the **skill keybind** column at runtime (right side of the panel, or under the
optional `keybindContainer`): one row per slot with the skill name/level and a binding button.
Clicking a binding listens for the next key, mouse button or wheel direction; `Esc` cancels,
and `GameManager.PauseInputEnabled` is locked while listening. The section hides itself when
no `SkillSlotController` exists.

## HUD elements

### PlayerStatsUI / PlayerHealthUI

Health text + fill bar. `PlayerStatsUI` listens to one `PlayerStats` instance
(`OnHealthChanged`, format `"HP: {0:0}/{1:0}"`); `PlayerHealthUI` listens to the legacy
`PlayerHealth` static events (format `"HP: {0}/{1}"`).

### ChargeBarUI

Mounted on the player prefab's world-space `Canvas` (`ChargingBar`), so the bar floats with
the player; the HUD copy is deactivated. Listens to `PlayerChargeShooter.OnChargeProgress`:
fill amount = progress (min 0.02 while charging, 0 when idle) in the image's own (white)
color. Starts hidden, fades in while charging and fades back out over 0.35 s on release
(a `CanvasGroup` is added at runtime when missing).

### StatsDebugUI

One-line readout proving upgrades apply immediately:
`DMG x SPD x BULLET x CRIT c%/d% MAX HP x` — refreshes on `PlayerStats.OnStatsUpdated`.

### UpgradeCardUI

One card in the draft. `Setup(UpgradeData, categoryLabel, description, onSelected)`
fills title/category/description/icon and rebinds the button (listeners cleared first)
to report the picked data.

## Skill UI

`SkillBarUI`, `SkillSlotPickerUI` and `SkillUIUtility` are documented with the skill
system in [06 — Upgrades & Skills](06-upgrades-and-skills.md#skill-ui). Key point for UI
architecture: the skill bar is a scene object under `HUD` that binds its children in
`Awake`, while `SkillSlotPickerUI` is built **at runtime** (`EnsureFor`) on a screen-space
canvas found or created by `SkillUIUtility.GetOrCreateCanvas()` (which also guarantees an
`EventSystem` with `InputSystemUIInputModule`), so menus work on scenes the editor
installer never touched. Canvas choice prefers the overlay that owns `HUD`, else the
lowest `sortingOrder`, so the persistent `[SYSTEMS]` fade canvas (sorting 1000) is never
used — anything parented there would inherit its fade-to-zero `CanvasGroup`.

## World-space UI

- **FloatingDamageTextSystem / FloatingDamageText** — damage numbers, own world-space
  canvas (sorting 100). See [05 — Combat & Enemies](05-combat-and-enemies.md#floating-damage-text-assetsscriptsui).
- **EnemyHealthBarUI** — world-space bars for every `EnemyBase` and `TrainingDummy`
  (sorting 10). See
  [05 — Combat & Enemies](05-combat-and-enemies.md#enemy-health-bars-assetsscriptsuienemyhealthbaruics).

## UI conventions

- Panels toggle via `SetActive`; managers that *drive* panels live on a `UI Systems`
  object so they stay active while panels hide.
- Everything event-driven: subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Text is TextMeshPro; runtime-created UI uses `TMP_Settings.defaultFontAsset`.
- Modal screens (`StageUpgradeUI`, `SkillSlotPickerUI`) own `Time.timeScale` and lock
  `GameManager.PauseInputEnabled` while open.
