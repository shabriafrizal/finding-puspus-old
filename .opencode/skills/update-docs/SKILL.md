---
name: Update Docs
description: Update the project's Docs/ documentation after C# code in Assets/Scripts or Assets/Editor is added, modified, renamed, or removed. Keeps the API reference, system guides, README, and the documentation changelog in sync with the code. Use this skill whenever code changes are made or detected, before committing code changes, or when the user asks to refresh/sync/regenerate documentation.
---

# Update Docs

Keeps `Docs/` truthful as the code evolves. Run this workflow **after any change to
`Assets/Scripts/**` or `Assets/Editor/**`**, and before committing code changes.

Documentation lives in `Docs/` (Unity project root). The single source of truth is the
code — never document from memory; read the code first.

## Workflow

### 1. Detect what changed

Run the helper script from the repository root (PowerShell):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1            # working tree vs HEAD
powershell -NoProfile -ExecutionPolicy Bypass -File .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1 -Staged    # staged changes only
powershell -NoProfile -ExecutionPolicy Bypass -File .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1 -SinceRef main
```

(`pwsh` works too if PowerShell 7+ is installed; the script is compatible with
Windows PowerShell 5.1.)

It lists added/modified/deleted/renamed `.cs` files under `Assets/` and prints the
candidate doc targets. If the script can't run (no git), fall back to
`git status --short` + `git diff --name-only HEAD` and filter `Assets/.*\.cs$` manually.

If you already know which files you changed (you just edited them), use that list and
skip to step 2.

### 2. Map changes to documents

Read `references/doc-map.md` (next to this file). It maps every code folder/file to the
doc files that describe it, plus what each doc must stay in sync with (defaults, menu
paths, counts, formulas).

### 3. Read the changed code

Open every changed file (and its closest neighbors when a signature changed) and extract
the facts the docs rely on:

- Public API: classes, interfaces, enums, structs, events, properties, methods with
  signatures and default parameter values.
- Serialized fields and their **default values** (docs list them in Config rows).
- Behavior changes: formulas, timings, state transitions, event payloads, menu paths,
  hard-coded paths/constants.

### 4. Update the affected docs

- **`Docs/09-api-reference.md`** — always update when a public signature, default value,
  enum member, or config field changes. This file mirrors the code 1:1; keep tables
  sorted by folder then type name.
- **The owning guide(s)** from the doc map (`Docs/01`–`08`, `Docs/10`) — update prose,
  tables, diagrams, and numbers (e.g. charge tiers, cooldowns, folder trees, scene
  layouts). Keep the established format and tone.
- **`Docs/11-extending-the-game.md`** — update when an extension recipe or convention
  changes (new interface to implement, new installer step, renamed menu).
- **`README.md` (root)** — update only when user-facing facts change: controls, charge
  tier numbers, menu items, the implemented-features tree, scene list.
- **`Docs/10-project-structure.md`** — update when files/folders are added, moved, or
  deleted, or when packages/settings change.

Rules:

- Make the **minimal** edit that restores accuracy. Match surrounding style.
- Numbers in docs must equal numbers in code (read the serialized defaults).
- Deleted code must leave no references anywhere in `Docs/` or `README.md` — grep for
  the type name to be sure: `grep -r "TypeName" Docs README.md`.
- New public types need entries in both the API reference and their folder's guide.

### 5. Record the update

Prepend an entry to `Docs/DOCUMENTATION_CHANGELOG.md` (newest first), following the
format shown at the top of that file: date, code changes, docs updated, one-paragraph
summary. Use the current date.

### 6. Verify

- `grep` the docs for renamed/removed identifiers — zero stale hits.
- Re-read each edited section once: does it still match the code?
- Do not commit; the user reviews and commits docs together with the code change.

## When nothing changed

If detection shows no code changes, say so and stop. Do not churn the docs or the
changelog.
