# AGENTS.md — Finding Puspus

Unity 6 (6000.6.0f1) 2D roguelike charge-shooter. URP + new Input System. Game code is
plain C# in the **global namespace** — no asmdefs, no namespaces; match that style.

## Layout

- `Assets/Scripts/` — runtime code, layered: `Core` (managers) ← `Stats` / `Combat` /
  `Upgrades` / `Skills` (data & math) ← `Player` / `Demo` (gameplay) ← `UI`.
- `Assets/Editor/` — editor tooling (`Tools` menu builders/installers).
- `Docs/` — full documentation, indexed at `Docs/README.md`.
- `.opencode/skills/update-docs/` — the documentation-maintenance skill.

## Documentation maintenance (required)

**After adding, modifying, renaming, or removing any `.cs` file under `Assets/Scripts`
or `Assets/Editor`, you MUST run the `update-docs` skill** (load it with the `skill`
tool, id: `update-docs`) and apply its workflow: detect the change, update the mapped
docs including `Docs/09-api-reference.md`, and prepend an entry to
`Docs/DOCUMENTATION_CHANGELOG.md`. Docs and code land in the same commit.

## Code conventions

- Events over cross-scene references; subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Any new static event/cache needs a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`
  reset hook (Enter Play Mode runs without Domain Reload).
- Stat/skill math stays additive on base values via `StatBlock` / `SkillMath` — never
  compound.
- Respect `Time.timeScale == 0` in gameplay loops; modals lock
  `GameManager.PauseInputEnabled` while open.
- Runtime self-healing: missing UI/slots/assets are created at runtime (see
  `SkillSlotPickerUI`, `SkillLibrary`); the skill bar HUD is authored in the scene.

## Building / verifying

- No CLI test suite. Verify in the Unity Editor: open `Assets/Scenes/Level_01.unity` and
  Play (direct-play works via `LevelBootstrap`), or build a standalone player.
- Editor menu tooling: `Tools > Jam Starter Kit`, `Tools > Roguelike Kit`,
  `Tools > Organize Level Scene` — all idempotent.
- Do not move `Assets/Resources/[SYSTEMS].prefab`, `Assets/Resources/Skills/`, or
  `Assets/ProjectSettings/` — paths are hard-coded (see `Docs/10-project-structure.md`).

## Git

- Unity-generated cruft (`Library/`, `Temp/`, `Logs/`, `UserSettings/`) is git-ignored —
  never force-add it.
- Do not commit, push, or rebase unless the user explicitly asks.
