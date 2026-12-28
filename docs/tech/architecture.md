# Architecture

## Layout

Game code lives in `Assets/Scripts` and compiles into `Assembly-CSharp` (no asmdef), grouped by domain:

| Folder | Content |
|---|---|
| `Core` | Turns, action queue, game events, input, `GameRig`, `GameScene`, `GameAssets`, `GameRandom` (the run's seeded randomness), `RunStats`, `RunSave`, `RunHistory`, `RunTotals`, `Discoveries` and `DiscoveryTracker` (the journal's), `Progress` (erasing them, the hints seen, the bug report's line), `CompendiumData` (the bestiary baked by `CompendiumBaker`), `GamePrefs` (the settings files' setup, see [packages](#packages)), `BuildInfo` (the version and the CI's build), `Commands` (the player's commands, their journal and the state snapshots) |
| `Entities` | Stats, entity data, player and enemies |
| `Combat` | Abilities, artifacts, effects, status effects, VFX |
| `Inventory` | Tetris grids, player inventory, chests |
| `Map` | Generation, rooms, tiles and tile searches |
| `UI` | UI Toolkit screens, HUD and components |
| `Audio` | Music, footsteps, UI sounds |
| `Platform` | Steam, Discord |
| `Editions` | The Anniversary and Classic [editions](../features/editions.md): `Edition`, profiles, material pairs, `EditionOnly` |
| `Visuals` | What the game shows beside the UI: hit and death feedback, entity outline, glow and rings, the combat grid, water, wind, snow, camera (`ImpactFeedback`, `TurnCameraFocus`, `LetterboxSetup`) |
| `Localization` | `Localization`, which reads the string tables over `Loc` (com.laconiq.localization), and `KeyLabels`, the keys' names (see [localization](localization.md)) |
| `DevTools` | The [debug tools](../features/run-and-platforms.md#debug-tools) |
| `Utility` | `Direction` and `DirectionConverter`, `ConstantRotation` |
| `Editor` | Editor only: the room layout inspector and baker, attribute drawers, the grass mesh and artifact icon generators (see [editor tooling](editor-tooling.md)) |

Data assets live in `Assets/Data` (`Artifacts`, `EnemyPatterns`, `StatusEffects`, `Entities`, `ArtifactPools`, `Rooms`, `Audio`, `Editions`). The prefabs live in `Assets/Prefabs` (`Entities`, `VFX`, `LevelDesign`, `Rooms`, `Managers`, `Environment`, `UI`, `Volume`, `Wwise`), the source art in `Assets/Art`: `Models/Characters` (a folder per entity: model, textures, materials), `Animations` (see [animation](../features/entities.md)), `VFX` (textures, meshes, materials and shaders of the effects), `Classic` (the original release's assets restored for the Classic [edition](../features/editions.md), at their path on main). Assets are named in English PascalCase, after the ability or the entity they serve, without spaces or copy suffixes. `Assets/Plugins`, `Assets/ThirdParty` and `Assets/Wwise` are vendored: don't refactor them. There are no automated tests.

### Packages

Shared UPM packages are dependencies of the game rather than vendored code: `com.laconiq.core` (namespace `Laconiq.Core`: `Prefs`, `SafeFile`, `ErrorLog`, `GameTime`, the `RandomStream` of `GameRandom`'s streams) `com.laconiq.input` (`Laconiq.Input`: `GameInput`, `InputBindings`, `Rebinder`, `RebindView`, `KeyNames`) `com.laconiq.localization` (`Laconiq.Localization`: `Loc`, `StartupLanguageSelector`) `com.laconiq.debug` (`Laconiq.Debugging`: the debug menu and overlay of `DevCheats`) `com.laconiq.uitk` (`Laconiq.UITK`: `Letterbox` and its bands, `WorldProjection`, see [UI](../features/ui.md)) and, in the editor only, `com.laconiq.build` (the CI's builds, the assembly guard and the shader check, see [editor tooling](editor-tooling.md#editor-packages)). They come from the scoped registry `https://upm.laconiq.net` (scope `com.laconiq`, in `Packages/manifest.json` and `PackageManagerSettings`); their sources, tests and docs are in the `Laconiq/unity-packages` repo. While a package changes with the game, the manifest points at a local checkout (`file:` paths of one machine, which neither the CI nor another computer has): put back the published version numbers before merging. Don't copy a package class into the game nor work around a missing feature there: it goes into the package, through the `unity-dev:laconiq-packages` skill, then a new version.

The game configures them rather than wrapping them: `GamePrefs` (`Core`, static, at `SubsystemRegistration`) names the settings files, picks the machine's keys and imports the PlayerPrefs of the earlier versions (see [saved settings](../features/run-and-platforms.md#saved-settings)); `GameInput` (`Core/Input`) hands the generated `Controls` asset to `Laconiq.Input.GameInput` (see [input](conventions.md#input)). Two classes are named `GameInput`: in the game's code the bare name is the game's.

Build scenes, in order: `Assets/Scenes/Game/0-PreMenu`, `1-Menu`, `2-Game`, loaded by `GameFlow`. `Scenes/Tests` holds the debug scenes, outside the build: `RoomTestScene`, `CombatSandbox`, `EnemyShowcase`, `FixGeneration`, `RoomGallery`, `PolishReview` (see [editor tooling](editor-tooling.md)).

Every playable scene is two prefab instances and nothing else: `Managers/GameRig.prefab`, everything the game needs but its map, and a variant of `LevelDesign/Map.prefab` choosing its generation (see [map generation](../features/map.md#generation)). A change to the rig reaches every playable scene; a scene never overrides the rig, and what a test needs goes in its map variant. The rig holds `Settings`, `UI`, the tools (`DiscordRichPresence`, `SteamAchievements`), `StartMusic`, `WwiseGlobal`, the player, `Gameplay` and `Snow`. Its root, `GameRig`, runs before any other script: it moves its children to the scene root and destroys itself, so that the game runs with the same root objects as before, which `DontDestroyOnLoad` needs (Wwise, Steam). The scenes, all at the same lighting settings:

| Scene | Map variant | For |
|---|---|---|
| `Game/2-Game` | `Map_Game` (`RandomMapGeneration`) | The game |
| `Tests/RoomTestScene` | `Map_TestRoom` (`FixedMapGeneration`, one room) | A combat: `CombatRoom02` and its first layout, deploy phase first |
| `Tests/FixGeneration` | `Map_TestFixedGeneration` | A fixed map: the spawn room, the boss room to its east, a combat room and treasure rooms |
| `Tests/RoomGallery` | `Map_Gallery` (`GalleryMapGeneration`) | Every room of the game's room set in a row, without enemies, to walk through |
| `Tests/EnemyShowcase` | `Map_EnemyShowcase` (`FixedMapGeneration`, one room) | A combat against every standard enemy: `Rooms/Tests/EnemyShowcaseRoom`, a variant of `CombatRoom02` whose last layout holds them all |
| `Tests/PolishReview` | `Map_PolishReview` (`FixedMapGeneration`, `CombatSandbox`) | Reviewing a polish pass by hand: the spawn room between the `EnemyShowcaseRoom` (every standard enemy), a treasure room and the antechamber leading to Drareg, with the sandbox's unlimited energy and artifact sets (Push, Rush, Barrier and EchoBomb first); the debug menu's `Combat/Hit the enemies for 999` ends a combat |
| `Tests/CombatSandbox` | `Map_CombatSandbox` (`FixedMapGeneration`, one room, `CombatSandbox`) | Trying every artifact: `Rooms/Tests/CombatSandboxRoom` holds a `TrainingDummy`, and the player's energy is unlimited (see [debug tools](../features/run-and-platforms.md#debug-tools)) |

To test another situation, make a map variant (a `FixedMapGeneration` for given rooms and layouts) and a scene with the rig and it. The rig is made of these prefab instances: the player (`Entities/Player.prefab`), `UI/UI.prefab` (HUD, inventory, pause, results), `Managers/Gameplay.prefab` (turn system, action manager, the fixed `Main Camera`, a direct child with no rotation rig, which holds the `AkAudioListener`, com.laconiq.uitk's Letterbox Camera (see [layout](../features/ui.md#layout)), two global volumes (`GameVolumeProfile`, and `ClassicGameVolumeProfile` at a higher priority) and draws the water's reflection (`WaterReflection`, see [water](../features/map.md#water)), `ImpactFeedback` (camera shake, hit stops and the slow motion and zoom of a combat's last kill and of the defeat's beat, from the damage and death events; see [hit feedback](../features/entities.md#hit-feedback)), `DeathFeedback`, `BloodFeedback`, `RecoveryFeedback` and `ArmorBreakFeedback` (the particles of the enemies' deaths, of the blood of the hits, of the heals and armor gained, and of an armor broken), `BlockedPushFeedback` (the jolt of a push stopped short), `PathLine` (the move path's dashes), `PadCursor` (the gamepad's cursor on the board), `CombatGrid` (the board's grid lines during deploy and combat), `BoardPointer` (the board's hover and clicks, see [tiles](../features/map.md#tiles)), `MovePreview`, `ThreatTiles` and `AttackTelegraph` (the tiles a push or a dash would move the entities to, those the hovered enemy can hit, those an enemy's attack hits as it starts), `PlaceGrading` (the color filter by place and nearness to the garden, see [ambience](../features/map.md#ambience)), `TurnCameraFocus` (the camera's short nudge towards the enemies when their turns begin, see [turn camera focus](../features/entities.md#turn-camera-focus)), `RunStats`, `DiscoveryTracker` (see [discoveries](../features/run-and-platforms.md#discoveries)), `MusicDirector`, `AmbienceDirector` (see [ambience](audio.md#ambience)); three `EditionOnly` turn the feedbacks, `CombatGrid`, `PathLine`, `TurnCameraFocus` and `WaterReflection` off in the Classic and the Classic volume on) and a map variant.

## Turn flow

`TurnSystem` (`TurnSystem.Instance`) holds the ordered list of `EntityTurn`s: the player first, then the enemies in spawn order. Nothing is polled per frame: the player acts through input events, and `EnemyAI` plays its turn as an async method (see [Entities](../features/entities.md#enemies)).

A combat starts in `CheckForCombatStart()` once the room has registered its enemies and the player is deployed: it raises `GameEvents.CombatStarted`, or `ExplorationStarted` if there is no enemy; the first turn of a combat launches once the action queue is free, after what its start queued (a boss's entrance). It ends when only the player remains: `EndCombat` waits for the action queue to empty, then raises `CombatEnded` and `ExplorationStarted`.

## Action queue

Everything that takes time or must happen in order (damage, movement, status effects, deaths, attack animations, ending a turn) is a `GameAction` (`Core/Turns/Actions`) pushed to the static `ActionManager` queue and processed in its `Update`.

- An instant step (damage, heal, armor, a status, ending an enemy's turn) needs no class: `ActionManager.AddToBottom(() => …)` queues a `CallAction`; a `WaitAction` holds the queue for game seconds (the victory's beat, the breath between two enemies' turns), a `WaitUntilAction` until a condition holds, checked each frame (Drareg's results waiting for his corpse to be removed); a `TurnTowardsAction` turns an entity, level, towards a point at a speed in degrees per second.
- `OnStart()` runs once when the action reaches the head of the queue: start animations, VFX and timers there, not in the constructor.
- `Apply()` runs every frame until the action sets `isDone`. Moves use `Time.deltaTime`; coroutines run on the manager through `ActionManager.Run`.
- `AddToTop(action)` puts an action at the head of the queue (a move starts before what was queued behind it); `Clear()` empties it (a path changed while walking in exploration).
- An exception in an action is logged and the action dropped, so the queue never blocks.
- `ActionManager.IsBusy` blocks the player's input, but for aiming and queuing the next casts during the player's own ([cast queue](../features/entities.md#cast-queue)). `QueueFree` fires when the queue empties; `WhenFree(callback)` and `await WaitFree()` wait for it (the end of an attack, the end of a combat, the steps of an enemy turn).

## Player commands

A run is its seed ([the run's randomness](../features/map.md#the-runs-randomness)) and the player's decisions, recorded as commands (`Core/Commands`): `GameCommand` (`CommandType`: `Deploy`, `Move` and `Cast` in combat, `EndTurn`, `Exit`, `JumpTo`, `Inventory`, with the room's position on the map, the player's combat turn, the tile as a cell of the room's layout, `Room.CellOf` / `TileAt`, the artifact's index, the side, the grid). `CommandLog` records them where the gameplay takes the decision, through the same entry points whatever gave it: `PlayerDeploy.EndDeployPhase` (on the player's tile), `PlayerMove.OnTileClicked` in combat, `PlayerAttack.Cast` (as a cast launches, a queued one on the tile it ends up on), `TurnSystem.EndPlayerTurn` (as the turn really ends), `Map.MoveToAdjacentRoom` and `Map.JumpTo`; the grid is recorded whole (`Inventory`, ID, slot and rotation of each artifact) just before the next command once it changed (a chest emptied, an artifact moved, a cheat). The walks out of combat aren't: they change nothing the state keeps (the chests are drawn as they spawn, the grid recorded). `PlayerTurn.OnTurnLaunch` counts the player's combat turns (`CommandLog.PlayerTurn`). The journal (`CommandJournal`: version, 2 since the snapshots hold the AI's state, an older one is refused, seed, chosen or not, edition, commands, states) is written in `commands.json`, on one line, the states' dumps alone indented (see [debug tools](../features/run-and-platforms.md#debug-tools)). `PlayerCommands.Execute` gives a command to the same entry points, `PlayerCommands.Ready` tells when the game is where it was given; `CommandReplay` replays a journal with them. A new player decision changing the state records its command and gets its `Execute` and `Ready` case.

`StateSnapshot` is the logical state of the game, nothing visual nor timed: the room, the combat, each entity of the turn order (ID, cell, health, armor, statuses with their turns, and what an enemy's AI keeps that its next turns depend on, `EnemyAI.LogicalState`: Drareg's phase and ultimate countdown), the player's energy, the grid with its artifacts' cooldowns and uses this turn, the random streams' states; `Dump` writes it as indented JSON, `Hash` its FNV-1a 64 bits fingerprint. The journal records one (`StateCheckpoint`) at each end of the player's turn (`EndTurn`, before the enemies play) and of a combat (`CombatEnd`, recorded by `TurnSystem.EndCombat` just before it raises `GameEvents.CombatEnded`, so before the reward and the heal whatever order the listeners subscribed in). Two plays of a journal give the same states: a replay compares each with the journal's (`CommandLog.CheckpointRecorded`) and names the first line that differs. The facing isn't in it: the player turns towards the aimed tile as the pointer moves (`aimFacing`), which no rule reads.

## Game events

The static `GameEvents` carries the game-wide events. Gameplay only raises them; the systems around it listen. Its `ResetStatics` clears every event of the class by reflection: a new one needs no reset line.

| Event | Raised by | Listened to by |
|---|---|---|
| `RoomEntered(room, firstVisit)` | `Room.Init`, once enemies and loot are spawned and found (`Room.Enemies`, `Room.Drareg`, which its listeners read rather than searching the room each) | `MinimapPanel` (the map and the current room, read from `Map`), `RunStats` (then its `Changed`, which `SteamAchievements` follows), `DiscoveryTracker` (the enemies met), `MusicDirector`, `AmbienceDirector`, `PlayerStats` (the antechamber's first visit heal), `CombatGrid` (builds the room's grid), `BossBar` (binds to a living Drareg), `RiftLighting`, `SnowCover` (builds the room's snow, gathers its heat sources), `Wind` (the room's bounds) |
| `RoomLeft` | `Map`, when the player takes an exit | `PlayerTurn` (stops using the board), `DiscoveryTracker` (writes the defeats, behind the wipe), `BannerPanel`, `BossBar`, `CombatGrid`, `EntityRing`, `TurnCameraFocus` (snaps back) |
| `LootChanged(room)` | `Room.CountLoot`, when a collectable starts lying in it or is picked up | `MinimapPanel` (the rooms' relics) |
| `DeployStarted` | `PlayerDeploy`, when the player starts choosing their tile | `CombatGrid`, `EntityRing` |
| `DeployChoiceShown(deploy)` | `PlayerDeploy`, once the room is revealed | `Hud` (the action button ends that deploy), `HudHints` (the first deploy's hint) |
| `Redeployed(entity, from)` | `PlayerDeploy.Choose`, when the player changes deploy tile (not for a click on the tile it stands on), with the place it left | `FootstepDust` (a puff at the tile left and at the tile reached) |
| `ChestOpened(artifacts)` | `Collectable`, when its relic is opened (after its burst with `chestReveal`) | `InventoryScreen` (opens them in a chest), `DiscoveryTracker` (the artifacts glimpsed) |
| `PushBlocked(entity)` | `MoveTowardsAction`, once a push stopped short by a wall or an entity has moved (a `CallAction` after its move) | `BlockedPushFeedback` (dust and a shake) |
| `AttackStarted(caster, tiles, impact, ability)` | `AttackAnimationAction`, as an attack starts, with the tiles it hits (`Ability.Cast` gives them), the game seconds until its strike (`Clock.EventTime(data.ImpactPosition(Clock))`, a projectile's flight not counted) and the `AbilityData` cast | `AttackTelegraph` (an enemy's tiles in red until the strike, and the moves of its effects) |
| `ExitTargeted(room)` | `Map`, when an open exit comes under the pointer or leaves it (null) | `MinimapPanel` (marks the room it leads to) |
| `CombatStarted` | `TurnSystem` | `Room` (locks its exits), `Hud` (end turn button), `CombatGrid`, `EntityRing`, `BannerPanel`, `ThreatTiles`, `PlayerGlow`, `RunPresence` |
| `CombatEnded` | `TurnSystem` | `Room` (spawns the reward, after the victory's beat), `PlayerStats` (victory heal, if alive), `MusicDirector`, `CombatGrid`, `EntityRing`, `BannerPanel`, `ThreatTiles`, `PlayerGlow`, `EntityFocus` |
| `ExplorationStarted` | `TurnSystem`, for a room without combat or after one | `Room` (opens its exits), `Hud`, `PlayerGlow`, `RunPresence` |
| `EntityDied(entity)` | `EntityStats.Die` | `RunStats`, `DiscoveryTracker` (the enemies defeated), `CombatPopups`, `ImpactFeedback`, `DeathFeedback`, `EntityInfoPanel`, `ThreatTiles`, `Wind` (a wave from the body) |
| `DamageTaken(entity, damage, healthLost)` | `EntityStats.TakeDamage` (damage before armor; health lost 0 if the armor took it all) | `CombatPopups`, `ImpactFeedback`, `ArmorBreakFeedback`, `LowHealthPanel`, `PlayerHurtAudio`, `EntityInfoPanel` |
| `Healed`, `ArmorGained`, `StatusApplied` | `EntityStats.Heal`, `GainArmor`, `AddStatusEffect` | `CombatPopups`, `RecoveryFeedback` (heals, armor), `StatusEffectsPanel` and `HudSounds` (statuses) |
| `StatusExpired(entity, status)` | `EntityStats.CountDownStatuses`, when a status's turns run out (not when an opposite status cancels it, nor at the combat's end, which clears them all) | `HudSounds` (`Status_Expire`, see [audio](audio.md#posting-events)) |
| `ArmorFaded(entity, armor)` | `EntityStats.OnTurnLaunch`, when the armor left at the start of the entity's turn fades, with how much | `CombatPopups` ("Armure dissipée") |
| `BossIntroStarted(boss, seconds)` | `DraregAI`, as its entrance starts, with how long it lasts | `TurnCameraFocus` (turns to the boss), `BannerPanel` (its name) |
| `BossPhaseChanged(phase)` | `DraregPhaseTransitionAction` | `MusicDirector`, `ImpactFeedback` (shake), `RunPresence`, `PlayerAttack` (refunds the queued casts) |
| `BossPhaseRevealed(boss, phase)` | `DraregPhaseTransitionAction`, as the orb fades, if Drareg lives | `BannerPanel` (its name and "Unleashed form") |
| `RunEnded(isVictory)` | `PlayerStats` and `DraregStats` on death | `RunStats` (the best score, the [run history](../features/run-and-platforms.md#run-history) and its totals), `DiscoveryTracker`, `Results`, `MusicDirector`, `SteamAchievements`, `BossBar`, `CombatGrid`, `EntityRing`, `TurnCameraFocus`, `RunPresence` |
| `ScoreRanked(rank, newBest)` | `SteamAchievements`, once the run's score is on the leaderboard | `Results` |

`DamageTaken`, like the entity's own `Hit`, fires before `currentHealth` drops: a listener reading `CurrentHealth` sees the health before the hit, and `healthLost` is the amount to subtract. It is already capped by `EntityStats.CappedLoss` (all of it, but Drareg's first phase stops at its threshold, see [Drareg](../features/entities.md#drareg)): the popup, the blow's weight and the hit stop take the health really lost.

Don't post music, Steam stats or run stats from gameplay code, nor call the UI: raise or reuse an event. Two calls stay, being waited for or asked rather than told: `Map` and `PlayerDeploy` wait for the room wipe (`GameScene.UI.Fade.Cover` / `Reveal`, coroutines), and `BoardPointer` asks whether the pointer is over the HUD (`Hud.IsPointerOver`). Local events complete them (see [Conventions](conventions.md#events)).

## Reaching the scene objects

Objects of the same prefab or scene reference each other from serialized fields. Objects spawned at runtime (rooms, enemies, HUD items) and actions reach the unique objects through `GameScene`: `Player`, `UI` (`ChangeUI`: HUD, inventory, pause, fade, minimap), `Map`, `Run` and `CurrentRoom` (the map's, null before the first). `GameScene` and `TurnSystem.Instance` look them up once with `FindAnyObjectByType` and cache them; they are the only lookups. See [Conventions](conventions.md#references-between-objects).
