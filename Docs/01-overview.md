# 01 — Overview & Quick Start

**Finding Puspus** is a 2D top-down roguelike charge-shooter arena built in Unity. It
started as a game-jam starter kit (persistent bootstrap + singleton managers + C# events)
and now ships a playable `MainMenu → Level_01` loop where **Level_01 is the roguelike
arena**: hold to charge, release to fire, clear the training dummies, draft upgrades, and
equip active skills.

## Tech stack

| Piece | Version / choice |
| --- | --- |
| Engine | Unity **6000.6.0f1** (Unity 6) |
| Render pipeline | Universal RP **17.6.0** with the 2D renderer |
| Input | New Input System **1.20.0** (`Active Input Handling = Input System Package`) |
| UI | uGUI + TextMeshPro (bundled) |
| Audio | `AudioMixer` with Master / BGM / SFX groups |
| Notable packages | 2D Animation/Aseprite/PSD Importer/Tilemap, Timeline, Visual Scripting, [Coffee UIEffect](https://github.com/mob-sakai/UIEffect) (git package) |
| Language | C# — game code compiles into `Assembly-CSharp` (no asmdefs) |
| Namespaces | None — all game types live in the global namespace by design |

Full package list: [10 — Project Structure](10-project-structure.md#packages).

## Quick start

1. Open the project in Unity 6000.6.0f1 or newer.
2. Open `Assets/Scenes/MainMenu.unity` and press **Play**, then **Start**.
   — or —
   Open `Assets/Scenes/Level_01.unity` and press **Play** directly; the level promotes
   itself to the `Playing` state (`LevelBootstrap`).
3. If generated assets are ever missing, `JamAutoSetup` re-creates them once per editor
   session, or run **Tools > Jam Starter Kit > Setup Project** manually.

Both scenes are in **File > Build Settings**: `MainMenu` (index 0), `Level_01` (index 1).

## Controls (Level_01)

| Input | Action |
| --- | --- |
| `WASD` / arrow keys / gamepad left stick / d-pad | 8-directional movement |
| Mouse | Aim — sprite flips left/right, aim pivot rotates 360° |
| Hold LMB | Charge shot: Low → Medium (0.5 s) → High (1.2 s) |
| Release LMB | Fire toward the cursor |
| `1` / `2` / `3` | Activate the skill in slot 1 / 2 / 3 (rebindable in the pause/options panel; can also be a mouse button or wheel) |
| `Esc` / HUD Pause button | Open / close the pause menu |
| On-screen buttons | Win stage, open upgrades, retry, main menu |

## Charge tiers

Charging trades mobility for power. All multipliers apply on top of the player's current
(upgrade-modified) stats:

| Tier | Hold time | Damage | Bullet speed | Player move speed | Player recoil | Enemy knockback |
| --- | --- | --- | --- | --- | --- | --- |
| Low | 0 s | 1.0× | 1.0× | 100% | 0.25 units | 0.25 units |
| Medium | 0.5 s | 1.5× | 1.3× | 70% | 0.55 units | 0.7 units |
| High | 1.2 s | 2.5× | 1.8× | 40% | 1.0 units | 1.4 units |

Medium/High bullets are also visually larger (+30% scale per tier, multiplied by the
Bullet Size stat). Each bullet rolls a critical hit independently (base 10% chance,
150% damage). Enemy knockback is applied as a physical impulse: the tier value is the
reference slide at mass 1, then divided by the enemy's `mass` and reduced by its
`knockbackResistance`.

## The game loop

1. **MainMenu** — Start / Quit, wired through `GameFlowUI`.
2. **Level_01** — fight three training dummies.
3. Kill the last dummy (or press **Win Stage**) → the game pauses and a **3-card upgrade
   draft** opens (`StageUpgradeUI`).
4. Pick a card:
   - **Stat card** → applied to `PlayerStats` immediately (additive on base values).
   - **New skill card** → the Equip Skill menu asks which slot (`1`/`2`/`3`) to put it in.
   - **Owned skill card** → the skill gains one level (up to its max).
5. Play resumes. Dying opens the game-over panel (**Retry** / **Main Menu**).

## What is implemented vs. legacy

The kit still contains its original platformer demo pieces. They compile and work, but
Level_01 does not use them:

- `Player.prefab`, `PlayerMovement`, `PlayerHealth`, `GoalZone`, `DemoDebugButtons` —
  legacy platformer examples.
- `RoguelikePlayer.prefab`, `PlayerTopDownMovement`, `PlayerChargeShooter`,
  `PlayerStats` — the active roguelike rig.
- `Assets/Scripts/Enemies/` — the Melee / Ranged / Tanker AI kit (2D FSM, stat assets,
  alert broadcast, enemy projectiles, world-space alert icon). The prefabs and stat assets
  ship in `Assets/Prefabs/Enemies` and `Assets/ScriptableObjects/Enemies` and can be
  regenerated with **Tools > Roguelike Kit > Install Enemy AI**; Level_01 still ships with
  training dummies only. See [12 — Enemy AI](12-enemy-ai.md).

## Verification status

The arena was exercised as a standalone Windows player: base stats, per-tier move-speed
penalties, projectile damage/speed for all tiers, dummy damage/death, the stage-clear
draft, time-scale pause/resume, upgrade application, and the Max Health instant heal —
**0 failures**. The pause flow (HUD button, sliders, resume/restart/menu, game-over
retry, upgrade-screen pause lock) was tested end-to-end — **0 failures**.
