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
├── PausePanel                prefab instance — resume / options / restart confirm / menu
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
| `StartNewGame()` | `GameManager.StartNewGame(firstLevelSceneName)` (default `Level_00`) |
| `RestartLevel()` | Resets time scale; restart via GameManager → SceneLoader → SceneManager fallback |
| `RestartRun()` | Resets time scale; starts a fresh run from `restartSceneName` (default `Level_00`) via `GameManager.StartNewGame` |
| `ResumeGame()` / `PauseGame()` | Pause state in/out |
| `LoadMainMenu()` | Resets time scale; loads `mainMenuSceneName` (default `MainMenu`) |
| `LoadScene(string)` | Sets `Playing`, loads via SceneLoader |
| `QuitGame()` | Saves PlayerPrefs; stops Play Mode in the editor, `Application.Quit` in builds |

### OptionsUI

Binds three sliders, three optional mute toggles (`masterMuteToggle`, `bgmMuteToggle`,
`sfxMuteToggle`) and the fullscreen toggle to `OptionsManager`. Refreshes from saved values
in `OnEnable` (`SetValueWithoutNotify`), applies-and-stores on every change, removes
listeners in `OnDisable`. Optional `panelRoot` with `Show()` / `Hide()` / `TogglePanel()`.

The **skill keybind** section is authored in `Assets/Prefabs/UI/PausePanel.prefab`: three
`Slot_n` labels and three `Key_n` buttons under `OptionsPanel/SkillKeybinds`, bound in
`OnEnable` via the `keybindContainer` reference. Scenes without those children (or without
the prefab) still get the runtime-built column. Clicking a binding listens for the next
key, mouse button or wheel direction; `Esc` cancels, and `GameManager.PauseInputEnabled`
is locked while listening. The section hides itself when no `SkillSlotController` exists.

### PauseMenuUI

Lives on the `PausePanel` root and owns the pause sub-screens: `OnEnable` hides the
options page and the restart confirmation (so reopening pause always starts clean).
`ShowRestartConfirm()` / `CancelRestart()` drive the authored confirm dialog; its
**Restart** button calls `GameFlowUI.RestartRun()`.

### BossEncounter (final level)

`Assets/Scripts/Demo/BossEncounter.cs` drives the final fight in `Level_10` and loads its
three screens from authored prefabs under `Assets/Resources/Boss/`, instantiated on the HUD
canvas. Edit those prefabs in Prefab Mode to change wording, layout, fonts or colours:

- `BossIntro.prefab` — **intro cutscene**. The player's movement/shooter/skills are disabled
  (the clock keeps running so Cinemachine can move), the aim-camera target is parked on the
  boss and the CM lens zooms from the normal ortho size to `closeUpOrthographicSize` (3.2)
  over 1 s. The prefab supplies the black letterbox bars, the 50% shade and the `BOSS` /
  `THE WARDEN` / `GUARDIAN OF PUSPUS` title (`BossLabel` / `BossName` / `BossTitle`); the
  script fades its root `CanvasGroup` in, holds 1.6 s and fades out. The camera then pulls
  back to the player over 0.8 s and controls are restored.
- `BossHealthBar.prefab` — **boss HUD bar**, pinned to the top centre (1000×64) with the boss
  name (`BossNameLabel`), a red `Fill` image and `current / max` text (`BossHealthValue`).
  The script resolves `Fill` and `BossHealthValue` by name and drives them from
  `EnemyBase.HealthChanged`. It is hidden when the victory screen appears and exists only
  because `BossEncounter` runs in `Level_10`.
- `BossVictory.prefab` — **victory screen**. On the boss `Died` event the script freezes
  time, calls `GameManager.TriggerVictory()`, then fills `StatsBody` (run stats from
  `PlayerStats`), `SkillsBody` (the three skill slots with bound keys and levels) and
  `Score` (score/time). The prefab's **MAIN MENU** button carries its own `GameFlowUI`
  (`LoadMainMenu`) and returns to `MainMenu`.

The intro and victory prefabs are instantiated as last-sibling children of the canvas
returned by `SkillUIUtility.GetOrCreateCanvas()`; the intro uses unscaled-time coroutines
and the victory screen owns `Time.timeScale = 0`, like the other modal screens. If a prefab
is missing, `BossEncounter` logs an error and skips that screen instead of throwing.

## HUD elements

### PlayerStatsUI / PlayerHealthUI

Health text + fill bar. `PlayerStatsUI` listens to one `PlayerStats` instance
(`OnHealthChanged`, format `"HP: {0:0}/{1:0}"`); `PlayerHealthUI` listens to the legacy
`PlayerHealth` static events (format `"HP: {0}/{1}"`).

### ChargeBarUI

Mounted on the player prefab's world-space `Canvas` (`ChargingBar`), so the bar floats with
the player; the HUD copy is deactivated. The canvas sorts at 900, above every
`SpriteRenderer` (character band tops out at 164; sprites use at most 191). Listens to `PlayerChargeShooter.OnChargeProgress`:
fill amount = progress (min 0.02 while charging, 0 when idle) in the image's own (white)
color. Starts hidden, fades in while charging and fades back out over 0.35 s on release
(a `CanvasGroup` is added at runtime when missing).

### ReloadBarUI

Mounted on the player prefab's world-space `Canvas` (`ReloadingBar`), directly under the
charge bar. Polls `PlayerChargeShooter.IsReloading` / `ReloadProgress` each frame (reload
has no event): fill amount = progress (min 0.02 while reloading, 0 when ready) in the
image's own (white) color. Starts hidden, fades in for the reload and back out over 0.35 s
when the magazine refills (a `CanvasGroup` is added at runtime when missing).

### StatsDebugUI

Two-column readout proving every upgrade applies immediately. The authored HUD
`StatsPanel` is a rounded dark plate under the health bar with `StatsLabels`
(`DMG`, `SPD`, `BULLET`, `SIZE`, `CRIT`, `MAX HP`) on the left and `StatsText`
values on the right. Values refresh on `PlayerStats.OnStatsUpdated` and once in
`Start`, because `PlayerStats.Awake` applies the carried run bonuses and may
run after this HUD's `OnEnable` on a freshly loaded level.

### UpgradeCardUI

One card in the draft. `Setup(UpgradeData, categoryLabel, description, onSelected)`
fills title/category/description/icon and rebinds the button (listeners cleared first)
to report the picked data.

## Skill UI

`SkillBarUI`, `SkillSlotPickerUI` and `SkillUIUtility` are documented with the skill
system in [06 — Upgrades & Skills](06-upgrades-and-skills.md#skill-ui). Key point for UI
architecture: all are prefab-authored — the skill bar is `SkillBar` under `HUD` with three
instances of `Assets/Prefabs/UI/SkillCard.prefab` (created by **Tools > Roguelike Kit >
Create Skill Card Prefab**), the equip/keybind menu is
`Assets/Prefabs/UI/SkillSlotPicker.prefab`, instanced inactive inside `UpgradePanel.prefab`
(so every level that shows the draft screen has the menu); **Tools > Roguelike Kit > Create
Skill Slot Picker Prefab** can also place it under a `Level_*` Canvas — and they bind their
children by name in `Awake`. Only when that hierarchy is
missing does `SkillSlotPickerUI.EnsureFor` build the menu on a screen-space canvas found or
created by `SkillUIUtility.GetOrCreateCanvas()` (which also guarantees an `EventSystem` with
`InputSystemUIInputModule`), so menus work on scenes the editor installer never touched.
Canvas choice prefers the overlay that owns `HUD`, else the
lowest `sortingOrder`, so the persistent `[SYSTEMS]` fade canvas (sorting 1000) is never
used — anything parented there would inherit its fade-to-zero `CanvasGroup`.

## World-space UI

- **FloatingDamageTextSystem / FloatingDamageText** — damage numbers, own world-space
  canvas (sorting 300). See [05 — Combat & Enemies](05-combat-and-enemies.md#floating-damage-text-assetsscriptsui).
- **EnemyHealthBarUI** — world-space bars for every `EnemyBase` and `TrainingDummy`
  (sorting 200). See
  [05 — Combat & Enemies](05-combat-and-enemies.md#enemy-health-bars-assetsscriptsuienemyhealthbaruics).
- **SpriteYSorter** — Y-based order for world sprites (player body/gun, enemies, training
  dummies). `CharacterBaseOrder` 100 with 8 orders per world unit gives the 36..164 band at
  the arena's Y range, so characters overlap by height instead of a fixed order. The
  player's gun sorts one order above the body. See
  [09 — API reference](09-api-reference.md) and [12 — Enemy AI](12-enemy-ai.md).

## Button juice (UIButtonJuice)

Every `UnityEngine.UI.Button` gets a squeeze-and-stretch spring at runtime — no per-scene
wiring: `UIButtonJuice` scans the loaded scenes after the first scene load and on every
`SceneManager.sceneLoaded` (inactive panels included), and `SkillUIUtility.CreateButton`
attaches it to buttons built at runtime. Hovering stretches the button wider, holding it
down squashes it, and the spring overshoots on release. It reads `Time.unscaledDeltaTime`,
so the pause, options and upgrade menus animate while `timeScale == 0`, and it resets to
its authored scale in `OnDisable` so hidden panels never keep a distorted button.

## UI conventions

- Panels toggle via `SetActive`; managers that *drive* panels live on a `UI Systems`
  object so they stay active while panels hide.
- Everything event-driven: subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Text is TextMeshPro; runtime-created UI uses `TMP_Settings.defaultFontAsset`,
  which points at `Assets/Font/MochiyPopPOne-Regular.asset` (the project default font).
- Modal screens (`StageUpgradeUI`, `SkillSlotPickerUI`, `BossEncounter`'s intro/victory)
  own `Time.timeScale` and lock `GameManager.PauseInputEnabled` while open.
