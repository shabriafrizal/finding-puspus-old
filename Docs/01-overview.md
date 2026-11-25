# 01 — Overview & Quick Start

**Finding Puspus** is a 2D top-down roguelike charge-shooter arena built in Unity. It
started as a game-jam starter kit (persistent bootstrap + singleton managers + C# events)
and now ships a playable `MainMenu → Level_00 → Level_01` loop: **Level_00 is the
tutorial** (training dummies teach aiming, charging and the reward draft) and **Level_01
is the first combat arena** with easy enemies. Both levels follow the same loop: clear the
targets, draft an upgrade, walk into the exit trigger.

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
   open `Assets/Scenes/Level_00.unity` / `Level_01.unity` and press **Play** directly;
   the level promotes itself to the `Playing` state (`LevelBootstrap`).
3. If generated assets are ever missing, `JamAutoSetup` re-creates them once per editor
   session, or run **Tools > Jam Starter Kit > Setup Project** manually.

Build Settings: `MainMenu` (index 0), `Level_00` (index 1), `Level_01` (index 2).

## Controls (both levels)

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

The player is a hedgehog: every shot is one of her quills and is free by default
(`quillHealthCost` = 0). Raising that field makes each shot cost that much HP (once per
shot, Multi Shot included); firing is then refused when the cost would reach 0 HP.

Medium/High bullets are also visually larger (+30% scale per tier, multiplied by the
Bullet Size stat). Each bullet rolls a critical hit independently (base 10% chance,
150% damage). Enemy knockback is applied as a physical impulse: the tier value is the
reference slide at mass 1, then divided by the enemy's `mass` and reduced by its
`knockbackResistance`.

## The game loop

Each level repeats the same loop:

1. **MainMenu** — Start / Quit, wired through `GameFlowUI`; Start loads `Level_00`.
2. **Level_00** — tutorial: fight three training dummies. Kill the last one (or press
   **Win Stage**) → the game pauses and a **3-card upgrade draft** opens (`StageUpgradeUI`).
3. Pick a card:
   - **Stat card** → applied to `PlayerStats` immediately (additive on base values).
   - **New skill card** → the Equip Skill menu asks which slot (`1`/`2`/`3`) to put it in.
   - **Owned skill card** → the skill gains one level (up to its max).
4. The `GoalZone` at the right end of the arena activates. Walk into it to load the next
   level (`Level_01`).
5. **Level_01 → Level_02 → Level_03** — combat arenas that repeat the loop; each exit
   loads the next one, and `Level_03`'s exit loads `Level_10`.
6. **Level_10** — the final-boss arena. Loading it spawns `THE WARDEN` (`BossEnemy`), pans
   the camera in for a close-up title card, then the boss idles briefly, orbits and fires at
   a readable rate (with an idle breather every few seconds). Each breather summons 1-2
   random melee/ranged/tanker **prefabs** through `BossMinionCatalog`. A large HUD health bar
   appears only for this fight. Killing it shows a victory summary (run stats, skills,
   score/time) whose **MAIN MENU** button returns to the main menu. The room needs no prefab
   or scene wiring: `BossEncounter` builds the boss body at runtime, instantiates the
   cutscene / HUD bar / victory prefabs from `Resources/Boss/` (editable in Prefab Mode) and
   loads the Turtle pirate visual from `Resources/Boss/BossVisual.prefab`.

Dying opens the game-over panel (**Retry** / **Main Menu**).

## What is implemented vs. legacy

The kit still contains its original platformer demo pieces. They compile and work, but
the level scenes do not use them:

- `Player.prefab`, `PlayerMovement`, `PlayerHealth`, `DemoDebugButtons` —
  legacy platformer examples.
- `RoguelikePlayer.prefab`, `PlayerTopDownMovement`, `PlayerChargeShooter`,
  `PlayerStats` — the active roguelike rig.
- `Assets/Scripts/Enemies/` — the Melee / Ranged / Tanker AI kit (2D FSM, stat assets,
  alert broadcast, enemy projectiles, world-space alert icon). The prefabs and stat assets
  ship in `Assets/Prefabs/Enemies` and `Assets/ScriptableObjects/Enemies` and can be
  regenerated with **Tools > Roguelike Kit > Install Enemy AI**; `Level_01` ships with
  three `EnemyMelee`. See [12 — Enemy AI](12-enemy-ai.md).

## Verification status

The arena was exercised as a standalone Windows player: base stats, per-tier move-speed
penalties, projectile damage/speed for all tiers, dummy damage/death, the stage-clear
draft, time-scale pause/resume, upgrade application, and the Max Health instant heal —
**0 failures**. The pause flow (HUD button, sliders, resume/restart/menu, game-over
retry, upgrade-screen pause lock) was tested end-to-end — **0 failures**.
