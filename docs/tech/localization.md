# Localization

Texts use the Unity Localization package: string tables `Artifacts`, `UI` and `Entities` in `Assets/Localization/Tables`, read through the static `Localization` class (`Artifact(id, field, arguments)`, `UI(key)`, `Entity(id)`, `EntityTitle(id)`, `Number`, `Clock`), a façade over `Loc` of [`com.laconiq.localization`](architecture.md#packages), which loads the tables before the first scene. A missing key reads as the key in a development build and as nothing in a release (`Loc.HideMissingInRelease`).

## Keys

| Table | Keys |
|---|---|
| `Artifacts` | `<ID>.Title`, `.Description`, `.Effects`, `.Range`, `.Cooldown`; the ID is the `ArtifactData` asset name |
| `Entities` | The `EntityData` asset names (`Player`, `Kameiko`, `GreatKameiko`...), `<ID>Description` for each enemy: one line on what it does, shown in the journal's bestiary (`DraregPhase2Description` for the boss's second phase, its ultimate), `<ID>Title` for a boss with a title under its name in its banner (`DraregTitle`, read by `EntityTitle`, null without the key), and the `EnemyPatternData` asset names (`KameikoSlashPattern`...): the attack's name in the bestiary, which `CompendiumBaker` stores by that name |
| `UI` | Free keys, read by the code and by the `key` attribute of `LocalizedLabel` and the buttons in UXML; some are built from an enum (`Edition<GameEdition>`, `Status<asset name>`) |
| `UI` (`key.*`) | The keys' names for `com.laconiq.input`'s `KeyNames`: `key.space`, `key.enter`, `key.escape`, `key.leftShift`…, `key.mouse.leftButton`…, `key.none` (an empty slot). `KeyLabels` (`Scripts/Localization`) gives them to the package (`KeyNames.LabelProvider`, set at `BeforeSceneLoad`); a key without an entry keeps the package's name: a letter as printed on the keyboard in use, a digit, F1 to F12. Every text naming a key goes through `KeyNames` (the controls page, `HintCard.Key` and so `KeyText`, the HUD's key chips, the page keys of the options and the journal) |

Renaming an artifact, an entity or an enemy pattern asset requires renaming its keys.

## Arguments

- `Effects`, `Range` and `Cooldown` are smart strings with named values. Each `CombatEffect` names its own through `DescriptionArguments` (`{minDamage}`, `{maxDamage}`, `{minSelfDamage}`, `{armor}`, `{heal}`, `{distance}` the target moves, `{dashDistance}` the caster...); a status effect names its duration after its asset (`AttackUp` gives `{attackUpTurns}`). `Range` gets `{minRange}`, `{maxRange}`, `{minArea}`, `{maxArea}` and `Cooldown` gets `{value}`. A count agrees through the plural formatter rather than a fixed word: `{attackUpTurns:plural:tour|tours}`, `{value:plural:turn|turns}`. A status of 1 turn says when it really ends through the choose formatter: one the caster puts on itself lasts until the start of its next turn, through the enemies' (`{attackUpTurns:choose(1):jusqu'à votre prochain tour|pendant <B>{}</B> tours}`: HitBuff, FightingSpirit, LightningExecution, ProtectiveEnvelope, WithoutFear), a defense malus on an enemy only serves the hits of the current turn (`pour vos coups de ce tour`: Estoc, Puddle) and an attack malus covers its next turn (`pendant leur prochain tour`: WaterBlade). An area attack says so (`en zone`, `des cibles`), a line attack's `Range` too (`Portée : ligne de…`). In the texts, `<D>` highlights damage and debuffs, `<B>` armor, buffs and heals.
- `<D>` (damage) and `<B>` (block) tags stay in the texts `Localization` returns; the UI showing one colors them with its `--highlight-color` through `RichText.Highlight` (see [UI components](../features/ui.md#components)).
- UI texts keep positional `{0}` placeholders, formatted by the callers. A UI text with a count is a smart string (`LocKeys.SetSmart` of `unity-yaml-edit`) read with `Localization.UI(key, count)`: `{0:plural:{} erreur enregistrée|{} erreurs enregistrées}` (`OptionsLogErrors`, `CompendiumDefeats`, `CompendiumTurns`, `HistoryRuns`, `HistoryVictories`, `ContinueRoom`). A text naming a rebindable key takes it as an argument (`{0}`) filled by `KeyText.Bind` with the key as bound (`InventoryControlsHint`, `OptionsEditionShortcut`), never the key written in the table. A text whose count can't be 1 where it's used stays a plain `{0}` (`DateDays`, from 2 on, "hier" before). `Localization.Number` writes an integer with its thousands grouped as the selected language does ("12,500", "12 500" with a plain space, which every font has); `Localization.Stat` writes a score or a rank as the [edition](../features/editions.md) reads it (grouped with `readableStats`, bare in the Classic), so a screen showing one doesn't test the profile itself, and `Localization.Clock` a time in seconds as minutes and seconds ("4:07": the pause's summary, the results).

## Language

The startup language is the one chosen in the options (saved by `Localization.SelectLanguage` under `Language`, `Loc.LanguageKey`), otherwise the computer's (`Application.systemLanguage`), otherwise English: the package's `StartupLanguageSelector`, first of the Localization Settings' selectors, then `SystemLocaleSelector` and `SpecificLocaleSelector` (en). The options list a button per available locale. The UXML texts and `LocalizedLabel` keys follow by themselves; the HUD rewrites its timeline, and `InventoryScreen` its character sheet, grid count and shown artifact, on `LocalizationSettings.SelectedLocaleChanged`. An `Artifact` reads its texts (`Title`, `Description`, `EffectDescription`, `RangeDescription`, `CooldownDescription`) at each call, so a tooltip or the inventory shows them in the current language.

## Style

- French uses the straight apostrophe (`l'artefact`) and the ellipsis character (`…`), never three dots; after a colon the text goes on in lower case (`Portée : sur soi`, `Range: self`).
- The same counter has the same name everywhere: `Salles visitées` / `Rooms visited`, `Durée` / `Time`.
- French says `partie` for a run and `graine` for a seed; `la Faille` / `the Rift` takes a capital.
- Both languages break their paragraphs at the same places (`\n`): the zone intro (`ZoneIntro`) shows the first sentence or line.
