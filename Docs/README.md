# Finding Puspus — Documentation

Comprehensive documentation for the **Finding Puspus** codebase: a Unity 6 top-down
roguelike charge-shooter built on a reusable game-jam starter kit (persistent bootstrap +
singleton managers + C# event architecture).

The project root [README](../README.md) is the quick-start front page. This folder is the
full reference.

## Guides

| # | Document | Contents |
| --- | --- | --- |
| 01 | [Overview & Quick Start](01-overview.md) | What the game is, tech stack, controls, charge tiers, game loop |
| 02 | [Architecture](02-architecture.md) | Boot sequence, singleton pattern, state machine, event flow, time-scale ownership |
| 03 | [Core Systems](03-core-systems.md) | GameManager, SceneLoader, AudioManager, OptionsManager, Singleton, JamBootstrapper |
| 04 | [Gameplay — Player](04-gameplay-player.md) | Input, top-down movement, charge shooting, projectiles, player stats |
| 05 | [Combat & Enemies](05-combat-and-enemies.md) | IDamageable, DamageInfo, enemy AI kit, TrainingDummy, damage text, enemy health bars |
| 06 | [Upgrades & Skills](06-upgrades-and-skills.md) | Stat model, upgrade draft, skill slots, keybinds, additive math |
| 07 | [UI Systems](07-ui-systems.md) | Scene UI manager, HUD elements, menus, runtime-built UI |
| 08 | [Editor Tooling](08-editor-tooling.md) | Menu items, scene builders, auto-setup, helper utilities |
| 09 | [API Reference](09-api-reference.md) | Public API surface of every class, enum, interface and struct |
| 10 | [Project Structure](10-project-structure.md) | Directory map, asset inventory, packages, project settings |
| 11 | [Extending the Game](11-extending-the-game.md) | Recipes: new enemy, new upgrade, new skill, new level, conventions |
| 12 | [Enemy AI](12-enemy-ai.md) | Melee / Ranged / Tanker kit, 3-state machine, one-shot alert indicator, knockback, prefab & layer setup |

## Housekeeping

- [Documentation Changelog](DOCUMENTATION_CHANGELOG.md) — every documentation update,
  newest first. Maintained by the `update-docs` skill.

## Keeping these docs in sync

This repository ships an [OpenCode](https://opencode.ai) skill at
`.opencode/skills/update-docs` that updates these documents whenever code under
`Assets/` is added, modified, or removed. See
[AGENTS.md](../AGENTS.md) for the maintenance convention.
