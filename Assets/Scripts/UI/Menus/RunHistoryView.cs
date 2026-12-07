using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

/// <summary>
/// The main menu's history (the History screen of MainMenu.uxml): the runs of the <see cref="RunHistory"/>, the latest first,
/// each with its date, edition, result, score, summary, seed (a <see cref="SeedTag"/>, copied on a click), final grid, and a
/// button replaying its seed, unranked. The Classic's sheet hides its button: the original had no history
/// </summary>
public class RunHistoryView
{
    // The slot size of the small grids
    private static readonly CustomStyleProperty<float> slotSizeProperty = new("--slot-size");

    private readonly VisualElement root;
    private readonly ScrollView list;
    private readonly Label empty;
    private readonly ArtifactCatalog catalog;
    private readonly RarityPalette palette;
    private readonly Func<bool> runSuspended;

    /// <param name="root">The view: the runs' scroll view, the empty text and the back button</param>
    /// <param name="runSuspended">A suspended run exists: replaying a seed drops it after a second click, as Play</param>
    public RunHistoryView(VisualElement root, ArtifactCatalog catalog, RarityPalette palette, Func<bool> runSuspended, Action back)
    {
        this.root = root;
        this.catalog = catalog;
        this.palette = palette;
        this.runSuspended = runSuspended;
        list = root.Q<ScrollView>("HistoryRuns");
        empty = root.Q<Label>("HistoryEmpty");
        root.Q<Button>("CloseHistory").clicked += back;
    }

    /// <summary>
    /// Builds the list again, from the file: in the language selected and the edition shown
    /// </summary>
    public void Refresh()
    {
        list.Clear();
        foreach (RunHistory.Run run in RunHistory.Runs) list.Add(Line(run));
        empty.EnableInClassList("hidden", RunHistory.Runs.Count > 0);
        list.EnableInClassList("hidden", RunHistory.Runs.Count == 0);
        list.scrollOffset = Vector2.zero;
    }

    private VisualElement Line(RunHistory.Run run)
    {
        var line = new VisualElement();
        line.AddToClassList("history-run");

        var text = new VisualElement();
        text.AddToClassList("history-run__text");
        line.Add(text);

        string edition = Localization.UI("Edition" + run.edition);
        text.Add(Text($"{DateText(run.Date)} · {edition}", "history-run__date"));
        Label result = Text(Localization.UI(run.victory ? "HistoryVictory" : "HistoryDefeat"), "history-run__result");
        result.AddToClassList(run.victory ? "history-run__result--victory" : "history-run__result--defeat");
        text.Add(result);

        var score = new VisualElement();
        score.AddToClassList("history-run__score-line");
        score.Add(Text(string.Format(Localization.UI("EndScreenScore"), Localization.Stat(run.score)), "history-run__score"));
        if (run.newBest) score.Add(Text(Localization.UI("ResultsNewBest"), "history-run__best"));
        text.Add(score);

        text.Add(Text(string.Join("\n", run.SummaryLines(false)), "history-run__summary"));

        var footer = new VisualElement();
        footer.AddToClassList("history-run__footer");
        var seed = new SeedTag();
        seed.Show(run.seed, run.ranked);
        footer.Add(seed);
        footer.Add(ReplayButton(run.seed));
        text.Add(footer);

        line.Add(Grid(run));
        return line;
    }

    private static Label Text(string value, string className)
    {
        var label = new Label(value);
        label.AddToClassList(className);
        return label;
    }

    // "7 déc. 2026, 14:32", in the selected language's way and the local time
    private static string DateText(DateTime date)
    {
        if (date == DateTime.MinValue) return "";
        string code = LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : "en";
        CultureInfo culture;
        try { culture = CultureInfo.GetCultureInfo(code); }
        catch (CultureNotFoundException) { culture = CultureInfo.InvariantCulture; }
        DateTime local = date.ToLocalTime();
        return local.ToString("d MMM yyyy", culture) + ", " + local.ToString("t", culture);
    }

    // Starts a run on the seed, unranked as a seed typed in the menu; a suspended run asks for a second click before it is dropped
    private Button ReplayButton(int seed)
    {
        var button = new SlantedButton { key = "HistoryReplay", corners = Corners.TopLeft | Corners.BottomRight };
        button.AddToClassList("outline-button");
        button.AddToClassList("panel");
        button.AddToClassList("history-run__replay");
        var confirm = new SecondClick(button, "MenuConfirm");
        button.clicked += () => {
            if (!runSuspended() || confirm.Confirm()) GameFlow.StartRun(seed);
        };
        return button;
    }

    // The final grid, small, in the inventory's places (as the results show it)
    private VisualElement Grid(RunHistory.Run run)
    {
        var grid = new VisualElement { pickingMode = PickingMode.Ignore };
        grid.AddToClassList("history-run__grid");
        var data = new TetrisInventoryData(TetrisInventoryData.DefaultGridSize);
        data.Place(run.items, id => catalog != null ? catalog.Find(id)?.CreateArtifact() : null);
        // The cell size is the sheet's: known once the grid's style is resolved
        bool built = false;
        grid.RegisterCallback<CustomStyleResolvedEvent>(_ => {
            if (built) return;
            built = true;
            var inventory = new TetrisInventory(grid.customStyle.TryGetValue(slotSizeProperty, out float size) ? size : 20, "history-run__slot");
            inventory.Bind(grid, palette);
            inventory.Show(data);
        });
        return grid;
    }
}
