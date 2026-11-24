# 03 — Core Systems

All core systems live in `Assets/Scripts/Core` and (except `GameState` and the
bootstrapper) on the persistent `Resources/[SYSTEMS].prefab`. Every manager inherits
`Singleton<T>` and clears static state on `SubsystemRegistration`.

---

## GameState

`Assets/Scripts/Core/GameState.cs` — tiny enum shared by every system:

```csharp
public enum GameState { MainMenu, Playing, Paused, GameOver, Victory }
```

---

## Singleton&lt;T&gt;

`Assets/Scripts/Core/Singleton.cs` — abstract base for the persistent managers.

| Member | Description |
| --- | --- |
| `static T Instance { get; }` | Cached accessor; re-finds a live instance via `FindAnyObjectByType<T>()` if the cache was cleared |
| `static bool Exists { get; }` | `Instance != null` |
| `protected static void ResetInstance()` | Clears the static reference (called from each manager's `SubsystemRegistration` hook) |
| `protected virtual void Awake()` | Registers the instance; destroys duplicate `gameObject`s |
| `protected virtual void OnDestroy()` | Clears the reference if this instance held it |

---

## GameManager

`Assets/Scripts/Core/GameManager.cs` — owns game-flow state, score and global pause.

**Static events**

| Event | Payload | Raised when |
| --- | --- | --- |
| `OnStateChanged` | `Action<GameState>` | `SetState` transitions to a new state |
| `OnScoreChanged` | `Action<int>` | Score changes (`AddScore`, `ResetScore`) |

**Properties**

| Property | Notes |
| --- | --- |
| `CurrentState` | Starts at `MainMenu` |
| `Score` | Read-only total |
| `PauseInputEnabled` | `false` while a modal (upgrade draft, equip/keybind menu) or a keybind listen owns time scale; `Esc` is ignored then |

**Methods**

| Method | Behavior |
| --- | --- |
| `SetState(GameState)` | Sets state, applies `Time.timeScale` (0 while `Paused`), broadcasts `OnStateChanged` |
| `TogglePause()` / `Pause()` / `Resume()` | Playing ↔ Paused transitions only |
| `SetPauseInputEnabled(bool)` | Modal screens use this to lock `Esc` |
| `StartNewGame(string firstLevelSceneName)` | Resets `RunState`, resets score, sets `Playing`, loads the level |
| `GoToMainMenu(string mainMenuSceneName)` | Sets `MainMenu`, loads the menu |
| `LoadLevel(string sceneName)` | Sets `Playing`, then loads the next level via `SceneLoader` (falls back to `SceneManager`) |
| `RestartCurrentLevel()` | Sets `Playing`, reloads via `SceneLoader` (falls back to `SceneManager`) |
| `AddScore(int)` / `ResetScore()` | Score mutation + event |
| `TriggerGameOver()` / `TriggerVictory()` | Idempotent terminal states |

**Details**

- `Esc` toggles pause in `Update`, gated by `allowEscapeToggle` (serialized, default true)
  and `PauseInputEnabled`. Read directly from `Keyboard.current` so it works before any
  Input Actions are configured.
- Scene loads delegate to `SceneLoader.Instance` when present, else `SceneManager`.

---

## SceneLoader

`Assets/Scripts/Core/SceneLoader.cs` — async scene loading behind an unscaled fade.
The fade canvas is a child of `[SYSTEMS]` and draws above scene UI.

| Member | Description |
| --- | --- |
| `bool IsTransitioning { get; }` | True during fade-out → load → fade-in |
| `LoadScene(string)` | Fades out, loads async, holds black, fades in. If a transition is active, **queues** the latest scene name and runs it after |
| `ReloadCurrentScene()` | Reloads the active scene by name |

**Serialized tuning:** `fadeCanvasGroup`, `fadeDuration` (0.35 s), `holdBlackDuration`
(0.1 s), `fadeInOnStart` (true).

**Details**

- Fades run on `Time.unscaledDeltaTime` — they work while paused.
- `Time.timeScale` is forced to 1 at the start of every transition.
- The fade canvas blocks raycasts only while opaque (`SetFadeBlocking`).
- A failed load (bad scene name) logs an error, fades back in and completes cleanly.

---

## AudioManager

`Assets/Scripts/Core/AudioManager.cs` — persistent singleton. Music runs on two crossfading
`AudioSource`s; SFX use a pooled set of `AudioSource`s so combat sounds overlap.

Sounds are resolved by name from `AudioLibrarySO` (`Assets/Audio/AudioLibrary.asset`), which
caches every entry in a dictionary on first use.

| Method | Description |
| --- | --- |
| `PlaySFX(string soundName)` | Plays a 2D one-shot from the library |
| `PlaySFX(string, Vector3 worldPosition)` | Plays at a world position with 3D falloff |
| `PlaySFX(string, bool loop)` / `PlaySFX(string, Vector3, bool loop)` | Overrides the entry's loop flag |
| `PlaySFX(AudioClip, volume = 1, pitchVariance = 0.08)` | Legacy direct-clip one-shot |
| `PlaySFX(AudioClip[], volume, pitchVariance)` | Legacy random clip from an array |
| `PlayMusic(string musicName, float fadeDuration = 0.5f)` | Crossfades to a library track; no-op if it is already playing |
| `StopMusic(float fadeDuration = 0.25f)` | Fades the current music out |
| `StopSFX(string soundName)` | Stops every pooled SFX playing under that name |
| `PlayBGM(AudioClip, loop = true, restartIfSame = false)` / `StopBGM()` | Legacy clip-based music calls |
| `SetFallbackVolumes(master, bgm, sfx)` | Direct source volumes — only used when no mixer is assigned |

**Details**

- `AudioManager` is a `Singleton` with `DontDestroyOnLoad`; duplicate instances destroy themselves.
- Missing libraries, unknown names and entries without a clip log one `Debug.LogWarning` per
  name and return without throwing.
- `AudioNames` (`Assets/Scripts/Core/AudioNames.cs`) holds constants for every template entry.
- Pool size (`sfxPoolSize = 8`), 3D distances (`sfxMinDistance = 2`, `sfxMaxDistance = 25`)
  and the optional `mixer` are serialized.
- Mixer groups are resolved **by name at runtime** (`"BGM"`, `"SFX"`, falling back to
  `"Master/BGM"` etc.), so the prefab survives the mixer asset being recreated.
- Music fades use unscaled time, so they keep running while paused.
- Scene music is automatic: on every scene load (and once at startup) `AudioManager` plays
  `Music_Lobby` in `MainMenu`, `Music_Arena_Training` in `Level_00`, `Music_Arena_Stage1`–`9` in
  `Level_01`–`09` and `Music_BossStage` in `Level_10`. Scenes with no entry keep the current track.
- The library groups entries into Player / Melee / Ranged / Tank / Boss / Music lists in the
  Inspector; use its context menu **Populate Missing Default Entries** (or `Reset`) to restore
  the 33 template names without touching assigned clips.

**Setup**

1. Run **Tools > Jam Starter Kit > Setup Project**, or create the asset with
   **Assets > Create > Finding Puspus > Audio Library**.
2. Open `Assets/Audio/AudioLibrary.asset` and drag clips onto the matching entries, or run
   **Tools > Jam Starter Kit > Import Audio From Folder** to fill entries from a folder by file name.
   Each entry has its own volume (0..1), pitch variation and loop flag.
3. The setup assigns the asset to `AudioManager.library` on `Resources/[SYSTEMS].prefab`; if you
   build the manager by hand, assign it in the Inspector.
4. Play sounds/music from any script:
   `AudioManager.Instance.PlaySFX(AudioNames.Player_Attack);`
   `AudioManager.Instance.PlayMusic(AudioNames.Music_Lobby);`
5. Optional UI: add three `Toggle`s to the pause panel and assign them to `OptionsUI`
   (`masterMuteToggle`, `bgmMuteToggle`, `sfxMuteToggle`). The three volume sliders already bind
   to `OptionsManager` and persist in `PlayerPrefs`.

---

## OptionsManager

`Assets/Scripts/Core/OptionsManager.cs` — persists settings in `PlayerPrefs` and applies
them to an `AudioMixer` (with an `AudioManager` fallback).

**PlayerPrefs keys:** `MasterVol`, `BGMVol`, `SFXVol`, `MasterMuted`, `BGMMuted`,
`SFXMuted`, `Fullscreen`.
**Constants:** `DefaultVolume = 0.8f`, `MinVolume = 0f`.

| Member | Description |
| --- | --- |
| `MasterVolume` / `BgmVolume` / `SfxVolume` / `IsFullscreen` | Current values (0..1 linear) |
| `IsMasterMuted` / `IsBgmMuted` / `IsSfxMuted` | Saved mute flags |
| `SetMasterVolume(float)` / `SetBgmVolume(float)` / `SetSfxVolume(float)` | Store + apply a 0..1 slider value |
| `SetMasterMuted(bool)` / `SetBgmMuted(bool)` / `SetSfxMuted(bool)` | Store + apply a mute flag |
| `SetFullscreen(bool)` | Applies `Screen.fullScreen` and stores it |
| `ResetToDefaults()` | 0.8 volumes, every mute off, fullscreen on |
| `ApplyVolumes()` | Re-applies saved values (also called by `AudioManager.Start`) |
| `static ToDecibels(float)` | Converts 0..1 linear to the −80..0 dB mixer range (`Log10(v) * 20`) |

Volumes and mutes are applied immediately on every setter and in `Start`: mixer groups get
`-80 dB` when muted, otherwise the converted slider value. Without a mixer,
`AudioManager.SetFallbackVolumes` receives 0 for muted channels, so playing music and future
SFX update at once. `PlayerPrefs.Save()` runs in `OnApplicationQuit`.

---

## JamBootstrapper

`Assets/Scripts/Core/JamBootstrapper.cs` — static class. On
`RuntimeInitializeLoadType.BeforeSceneLoad`, if no `GameManager` exists, instantiates
`Resources.Load<GameObject>("[SYSTEMS]")` and marks it `DontDestroyOnLoad`.

- `const string SystemsResourceName = "[SYSTEMS]"` — rename both the prefab and this
  constant together.
- Logs a warning (not an error) if the prefab is missing, pointing at
  **Tools > Jam Starter Kit > Setup Project**.
