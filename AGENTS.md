# AGENTS.md

Guidance for the coding agents working in this repository: Claude Code reads it through `CLAUDE.md`, ChatGPT (Codex) directly. The full documentation is in [`docs/`](docs/README.md): read the doc of the area you work on before changing it.

## Agent configuration

The source is `.claude/` (skills, agents, hooks in `settings.json`) and this file; `CLAUDE.md` only imports it. ChatGPT (Codex) reaches it through `python tools/agent-config/sync.py`: run it once per clone and after any change to `.claude/agents/`, the hooks or `.mcp.json` (`--check` reports what is out of date). It links `.agents/skills` to `.claude/skills` and generates `.codex/` (agents in TOML, hooks): both are ignored by git and never edited by hand. A project rule goes here, a skill in `.claude/skills/<name>/SKILL.md`.

## Project

Towards the Unknown: a turn-based tactics roguelite on a tile grid, built with **Unity 7.0 beta (`7000.0.0b2`)**, URP, Wwise, Steamworks and the Discord Social SDK. Work happens on the `anniversary-edition` branch; `main` is the default branch. Game code is in `Assets/Scripts` (one `Assembly-CSharp`, no asmdef), data assets in `Assets/Data`. `Assets/Plugins`, `Assets/ThirdParty`, `Assets/Wwise` and `Packages/com.discord.partnersdk` (the Discord Social SDK, trimmed: its `TTU-TRIMMED.md`) are vendored: don't refactor them. Some carry Unity 7 patches marked `TTU:` ([Unity 7](docs/tech/unity7.md)); a new Unity 7 release goes through the `unity-upgrade` skill, and the last Unity 6.6 commit is tagged `last-unity-6.6`. The shared packages `com.laconiq.core` (`Laconiq.Core`: `Prefs`, `SafeFile`, `ErrorLog`, `GameTime`) `com.laconiq.input` (`Laconiq.Input`: the saved bindings, the rebind view, the keys' names) `com.laconiq.localization` (`Laconiq.Localization`: `Loc`, the startup language) `com.laconiq.settings` (`Laconiq.Settings`: the player's settings, set up by `GameSettings` and `GraphicsDetails`) `com.laconiq.debug` (`Laconiq.Debugging`: the debug menu F1 and overlay F9) `com.laconiq.uitk` (`Laconiq.UITK`: the letterbox, world-to-panel placement) `com.laconiq.save` (`Laconiq.Save`: the files of the suspended run and of the run history) and `com.laconiq.build` (editor: the CI's `BuildCommand`, no uGUI, the shaders checked by `unity command laconiq_validate`) are dependencies, not vendored code: their sources and docs are in the `Laconiq/unity-packages` repo, never copied into the game; a missing feature goes into the package, through the `unity-dev:laconiq-packages` skill ([architecture](docs/tech/architecture.md#packages)). There are no automated tests.

| Area | Doc |
|---|---|
| Layout, scenes, turn flow, action queue, game events | [docs/tech/architecture.md](docs/tech/architecture.md) |
| Unity pitfalls, references, static state, input, events | [docs/tech/conventions.md](docs/tech/conventions.md) |
| Compiling, `unity` CLI, safe asset edits, smoke tests | [docs/tech/editor-tooling.md](docs/tech/editor-tooling.md) |
| GPU budget, measuring a change, what was tried | [docs/tech/performance.md](docs/tech/performance.md) |
| CI: Steam builds (Windows, macOS) of `anniversary-edition` on each push (Corsair runner) | [docs/tech/ci.md](docs/tech/ci.md) |
| Wwise | [docs/tech/audio.md](docs/tech/audio.md) |
| String tables and keys | [docs/tech/localization.md](docs/tech/localization.md) |
| Abilities, effects, status effects | [docs/features/combat.md](docs/features/combat.md) |
| Stats, player controller, cast queue, animation, enemies, Drareg | [docs/features/entities.md](docs/features/entities.md) |
| Generation, rooms, tiles, water, ambience, vegetation and wind | [docs/features/map.md](docs/features/map.md) |
| UI Toolkit, menus, HUD, components | [docs/features/ui.md](docs/features/ui.md) |
| Grids, player inventory, chests | [docs/features/inventory.md](docs/features/inventory.md) |
| Run stats, results, Steam, Discord, debug tools | [docs/features/run-and-platforms.md](docs/features/run-and-platforms.md) |
| Anniversary and Classic editions, the switch, what follows the edition | [docs/features/editions.md](docs/features/editions.md) |

## Keeping the docs up to date

The backlog is the GitHub issues of `TTUGames/TowardstheUnknown` (worked from Orca): open an issue (`gh issue create`, in French, with its area label: `ennemis`, `audio`, `attaques`, `combat`, `menus`, `outils`, `textes`, `build`, `manuel`) for what is spotted but left for later (a path compiled but not played, a bug seen on the way, a follow-up), and close it (`gh issue close <n> --comment "…<sha>"`) once the commit that does it is made: work lands on `anniversary-edition`, so `Closes #n` in a message closes nothing. A project hook asks after each commit whether something was left out of it. When the user asks what is left to do, answer from `gh issue list`.

The docs are part of the change: every commit that changes the architecture, a feature, a data asset type, a convention, the tooling or the workflow updates the docs describing it (`docs/`, and this file for the rules and the tables) in the same commit. Renamed or removed classes, fields, events, assets and folders must disappear from the docs; a new subsystem gets its section or doc, listed in `docs/README.md` and above.

- Before committing, run the `workflow:docs-sync` skill (or delegate to the `docs-keeper` agent): its `doc_check.py impacted` lists the docs concerned by the changes, `stale` the names the docs mention that no longer exist. The doc map is `docs` in `.claude/toolkit.json`, the project's rules `.claude/toolkit/docs-sync.md`.
- A hook (the `workflow` plugin's, `"gate": true`) blocks a `git commit` whose code or asset changes concern docs it does not update. Update and stage them; if they truly need no change (a bug fix, a tuned value), commit again with the command prefixed by `DOCS_REVIEWED=1`. A project hook (`editions_gate.py`) blocks a commit leaving a broken edition reference (`coverage.py` of `classic-restore`), without bypass; another (`wwise_gate.py`) blocks a commit changing the Wwise project without both `Main.bnk` regenerated after it (bypass `WWISE_BANKS_OK=1` for a change the banks don't hold).

## Tooling

Project skills (`.claude/skills`), agents (`.claude/agents`) and the generic skills of the toolkit plugins (set up by `.claude/toolkit.json` and `.claude/toolkit/`) automate the Unity workflow; use them instead of improvising:

| Tool | Use |
|---|---|
| `unity-compile` skill | Compile in the open editor and read the errors |
| `unity-playtest` skill | Play a scene and drive it (deploy, move, give artifacts, place entities, cast, have an enemy cast, end turns, change room, inventory), read the state and the errors; record the shader variants each edition warms (`record_shaders.sh`) |
| `room-inspect` skill | Jump straight to a room in Play mode (`go CombatRoom08`), list its objects, render close-ups of them or the whole room from the game camera's angle |
| `unity-yaml-edit` skill | Add components, move fields, set references, retarget overrides and remove objects in prefabs and scenes with small diffs; add, read or remove string table keys (`LocKeys.cs`) |
| `unity-asset-refs` skill | Find what references a script, asset or member before renaming or deleting it |
| `classic-restore` skill | Restore assets of the original release (main) for the Classic edition, list what the Anniversary changed, write the `ClassicSkin` pairs |
| `attack-inspect` skill | Measure the attack clips, set their timing, build the Anniversary VFX prefab of a player attack, film an attack frame by frame into a contact sheet |
| `gamedev:sound-brief` skill (plugin; steps, scripts and data in `.claude/toolkit/sound-brief*`) | Film the moments where the placeholder sounds play, with the game's sound and a label at each sound's instant, and build the sound designer's folder (HTML brief, videos, current placeholders, zip); any other brief of the same kind from another data module |
| `gamedev:polish-audit` skill (plugin; `polishAudit` of `toolkit.json`, `.claude/toolkit/polish-audit*`) | Audit the whole game for polish ideas (agents by area, screenshots) and build the HTML page the user checks them in; their selection, pasted back, becomes GitHub issues |
| `wwise-events` skill | List Wwise events, create the references of events, game parameters and states, fill `AK.Wwise.Event` fields, edit the open Wwise project through WAAPI (containers, trims, states, soundbanks) |
| `unity-build` skill | Build the Windows player (Addressables, then the player with `steam_appid.txt`) and report the result; restore the settings files the build rewrites |
| `unity-upgrade` skill | Move the project to a new Unity version (the next Unity 7 beta) on its own branch: install, batch-mode import, C# and shader errors, what was re-serialized, then the checks before the commit |
| `workflow:docs-sync` skill (plugin) | Update the docs for a change |
| `unity-verifier` agent | Verify a change end to end (compile, prefabs, playtest) and report, without editing |
| `docs-keeper` agent | Update the docs for a change, without touching the code |

Improve these tools when a task shows a gap (a probe missing from `Playtest.cs`, a new folder missing from `docs.map` in `.claude/toolkit.json`), and document the change in [editor tooling](docs/tech/editor-tooling.md).

## Working with the editor

- The open editor is driven with the `unity` CLI (`unity command` lists the commands, `unity command <name> --<param> <value>` runs one): `script recompile` / `script recompile_status` to compile, `console get --level error`, `script run --file <path.cs> --entry Type.Method` to edit assets or drive Play mode, `editor.playmode start` / `editor.playmode stop`. Keep helper scripts outside `Assets`. Details in [editor tooling](docs/tech/editor-tooling.md); the generic reference of the CLI is the `unity-dev:editor-cli` skill.
- Check a gameplay change in Play mode (`unity-playtest`, or the `unity-verifier` agent) before committing: compiling does not validate the scene and prefab wiring.
- Saving a prefab or scene through the editor re-serializes the whole file: prefer surgical YAML edits (`unity-yaml-edit`) for shared prefabs and test scenes, then verify them. Validate a material edited as YAML with its shader before committing.

## Rules

- A MonoBehaviour's class name matches its file name. Scenes and prefabs reference scripts by GUID and fields by name: grep the assets before deleting a script or renaming a serialized field (`[FormerlySerializedAs]`), a UnityEvent or animation event method, or a `CombatEffect` class (`[MovedFrom]`).
- Some asset names are keys (artifacts, `EntityData`, `StatusEffectData`, `EnemyPatternData`): renaming one requires renaming its localization keys.
- Don't write asset, Wwise event or animator state names in the code: serialize references (`AK.Wwise.Event`, assets, fields); attack clips go on the ability data. Only `EntityAnimator` names the states and parameters of the shared `Entity.controller`, its contract.
- Reference objects of the same prefab or scene from serialized fields; reach the others through `GameScene` (`Player`, `UI`, `Map`, `Run`). No `GameObject.Find`, tag lookups, `FindAnyObjectByType` in gameplay code, `Resources.Load` (only `GameAssets`, as a last resort) or scene overrides linking prefab instances.
- A playable scene is `Managers/GameRig.prefab` plus a variant of `LevelDesign/Map.prefab`, nothing else: change the rig or its prefabs, never override them in a scene; a test situation is a map variant (see [architecture](docs/tech/architecture.md)).
- Don't read another object's `Awake`-initialized fields from an `Awake`.
- A player's decision that changes the game's state is a command: recorded with `CommandLog.Record` where the gameplay takes it, with its `PlayerCommands.Execute` and `Ready` cases, so that the run replays (see [player commands](docs/tech/architecture.md#player-commands)).
- Gameplay draws from a `GameRandom` stream (`Map`, `Loot`, `Combat`, `AI`, `Run`), never `UnityEngine.Random`, so that a run replays from its seed; only what is purely visual stays on `UnityEngine.Random` (see [conventions](docs/tech/conventions.md#randomness)).
- Play mode starts without a domain reload: every static field written at runtime and every static event is cleared in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` `ResetStatics` method.
- Input goes through `GameInput.Controls` (Input System): subscribe in `OnEnable`, unsubscribe in `OnDisable`; no legacy `Input`. The game plays with a gamepad as with the mouse: read `GameInput.Mode`, never the devices, write a key with `GameInput.Glyph` or `KeyCap`, and make what the mouse hovers or clicks reachable by the gamepad's cursors (see [gamepad](docs/tech/conventions.md#gamepad)).
- Prefer events to polling and to gameplay calling the UI. Gameplay raises `GameEvents`; the UI, music, run stats and Steam listen. Anything that takes time or must happen in order is a `GameAction` in the `ActionManager` queue.
- Editions: a new visual, effect, animation, ambience or UX aid gets its Classic answer in the same commit (`EditionOnly`, a profile setting, a rule in the Classic sheet of its area or a `ClassicSkin` pair of material, prefab or clip, see [maintaining both editions](docs/features/editions.md#maintaining-both-editions)); the Classic's assets live in `Art/Classic`, filed by `organize.py` next to their Anniversary counterparts with the `_Classic` suffix; never test the edition in gameplay code or a view; nothing hidden keeps running. Run `coverage.py` of `classic-restore` before committing a visual change.
- UI: UI Toolkit only, built from `Scripts/UI/Components`; blur only behind panels, never the whole screen. Colors, font sizes and durations use the design tokens of `Common.uss` (`var(--…)`), and code reads UI colors from USS custom properties, not literals.
