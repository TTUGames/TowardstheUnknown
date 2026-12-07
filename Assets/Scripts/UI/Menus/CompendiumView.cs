using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// The main menu's compendium (the Compendium screen of MainMenu.uxml), in two tabs: the bestiary, each enemy of
/// <see cref="CompendiumData.enemies"/> shown once met (its portrait, name, description, stats, attacks and defeats over the
/// runs), a silhouette before; and the artifacts, by rarity, each shown once held (its piece, name, effects, range, cooldown and
/// cost). A count of those discovered is shown for the tab shown. Menus.PreviousPage and NextPage switch the tabs.
/// The Classic's sheet hides its button: the original had none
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
    private readonly MenuButton[] tabs;
    private readonly ScrollView[] pages;
    private readonly Label count;
    private int shownTab;
    private bool shown;

    public CompendiumView(VisualElement root, CompendiumData data, RarityPalette palette, Action back)
    {
        this.data = data;
        this.palette = palette;
        tabs = new[] { root.Q<MenuButton>("BestiaryTab"), root.Q<MenuButton>("ArtifactsTab") };
        pages = new[] { root.Q<ScrollView>("Bestiary"), root.Q<ScrollView>("ArtifactList") };
        count = root.Q<Label>("CompendiumCount");
        for (int i = 0; i < tabs.Length; i++)
        {
            int tab = i;
            tabs[i].clicked += () => ShowTab(tab);
        }
        root.Q<Button>("CloseCompendium").clicked += back;
    }

    /// <summary>
    /// Opens it on the bestiary, built again from the discoveries, or closes it: the page keys work while it is open
    /// </summary>
    public void Show(bool open)
    {
        if (open == shown) return;
        shown = open;
        var menus = GameInput.Controls.Menus;
        if (open)
        {
            Refresh();
            ShowTab(0);
            menus.PreviousPage.performed += OnPage;
            menus.NextPage.performed += OnPage;
        }
        else
        {
            menus.PreviousPage.performed -= OnPage;
            menus.NextPage.performed -= OnPage;
        }
    }

    // Two tabs: either key shows the other
    private void OnPage(InputAction.CallbackContext context) => ShowTab(1 - shownTab);

    /// <summary>
    /// Builds both pages again: in the language selected
    /// </summary>
    public void Refresh()
    {
        pages[0].Clear();
        foreach (EnemyStats enemy in data.enemies.Where(enemy => enemy != null)) pages[0].Add(EnemyEntry(enemy));
        pages[1].Clear();
        foreach (IGrouping<ArtifactRarity, ArtifactData> rarity in Artifacts.GroupBy(artifact => artifact.rarity).OrderBy(group => group.Key))
        {
            pages[1].Add(Text(Localization.UI(RarityKeys[(int)rarity.Key]).ToUpperInvariant(), "compendium__section"));
            foreach (ArtifactData artifact in rarity) pages[1].Add(ArtifactEntry(artifact));
        }
        ShowCount();
    }

    private IEnumerable<ArtifactData> Artifacts => data.artifacts != null ? data.artifacts.artifacts.Where(artifact => artifact != null) : Enumerable.Empty<ArtifactData>();

    private void ShowTab(int tab)
    {
        shownTab = tab;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].EnableInClassList("options-tab--selected", i == tab);
            pages[i].EnableInClassList("hidden", i != tab);
        }
        pages[tab].scrollOffset = Vector2.zero;
        ShowCount();
    }

    // "4 / 6 discovered", for the tab shown
    private void ShowCount()
    {
        (int found, int all) = shownTab == 0
            ? (data.enemies.Count(enemy => enemy != null && Discoveries.HasEnemy(enemy.ID)), data.enemies.Count(enemy => enemy != null))
            : (Artifacts.Count(artifact => Discoveries.HasArtifact(artifact.name)), Artifacts.Count());
        count.text = string.Format(Localization.UI("CompendiumCount"), found, all);
    }

    private VisualElement EnemyEntry(EnemyStats enemy)
    {
        bool known = Discoveries.HasEnemy(enemy.ID);
        var entry = Entry(known);

        var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
        portrait.AddToClassList("compendium-entry__portrait");
        if (enemy.TimelineIcon != null) portrait.style.backgroundImage = new StyleBackground(enemy.TimelineIcon);
        entry.Add(portrait);

        var text = Column(entry);
        text.Add(Text(known ? Localization.Entity(enemy.ID) : Localization.UI("CompendiumUnknown"), "compendium-entry__name"));
        if (!known)
        {
            text.Add(Text(Localization.UI("CompendiumEnemyLocked"), "compendium-entry__text"));
            return entry;
        }
        text.Add(Text(Localization.Entity(enemy.ID + "Description"), "compendium-entry__text"));
        var stats = new List<string> {
            string.Format(Localization.UI("EntityInfoHealth"), enemy.MaxHealth),
            string.Format(Localization.UI("EntityInfoMovement"), enemy.maxMovementPoints),
        };
        if (enemy.Armor > 0) stats.Add(string.Format(Localization.UI("TooltipEntityArmor"), enemy.Armor));
        text.Add(Text(string.Join(" · ", stats), "compendium-entry__stats"));
        string attacks = string.Join("\n", Attacks(enemy));
        if (attacks.Length > 0)
        {
            text.Add(Text(Localization.UI("CompendiumAttacks").ToUpperInvariant(), "compendium-entry__heading"));
            text.Add(Text(attacks, "compendium-entry__text"));
        }
        int defeats = Discoveries.Defeats(enemy.ID);
        text.Add(Text(defeats > 0 ? Localization.UI("CompendiumDefeats", defeats) : Localization.UI("CompendiumNeverDefeated"), "compendium-entry__defeats"));
        return entry;
    }

    // A line per attack: its name (the pattern asset's name, a key of the Entities table), damage and range
    private static IEnumerable<string> Attacks(EnemyStats enemy)
    {
        if (!enemy.TryGetComponent(out EnemyAI ai)) yield break;
        // Once each: Drareg's phases share patterns, his ultimate's hit and miss share a name
        var named = new HashSet<string>();
        foreach (EnemyPatternData pattern in ai.AllPatterns.Where(pattern => pattern != null))
        {
            string name = Localization.Entity(pattern.name);
            if (!named.Add(name)) continue;
            var parts = new List<string> { name };
            Dictionary<string, object> arguments = pattern.DescriptionArguments;
            if (arguments.TryGetValue("minDamage", out object min) && arguments.TryGetValue("maxDamage", out object max) && max is int maxDamage && maxDamage > 0)
                parts.Add(string.Format(Localization.UI("CompendiumDamage"), Equals(min, max) ? max.ToString() : $"{min}–{max}"));
            // An unlimited range (Drareg's ultimate, int.MaxValue) isn't written
            if (pattern.range.max > 0 && pattern.range.max < UnlimitedRange) parts.Add(string.Format(Localization.UI("CompendiumRange"), pattern.range.max));
            yield return string.Join(" · ", parts);
        }
    }

    private VisualElement ArtifactEntry(ArtifactData data)
    {
        bool known = Discoveries.HasArtifact(data.name);
        var entry = Entry(known);
        Artifact artifact = data.CreateArtifact();

        var holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.AddToClassList("compendium-entry__piece");
        entry.Add(holder);
        if (known)
        {
            // The cell size is the sheet's: known once the holder's style is resolved
            bool built = false;
            holder.RegisterCallback<CustomStyleResolvedEvent>(_ => {
                if (built) return;
                built = true;
                float cell = holder.customStyle.TryGetValue(slotSizeProperty, out float size) ? size : 32;
                var piece = new ArtifactPiece(artifact, cell, palette);
                TetrisInventory.SetRotation(piece, new TetrisInventoryItem { itemData = artifact }, cell);
                holder.Add(piece);
            });
        }

        var text = Column(entry);
        var title = new VisualElement();
        title.AddToClassList("compendium-entry__title");
        title.Add(Text(known ? artifact.Title : Localization.UI("CompendiumUnknown"), "compendium-entry__name"));
        if (known) title.Add(new CostTag { value = data.cost });
        text.Add(title);
        if (!known)
        {
            text.Add(Text(Localization.UI("CompendiumArtifactLocked"), "compendium-entry__text"));
            return entry;
        }
        // The damage tags are colored by the element's --highlight-color, known once its style is resolved
        Label effects = Text("", "compendium-entry__effects");
        string effectsText = artifact.EffectDescription + "\n" + artifact.RangeDescription + "\n" + artifact.CooldownDescription;
        effects.RegisterCallback<CustomStyleResolvedEvent>(_ => effects.text = RichText.Highlight(effects, effectsText));
        text.Add(effects);
        return entry;
    }

    private static VisualElement Entry(bool known)
    {
        var entry = new VisualElement();
        entry.AddToClassList("compendium-entry");
        entry.EnableInClassList("compendium-entry--locked", !known);
        return entry;
    }

    private static VisualElement Column(VisualElement entry)
    {
        var text = new VisualElement();
        text.AddToClassList("compendium-entry__column");
        entry.Add(text);
        return text;
    }

    private static Label Text(string value, string className)
    {
        var label = new Label(value);
        label.AddToClassList(className);
        return label;
    }
}
