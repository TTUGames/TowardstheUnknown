using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

/// <summary>
/// The journal's history: the runs of the <see cref="RunHistory"/> under a line of totals, the best ranked run and the first
/// victory pinned first (kept past the 20 last), then the others, the latest first. Each run shows when it ended (relative, the
/// full date while hovered), its edition (Mixed if it changed) and version if another, its result (abandoned included), the
/// character's name, score, summary, seed (a <see cref="SeedTag"/>, copied on a click), final grid, and a button replaying its
/// seed, unranked, in its edition. The Classic's sheet hides the journal: the original had none
/// </summary>
public class RunHistoryView
{
    // The slot size of the small grids
    private static readonly CustomStyleProperty<float> slotSizeProperty = new("--slot-size");

    private readonly ScrollView list;
    private readonly ArtifactCatalog catalog;
    private readonly RarityPalette palette;
    private readonly Func<bool> runSuspended;

    /// <param name="list">The runs' scroll view</param>
    /// <param name="runSuspended">A run is going on or suspended: replaying a seed drops it after a second click, as Play</param>
    public RunHistoryView(ScrollView list, ArtifactCatalog catalog, RarityPalette palette, Func<bool> runSuspended)
    {
        this.list = list;
        this.catalog = catalog;
        this.palette = palette;
        this.runSuspended = runSuspended;
    }

    /// <summary>
    /// Builds the list again, from the file: in the language selected and the edition shown
    /// </summary>
    public void Refresh()
    {
        list.Clear();
        IReadOnlyList<RunHistory.Run> runs = RunHistory.Runs;
        if (runs.Count == 0)
        {
            list.Add(Text(Localization.UI("HistoryEmpty"), "history__empty"));
            return;
        }
        list.Add(Totals());
        RunHistory.Run best = RunHistory.Best, first = RunHistory.FirstVictory;
        if (best != null) list.Add(Line(best, "HistoryBestRun"));
        if (first != null && first != best) list.Add(Line(first, "HistoryFirstVictory"));
        foreach (RunHistory.Run run in runs.Where(run => run != best && run != first)) list.Add(Line(run, null));
    }

    /// <summary>
    /// The first replay button, to focus on opening: a click on a seed would copy it unseen; null without runs
    /// </summary>
    public Button FirstReplay => list.Query<Button>(className: "history-run__replay").First();

    // "12 runs · 3 victories (25%) · fastest victory 14:02"
    private VisualElement Totals()
    {
        var parts = new List<string> {
            Localization.UI("HistoryRuns", RunTotals.Runs),
            Localization.UI("HistoryVictories", RunTotals.Victories) + (RunTotals.Runs > 0 ? $" ({Mathf.RoundToInt(100f * RunTotals.Victories / RunTotals.Runs)} %)" : ""),
        };
        if (RunTotals.FastestVictory > 0) parts.Add(string.Format(Localization.UI("HistoryFastest"), Localization.Clock(RunTotals.FastestVictory)));
        return Text(string.Join(" · ", parts), "history__totals");
    }

    private VisualElement Line(RunHistory.Run run, string pinKey)
    {
        var line = new VisualElement();
        line.AddToClassList("history-run");

        var text = new VisualElement();
        text.AddToClassList("history-run__text");
        line.Add(text);

        if (pinKey != null) text.Add(Text(Localization.UI(pinKey).ToUpperInvariant(), "history-run__pin"));
        string version = run.OtherVersion ? "v" + run.version : null;
        string Header(string date) => string.Join(" · ", new[] { date, run.EditionName, version }.Where(part => !string.IsNullOrEmpty(part)));
        Label date = Text(Header(RelativeDate(run.Date)), "history-run__date");
        // The full date while hovered
        date.RegisterCallback<PointerEnterEvent>(_ => date.text = Header(DateText(run.Date)));
        date.RegisterCallback<PointerLeaveEvent>(_ => date.text = Header(RelativeDate(run.Date)));
        text.Add(date);

        var title = new VisualElement();
        title.AddToClassList("history-run__title");
        string result = run.abandoned ? "HistoryAbandoned" : run.victory ? "HistoryVictory" : "HistoryDefeat";
        Label resultLabel = Text(Localization.UI(result), "history-run__result");
        resultLabel.AddToClassList(run.abandoned ? "history-run__result--abandoned" : run.victory ? "history-run__result--victory" : "history-run__result--defeat");
        title.Add(resultLabel);
        if (!string.IsNullOrEmpty(run.playerName)) title.Add(Text(run.playerName, "history-run__name"));
        text.Add(title);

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
        footer.Add(Replay(run));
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

    // "il y a 5 min", "il y a 2 h", "hier", "il y a 4 j", then the date
    public static string RelativeDate(DateTime date)
    {
        if (date == DateTime.MinValue) return "";
        TimeSpan since = DateTime.UtcNow - date.ToUniversalTime();
        if (since.TotalMinutes < 1) return Localization.UI("DateNow");
        if (since.TotalHours < 1) return Localization.UI("DateMinutes", (int)since.TotalMinutes);
        if (since.TotalDays < 1) return Localization.UI("DateHours", (int)since.TotalHours);
        int days = (DateTime.Now.Date - date.ToLocalTime().Date).Days;
        if (days <= 1) return Localization.UI("DateYesterday");
        if (days < 7) return Localization.UI("DateDays", days);
        return DateText(date);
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

    // Starts a run on the seed, unranked as a seed typed in the menu, in the run's edition; a note under it says so. A run going on
    // or suspended, or a run of another version (whose seed may play differently), asks for a second click first
    private VisualElement Replay(RunHistory.Run run)
    {
        var holder = new VisualElement();
        holder.AddToClassList("history-run__replay-holder");
        var button = new SlantedButton { key = "HistoryReplay", corners = Corners.TopLeft | Corners.BottomRight };
        button.AddToClassList("outline-button");
        button.AddToClassList("panel");
        button.AddToClassList("history-run__replay");
        holder.Add(button);

        bool otherEdition = !run.mixedEditions && Enum.TryParse(run.edition, out GameEdition edition) && edition != Edition.Current;
        var notes = new List<string> { Localization.UI("SeedUnranked") };
        if (otherEdition) notes.Add(string.Format(Localization.UI("HistoryReplayIn"), Localization.UI("Edition" + run.edition)));
        if (run.OtherVersion) notes.Add(string.Format(Localization.UI("HistoryOtherVersion"), run.version));
        holder.Add(Text(string.Join(" · ", notes), "history-run__replay-note"));

        // The run suspended is what the second click would lose
        var confirm = new SecondClick(button, runSuspended() ? "MenuConfirmAbandon" : "MenuConfirm");
        button.clicked += () => {
            if ((runSuspended() || run.OtherVersion) && !confirm.Confirm()) return;
            if (otherEdition && Enum.TryParse(run.edition, out GameEdition target))
                Edition.SwitchTo(target, () => GameFlow.StartRun(run.seed));
            else
                GameFlow.StartRun(run.seed);
        };
        return holder;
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
