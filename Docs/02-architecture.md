# 02 — Architecture

## Design pillars

1. **Persistent bootstrap** — pressing Play on *any* scene works. A static initializer
   spawns the manager prefab before the first scene loads.
2. **Singleton managers** — one `GameManager`, `SceneLoader`, `AudioManager` and
   `OptionsManager`, living on a `DontDestroyOnLoad` prefab. Duplicates self-destruct.
3. **Static C# events** — systems communicate through events, never through direct
   references across scenes. Subscribers always unsubscribe in `OnDisable`.
4. **Scene-local everything else** — players, enemies, UI and stage logic live in the
   scene and find what they need at runtime (`FindAnyObjectByType`, events).
5. **Additive math** — stats and skill levels always scale on the *base* value, never
   compounding. The math lives in Unity-free classes (`StatBlock`, `SkillMath`) so it can
   be unit-tested outside the editor.
6. **Runtime self-healing** — if the editor installers never ran, missing skill slots,
   keybind rows, skill assets and the upgrade pool are all created at runtime.
   The game is always playable.

## Boot sequence

```
Editor Play / Player start
│
├─ RuntimeInitializeOnLoadMethod(SubsystemRegistration)
│    Every manager clears its static events and cached singleton instance.
│    (Required because Enter Play Mode Options runs without a Domain Reload.)
│
├─ RuntimeInitializeOnLoadMethod(BeforeSceneLoad) — JamBootstrapper.Execute()
│    if GameManager.Instance == null:
│        Instantiate Resources/[SYSTEMS].prefab
│        DontDestroyOnLoad(instance)
│
└─ First scene loads
     ├─ MainMenu: nothing to do — GameManager starts in GameState.MainMenu.
     └─ Level_00 / Level_01: LevelBootstrap.Awake() sees CurrentState == MainMenu
         and promotes the session to GameState.Playing (direct-Play support).
```

## The [SYSTEMS] prefab

`Assets/Resources/[SYSTEMS].prefab` — the only asset that **must** stay in `Resources`,
because `JamBootstrapper` loads it by name (`[SYSTEMS]`). It hosts:

| Component | Role |
| --- | --- |
| `GameManager` | Game-flow state machine, score, global pause, scene flow |
| `SceneLoader` | Async scene loads behind an unscaled screen fade (fade canvas is a child) |
| `AudioManager` | Library-driven SFX pool + crossfading music sources, routed to mixer groups |
| `OptionsManager` | PlayerPrefs-backed volumes/mutes/fullscreen, applied to the AudioMixer in dB |

## Run state across levels

Every level is its own scene, so the player object and its `PlayerStats` / skill slots are
rebuilt on load. `RunState` (static) carries the run: additive stat bonuses, the three
skill slots (skill, level, keybinds), and the current health captured when the player
enters a `GoalZone`. `PlayerStats.Awake` and `SkillSlotController.Awake` restore it; every
upgrade/assign/rebind captures the build; `GameManager.StartNewGame` clears it and
`SubsystemRegistration` clears it between Play sessions. Shield charges and Multi Shot
timers are intentionally per-level.

## Singleton pattern with domain-reload recovery

`Singleton<T>` caches the instance in a static field. Two details make it robust for
jam-scale iteration:

- **Recovery** — the `Instance` getter re-finds a live manager with
  `FindAnyObjectByType<T>()` when the cache was cleared (e.g. a script reload during
  Play Mode), instead of returning null while the object still exists.
- **Reset hooks** — every manager registers
  `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` to clear static state, so
  *Enter Play Mode Options > no Domain Reload* cannot leak destroyed subscribers or stale
  instances into the next run.
- **Duplicate safety** — a second copy found in `Awake` destroys itself, so a manager
  accidentally left in a scene is harmless.

## State machine & time-scale ownership

`GameState` = `MainMenu | Playing | Paused | GameOver | Victory`.

`GameManager.SetState` is the only state entry point. It sets
`Time.timeScale = 0` while `Paused` (and back to 1 otherwise), then broadcasts
`GameManager.OnStateChanged`.

Time scale has **multiple owners**, coordinated through one lock:

- `GameManager` owns pause (`Esc` / HUD button).
- `StageUpgradeUI` and `SkillSlotPickerUI` pause the game for modal screens
  (`Time.timeScale = 0`, restoring the previous scale on close).
- While any modal is open it calls `GameManager.SetPauseInputEnabled(false)` so `Esc`
  cannot stack the pause menu on top of it.
- `SceneLoader` forces `Time.timeScale = 1` before every load so a paused game can never
  stay frozen across scenes. `GameFlowUI` button handlers do the same defensively.

## Event flow

```
Projectile ──► IDamageable.TakeDamage ──┬─► TrainingDummy.Damaged ─────► EnemyHealthBarUI
                                       ├─► EnemyBase.HealthChanged ───► EnemyHealthBarUI
                                       └─► FloatingDamageTextSystem.Spawn

TrainingDummy.Killed / EnemyBase.Died ──► EnemyHealthBarUI.HideImmediately
TrainingDummy.Killed / EnemyBase.Died ──► KillEvents.EnemyKilled(position) ──► PlayerStats
                                                              └─► HealthPickup (absorbed on touch)
TrainingDummy.Killed / EnemyBase.Died ──► StageController ──► StageUpgradeUI.OpenUpgradeScreen()
                                                              └─ card picked ──► GoalZone activates
GoalZone ──► GameManager.LoadLevel(nextSceneName)  (empty = TriggerVictory)

PlayerStats.OnPlayerDied ──► GameManager.TriggerGameOver()

GameManager.SetState ──► GameManager.OnStateChanged ──┬─► SceneUIManager (panels)
                                                      └─► your gameplay systems
GameManager.AddScore ──► GameManager.OnScoreChanged ──► SceneUIManager (score text)

PlayerStats.OnHealthChanged ──► PlayerStatsUI
PlayerChargeShooter.OnChargeProgress ──► ChargeBarUI
PlayerStats.OnShieldBlocked ──► SkillSlotController (ends Bubble Shield early)
```

Subscription convention — **always** pair enable/disable:

```csharp
private void OnEnable()  => GameManager.OnStateChanged += HandleState;
private void OnDisable() => GameManager.OnStateChanged -= HandleState;
```

## Input architecture

The project uses the **new Input System**, but gameplay code reads devices directly
(`Keyboard.current`, `Mouse.current`, `Gamepad.current`) instead of going through an
Input Actions asset. That keeps the kit functional before any actions are configured.
`PlayerInputReader` is marked `[DefaultExecutionOrder(-100)]` so input is sampled before
movement, shooting and skills consume it in the same frame.

`GameManager` reads `Escape` directly for the same reason. Rebinding support exists only
for the three skill keys, and is handled by `SkillSlotController` + `SkillSlotPickerUI`.

## Scene loading & queued transitions

`SceneLoader.LoadScene` runs: fade out (unscaled time) → `LoadSceneAsync` → optional
black hold → fade in. If a load is requested **during** an active transition, the latest
request is queued in `pendingSceneName` and started when the current transition
completes — loads are never silently dropped (this was a real bug found by the pause
flow test).

## Folder layering

Runtime code is layered by responsibility under `Assets/Scripts`. Dependencies point
inward: UI → gameplay → core; core never references UI or demo code.

| Layer | Folder | May reference |
| --- | --- | --- |
| Core | `Scripts/Core` | Unity only |
| Data/math | `Scripts/Stats`, `Scripts/Combat`, `Scripts/Upgrades`, `Scripts/Skills` | Core (manager access at runtime) |
| Gameplay | `Scripts/Player`, `Scripts/Demo` | Core, Stats, Combat, Skills, Upgrades |
| Presentation | `Scripts/UI` | Everything above |
| Editor | `Assets/Editor` | Everything + UnityEditor |
