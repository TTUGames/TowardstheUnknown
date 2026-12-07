using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The journal's compendium, in two pages: the bestiary, each enemy of <see cref="CompendiumData.enemies"/> shown once met
/// (its portrait, name, description, stats, its attacks by phase with their damage, range and effects, and its defeats over the
/// runs), a silhouette before; and the artifacts, by rarity with the count held of each, each shown once held (its piece, name,
/// haiku, effects, range, cooldown and cost), its piece and name once seen in a chest, its piece's silhouette before. What was discovered since the journal last showed
/// its page wears a New badge. Each entry takes the focus, so that the keyboard and the gamepad scroll the pages
/// </summary>
public class CompendiumView
{
    private static readonly string[] RarityKeys = { "RarityCommon", "RarityRare", "RarityEpic", "RarityLegendary" };
    // From this range on, an attack reaches the whole room
    private const int UnlimitedRange = 100;
    // The cell size of the pieces shown
    private static readonly CustomStyleProperty<float> slotSizeProperty = new("--slot-size");

    private readonly CompendiumData data;
    private readonly RarityPalette palette;
    private readonly ScrollView bestiary;
    private readonly ScrollView artifacts;

    public CompendiumView(ScrollView bestiary, ScrollView artifacts, CompendiumData data, RarityPalette palette)
    {
        this.data = data;
        this.palette = palette;
        this.bestiary = bestiary;
        this.artifacts = artifacts;
    }

    /// <summary>
    /// Builds both pages again: in the language selected, with the discoveries made
    /// </summary>
    public void Refresh()
    {
        bestiary.Clear();
        foreach (CompendiumData.Enemy enemy in Enemies) bestiary.Add(EnemyEntry(enemy));
        artifacts.Clear();
        foreach (IGrouping<ArtifactRarity, ArtifactData> rarity in Artifacts.GroupBy(artifact => artifact.rarity).OrderBy(group => group.Key))
        {
            int held = rarity.Count(artifact => Discoveries.HasArtifact(artifact.name));
            artifacts.Add(Text($"{Localization.UI(RarityKeys[(int)rarity.Key]).ToUpperInvariant()} · {held} / {rarity.Count()}", "compendium__section"));
            foreach (ArtifactData artifact in rarity) artifacts.Add(ArtifactEntry(artifact));
        }
    }

    private IEnumerable<CompendiumData.Enemy> Enemies => data.enemies.Where(enemy => enemy != null && !string.IsNullOrEmpty(enemy.id));

    private IEnumerable<ArtifactData> Artifacts => data.artifacts != null ? data.artifacts.artifacts.Where(artifact => artifact != null) : Enumerable.Empty<ArtifactData>();

    /// <summary>
    /// "4 / 6 discovered", of the bestiary or the artifacts
    /// </summary>
    public string Count(bool enemyPage)
    {
        (int found, int all) = enemyPage
            ? (Enemies.Count(enemy => Discoveries.HasEnemy(enemy.id)), Enemies.Count())
            : (Artifacts.Count(artifact => Discoveries.HasArtifact(artifact.name)), Artifacts.Count());
        return string.Format(Localization.UI("CompendiumCount"), found, all);
    }

    private VisualElement EnemyEntry(CompendiumData.Enemy enemy)
    {
        bool known = Discoveries.HasEnemy(enemy.id);
        var entry = Entry(known, known && Discoveries.IsNewEnemy(enemy.id));

        var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
        portrait.AddToClassList("compendium-entry__portrait");
        if (enemy.portrait != null) portrait.style.backgroundImage = new StyleBackground(enemy.portrait);
        entry.Insert(0, portrait);

        var text = entry.Q(className: "compendium-entry__column");
        Name(text, known ? Localization.Entity(enemy.id) : Localization.UI("CompendiumUnknown"), entry);
        if (!known)
        {
            text.Add(Text(Localization.UI("CompendiumEnemyLocked"), "compendium-entry__text"));
            return entry;
        }
        text.Add(Text(Localization.Entity(enemy.id + "Description"), "compendium-entry__text"));
        var stats = new List<string> {
            string.Format(Localization.UI("EntityInfoHealth"), enemy.health),
            string.Format(Localization.UI("EntityInfoMovement"), enemy.phases.Count > 0 ? enemy.phases[0].movement : 0),
        };
        if (enemy.armor > 0) stats.Add(string.Format(Localization.UI("CompendiumArmor"), enemy.armor));
        text.Add(Text(string.Join(" · ", stats), "compendium-entry__stats"));
        // Once each over the phases: the ultimate's hit and miss share a name
        var named = new HashSet<string>();
        for (int i = 0; i < enemy.phases.Count; i++)
        {
            CompendiumData.Phase phase = enemy.phases[i];
            string attacks = string.Join("\n", phase.attacks.Select(attack => AttackLine(attack, named)).Where(line => line != null));
            string heading = Localization.UI("CompendiumAttacks");
            if (enemy.phases.Count > 1)
            {
                heading = string.Format(Localization.UI("CompendiumPhase"), i + 1);
                if (phase.fromHealth > 0)
                    heading += " · " + string.Format(Localization.UI("CompendiumPhaseFrom"), phase.fromHealth) + " · " + string.Format(Localization.UI("EntityInfoMovement"), phase.movement);
            }
            if (attacks.Length == 0) continue;
            text.Add(Text(heading.ToUpperInvariant(), "compendium-entry__heading"));
            // The second phase's own description, its ultimate (<id>Phase2Description, Drareg's)
            if (i == 1) text.Add(Text(Localization.Entity(enemy.id + "Phase2Description"), "compendium-entry__text"));
            text.Add(Text(attacks, "compendium-entry__text"));
        }
        int defeats = Discoveries.Defeats(enemy.id);
        text.Add(Text(defeats > 0 ? Localization.UI("CompendiumDefeats", defeats) : Localization.UI("CompendiumNeverDefeated"), "compendium-entry__defeats"));
        return entry;
    }

    // Its name (the pattern asset's name, a key of the Entities table), damage, range, area and effects; null if named already
    private static string AttackLine(CompendiumData.Attack attack, HashSet<string> named)
    {
        string name = Localization.Entity(attack.name);
        if (!named.Add(name)) return null;
        var parts = new List<string> { name };
        if (attack.maxDamage > 0)
            parts.Add(string.Format(Localization.UI("CompendiumDamage"), attack.minDamage == attack.maxDamage ? attack.maxDamage.ToString() : $"{attack.minDamage}–{attack.maxDamage}"));
        string range = Range(attack);
        if (range != null) parts.Add(range);
        if (attack.area) parts.Add(Localization.UI("CompendiumArea"));
        parts.AddRange(attack.effects.Select(Effect).Where(effect => effect != null));
        return string.Join(" · ", parts);
    }

    // "corps à corps", "portée 2–5", "ligne 1–3", "à 3 cases ou plus"; none on itself or the whole room from 0
    private static string Range(CompendiumData.Attack attack)
    {
        bool unlimited = attack.maxRange >= UnlimitedRange;
        if (unlimited) return attack.minRange > 1 ? string.Format(Localization.UI("CompendiumRangeFrom"), attack.minRange) : null;
        if (attack.maxRange <= 0) return null;
        if (attack.maxRange == 1) return Localization.UI("CompendiumMelee");
        string span = attack.minRange > 0 && attack.minRange < attack.maxRange ? $"{attack.minRange}–{attack.maxRange}" : attack.maxRange.ToString();
        bool line = attack.shape is TileSearchConfig.Shape.Line or TileSearchConfig.Shape.LineAttack or TileSearchConfig.Shape.Rush;
        return string.Format(Localization.UI(line ? "CompendiumLine" : "CompendiumRange"), span);
    }

    private static string Effect(CompendiumData.Effect effect)
    {
        switch (effect.kind)
        {
            case CompendiumData.EffectKind.Push: return string.Format(Localization.UI("CompendiumPush"), effect.value);
            case CompendiumData.EffectKind.Pull: return string.Format(Localization.UI("CompendiumPull"), effect.value);
            case CompendiumData.EffectKind.Dash: return string.Format(Localization.UI("CompendiumDash"), effect.value);
            case CompendiumData.EffectKind.Armor: return string.Format(Localization.UI("CompendiumSelfArmor"), effect.value);
            case CompendiumData.EffectKind.Heal: return string.Format(Localization.UI("CompendiumHeal"), effect.value);
            case CompendiumData.EffectKind.Status:
                string turns = Localization.UI("CompendiumTurns", effect.turns);
                return string.Format(Localization.UI(effect.onCaster ? "CompendiumStatusSelf" : "CompendiumStatus"), Localization.UI("Status" + effect.status), turns);
            default: return null;
        }
    }

    private VisualElement ArtifactEntry(ArtifactData data)
    {
        bool known = Discoveries.HasArtifact(data.name);
        // Seen in a chest but never held: its piece and name, not its effects
        bool glimpsed = !known && Discoveries.HasGlimpsed(data.name);
        var entry = Entry(known || glimpsed, known && Discoveries.IsNewArtifact(data.name));
        entry.EnableInClassList("compendium-entry--glimpsed", glimpsed);
        Artifact artifact = data.CreateArtifact();

        // Its piece, in the sheet's cell size, known once the holder's style is resolved; a silhouette until it is held
        var holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.AddToClassList("compendium-entry__piece");
        entry.Insert(0, holder);
        bool built = false;
        holder.RegisterCallback<CustomStyleResolvedEvent>(_ => {
            if (built) return;
            built = true;
            float cell = holder.customStyle.TryGetValue(slotSizeProperty, out float size) ? size : 32;
            if (!known && !glimpsed)
            {
                holder.Add(Silhouette(data, cell));
                return;
            }
            var piece = new ArtifactPiece(artifact, cell, palette);
            TetrisInventory.SetRotation(piece, new TetrisInventoryItem { itemData = artifact }, cell);
            holder.Add(piece);
        });

        var text = entry.Q(className: "compendium-entry__column");
        VisualElement title = Name(text, known || glimpsed ? artifact.Title : Localization.UI("CompendiumUnknown"), entry);
        if (known || glimpsed) title.Add(new CostTag { value = data.cost });
        if (!known)
        {
            text.Add(Text(Localization.UI(glimpsed ? "CompendiumArtifactGlimpsed" : "CompendiumArtifactLocked"), "compendium-entry__text"));
            return entry;
        }
        string haiku = artifact.Description;
        if (!string.IsNullOrWhiteSpace(haiku)) text.Add(Text(haiku.Trim(), "compendium-entry__haiku"));
        // The damage tags are colored by the element's --highlight-color, known once its style is resolved
        Label effects = Text("", "compendium-entry__effects");
        string effectsText = artifact.EffectDescription + "\n" + artifact.RangeDescription + "\n" + artifact.CooldownDescription;
        effects.RegisterCallback<CustomStyleResolvedEvent>(_ => effects.text = RichText.Highlight(effects, effectsText));
        text.Add(effects);
        return entry;
    }

    // The piece's shape, its cells in one dark tone, without its colors, icon or animation
    private static VisualElement Silhouette(ArtifactData data, float cellSize)
    {
        var cells = new HashSet<Vector2Int>(data.shape);
        Vector2Int size = ArtifactPieceLayout.Size(cells);
        var silhouette = new VisualElement { pickingMode = PickingMode.Ignore };
        silhouette.AddToClassList("compendium-entry__silhouette");
        silhouette.style.width = size.x * cellSize;
        silhouette.style.height = size.y * cellSize;
        foreach (Vector2Int cell in cells)
        {
            Rect rect = ArtifactPieceLayout.CellRect(cells, size, cell, cellSize);
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList("compendium-entry__silhouette-cell");
            element.style.left = rect.x;
            element.style.top = rect.y;
            element.style.width = rect.width;
            element.style.height = rect.height;
            silhouette.Add(element);
        }
        return silhouette;
    }

    // An entry: the focus goes through it, its column of texts built by the caller
    private static VisualElement Entry(bool known, bool isNew)
    {
        var entry = new VisualElement { focusable = true, tabIndex = 0 };
        entry.AddToClassList("compendium-entry");
        entry.EnableInClassList("compendium-entry--locked", !known);
        var column = new VisualElement();
        column.AddToClassList("compendium-entry__column");
        entry.Add(column);
        if (isNew) entry.AddToClassList("compendium-entry--new");
        return entry;
    }

    // The name's line, with the New badge of an entry discovered since the last visit
    private static VisualElement Name(VisualElement column, string name, VisualElement entry)
    {
        var title = new VisualElement();
        title.AddToClassList("compendium-entry__title");
        var left = new VisualElement();
        left.AddToClassList("compendium-entry__name-line");
        left.Add(Text(name, "compendium-entry__name"));
        if (entry.ClassListContains("compendium-entry--new")) left.Add(Text(Localization.UI("CompendiumNew"), "compendium-entry__new"));
        title.Add(left);
        column.Add(title);
        return title;
    }

    private static Label Text(string value, string className)
    {
        var label = new Label(value);
        label.AddToClassList(className);
        return label;
    }
}
