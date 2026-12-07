---
name: unity-yaml-edit
description: "Edits Unity prefabs, scenes and assets surgically in their YAML (add a component, move serialized fields between components, set a field or a reference, retarget the overrides of variants and scenes) with small diffs, then checks the result in the editor. Use when a refactor changes a component's fields, when a component must be added to a shared prefab (Player, Enemy, Drareg, UI, Gameplay), when wiring a new serialized field or reference, or when the user says « modifie le prefab », « ajoute le composant au prefab », « branche le champ », « migre les prefabs », « edit the prefab YAML »."
---

# unity-yaml-edit

Saving a prefab or scene through the editor re-serializes the whole file (stale fields dropped, reordered lists, sometimes thousands of changed lines). Editing the YAML keeps the diff to the lines that matter. Use the editor API (`script run`) only for ScriptableObject data assets or for a prefab that has no instance nor variant.

## Steps

1. Stop Play mode. If the change adds a script, compile first (`unity-compile`) so that its `.meta` (GUID) exists.
2. Explore the file:
   ```bash
   Y=.claude/skills/unity-yaml-edit/scripts/unity_yaml.py
   python3 $Y components Assets/Prefabs/Entities/Enemies/Enemy.prefab   # file IDs, scripts, GameObjects
   python3 $Y overrides Assets/Prefabs/Entities/Enemies/Golem.prefab    # variant or instance modifications
   ```
3. Edit:
   ```bash
   python3 $Y add-component <file> --beside <componentID> --script Assets/Scripts/Visuals/EntityFeedback.cs [--field "hitVFXHeight: 0.5"]
   python3 $Y move-fields <file> --from <componentID> --to <componentID> --field hitVFXHeight --field animator
   python3 $Y set-field <file> --component <componentID> --field "sounds: {fileID: 11400000, guid: <assetGuid>, type: 2}"
   python3 $Y retarget <variant or scene> --guid <sourcePrefabGuid> --from <oldComponentID> --to <newComponentID> --property hitVFXHeight
   python3 $Y remove-object <file> --name SpawnLayouts      # an own object, its children, components and nested prefab instances
   python3 $Y drop-overrides <variant> --guid <sourcePrefabGuid> --target <fileID> --target <fileID>
   ```
   - Before removing an object that variants override, read the file IDs of its objects and components in the source prefab
     (`AssetDatabase.TryGetGUIDAndLocalFileIdentifier` in a `script run`: a nested instance's objects have computed IDs, absent
     from the file), then `drop-overrides` them in each variant; `remove-object` prints the lines still naming a removed ID.
   - A field moved to another component must be retargeted in every variant and scene overriding it: find them with `unity-asset-refs` (`--member <field>`).
   - A reference to an asset is `{fileID: 11400000, guid: <asset guid>, type: 2}` for a ScriptableObject, `{fileID: <id in the prefab>, guid: <prefab guid>, type: 3}` for an object of a prefab. An `AK.Wwise.Event` field is written by the `wwise-events` skill.
   - Nested values: separate the lines with `\n` in `--field` (`"sound:\n  idInternal: 0\n  valueGuidInternal: \n  WwiseObjectReference: {...}"`).
4. Check in the editor (it reimports the file):
   ```bash
   V=.claude/skills/unity-yaml-edit/scripts/Verify.cs
   unity --json command script run --file $V --entry Verify.Prefab --args '["Assets/Prefabs/Entities/Player.prefab"]'
   unity --json command script run --file $V --entry Verify.Field --args '["Assets/Prefabs/Entities/Enemies/Golem.prefab", "EntityFeedback", "hitVFXHeight"]'
   ```
   `missing scripts` must be 0, and each moved or set value must read back as expected, on the base prefab and on its variants.
5. `git diff --stat` on the edited files: a few lines each. Then playtest (`unity-playtest`).

## String table keys

A key of the `UI`, `Artifacts` or `Entities` tables (shared data plus `_fr` and `_en`) is added, rewritten or removed through the Localization editor API, which keeps the diff to its own lines (edit mode):

```bash
L=.claude/skills/unity-yaml-edit/scripts/LocKeys.cs
unity --json command script run --file $L --entry LocKeys.Set --args '["UI","ChestLossWarning","Les artefacts restants seront perdus","The artifacts left will be lost"]'
unity --json command script run --file $L --entry LocKeys.Get --args '["UI","ChestLossWarning"]'
unity --json command script run --file $L --entry LocKeys.Remove --args '["UI","BannerPlayerTurnNumber"]'
```

Smart strings (`{value:plural:tour|tours}`, `{turns:choose(1):…|…}`) go in as they are; a `UI` key read with arguments (`Localization.UI(key, arguments)`) is written with `LocKeys.SetSmart`, which marks the entry smart (`{0:plural:fois|fois}` then gets the argument as `{0}`); pass texts with quotes or accents from a script (Python `json.dumps`) rather than through the shell. It saves the dirty assets: check `git status` afterwards for a project setting saved with them.

Leave the vendored folders (`Assets/Wwise`, `Assets/Plugins`, `Assets/ThirdParty`) untouched. A material edited in YAML must be validated by its shader before being committed (see `docs/tech/editor-tooling.md`).
