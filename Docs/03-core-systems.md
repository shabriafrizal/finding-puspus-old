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

`Assets/Scripts/Core/AudioManager.cs` — two `AudioSource`s: looping BGM + one-shot SFX.

| Method | Description |
| --- | --- |
| `PlayBGM(AudioClip, loop = true, restartIfSame = false)` | Plays looping music; no-op if the same clip is already playing |
| `StopBGM()` | Stops the music channel |
| `PlaySFX(AudioClip, volume = 1, pitchVariance = 0.08)` | One-shot with per-shot random pitch (±variance) |
| `PlaySFX(AudioClip[], volume, pitchVariance)` | Picks a random clip from the array |
| `SetFallbackVolumes(master, bgm, sfx)` | Direct source volumes — only used when no mixer is assigned |

**Details**

- Sources are auto-created in `Awake` if not wired.
- Mixer groups are resolved **by name at runtime** (`"BGM"`, `"SFX"`, falling back to
  `"Master/BGM"` etc.), so the prefab survives the mixer asset being recreated.

---

## OptionsManager

`Assets/Scripts/Core/OptionsManager.cs` — persists settings in `PlayerPrefs` and applies
them to an `AudioMixer` (with an `AudioManager` fallback).

**PlayerPrefs keys:** `MasterVol`, `BGMVol`, `SFXVol`, `Fullscreen`.
**Constants:** `DefaultVolume = 0.8f`, `MinVolume = 0.0001f` (avoids `Log10(0)`).

| Member | Description |
| --- | --- |
| `MasterVolume` / `BgmVolume` / `SfxVolume` / `IsFullscreen` | Current values (0..1 linear) |
| `SetMasterVolume(float)` / `SetBgmVolume(float)` / `SetSfxVolume(float)` | Store + apply a 0..1 slider value |
| `SetFullscreen(bool)` | Applies `Screen.fullScreen` and stores it |
| `ResetToDefaults()` | 0.8 volumes + fullscreen on |
| `static ToDecibels(float)` | Converts 0..1 linear to the −80..0 dB mixer range (`Log10(v) * 20`) |

Volumes are applied to the mixer's exposed parameters (named after the PlayerPrefs keys)
in `Start`; `PlayerPrefs.Save()` runs in `OnApplicationQuit`.

---

## JamBootstrapper

`Assets/Scripts/Core/JamBootstrapper.cs` — static class. On
`RuntimeInitializeLoadType.BeforeSceneLoad`, if no `GameManager` exists, instantiates
`Resources.Load<GameObject>("[SYSTEMS]")` and marks it `DontDestroyOnLoad`.

- `const string SystemsResourceName = "[SYSTEMS]"` — rename both the prefab and this
  constant together.
- Logs a warning (not an error) if the prefab is missing, pointing at
  **Tools > Jam Starter Kit > Setup Project**.
