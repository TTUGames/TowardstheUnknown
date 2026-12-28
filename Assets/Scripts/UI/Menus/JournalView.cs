using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Laconiq.UITK;
using Laconiq.Localization;

/// <summary>
/// The journal (Assets/UI/Menus/Journal.uxml), opened from the main menu and the pause: four pages behind tabs and the page
/// keys (<see cref="PageTabs"/>), the last runs (<see cref="RunHistoryView"/>), the bestiary and the artifacts
/// (<see cref="CompendiumView"/>), and the statistics of every run (<see cref="RunTotals"/>, <see cref="Discoveries"/>). It opens
/// on the page and at the scroll it was left at, and builds its pages again only when the language, the edition or the
/// discoveries changed. A tab with something new to it wears a dot; the page shown marks it seen. Both editions have it, the
/// Classic in its menus' look
/// </summary>
public class JournalView : IDisposable
{
    private const int HistoryPage = 0, BestiaryPage = 1, ArtifactsPage = 2, StatsPage = 3;
    private const string NewTabClassName = "options-tab--new";

    private readonly VisualElement root;
    private readonly PageTabs tabs;
    private readonly Button[] tabButtons;
    private readonly RunHistoryView history;
    private readonly CompendiumView compendium;
    private readonly ScrollView stats;
    private readonly Label count;
    private readonly Button close;
    private readonly CompendiumData data;
    private readonly UISounds sounds;
    private readonly GameObject soundEmitter;
    private bool shown;
    private bool dirty = true;

    public bool IsShown => shown;

    /// <param name="runGoingOn">A run is going on or suspended: replaying a seed drops it after a second click</param>
    public JournalView(VisualElement root, CompendiumData data, ArtifactCatalog catalog, RarityPalette palette, Func<bool> runGoingOn,
        Action back, UISounds sounds, GameObject soundEmitter)
    {
        this.root = root;
        this.data = data;
        this.sounds = sounds;
        this.soundEmitter = soundEmitter;
        tabButtons = new[] { "HistoryTab", "BestiaryTab", "ArtifactsTab", "StatsTab" }.Select(name => root.Q<Button>(name)).ToArray();
        var historyList = root.Q<ScrollView>("HistoryRuns");
        var bestiary = root.Q<ScrollView>("Bestiary");
        var artifacts = root.Q<ScrollView>("ArtifactList");
        stats = root.Q<ScrollView>("Stats");
        count = root.Q<Label>("JournalCount");
        history = new RunHistoryView(historyList, catalog, palette, runGoingOn);
        compendium = new CompendiumView(bestiary, artifacts, data, palette);
        tabs = new PageTabs(tabButtons, new VisualElement[] { historyList, bestiary, artifacts, stats }, root.Q<Label>("PreviousPageKey"), root.Q<Label>("NextPageKey"));
        tabs.Turned += OnTurned;
        foreach (Button tab in tabButtons) tab.Add(NewDot());
        close = root.Q<Button>("CloseJournal");
        close.clicked += back;

        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        Edition.Changed += OnEditionChanged;
        Discoveries.Discovered += OnDiscovered;
        Progress.Erased += Invalidate;
    }

    public void Dispose()
    {
        tabs.Listen(false);
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        Edition.Changed -= OnEditionChanged;
        Discoveries.Discovered -= OnDiscovered;
        Progress.Erased -= Invalidate;
    }

    private void OnLocaleChanged(Locale locale) => Invalidate();

    private void OnEditionChanged(GameEdition edition) => Invalidate();

    private void OnDiscovered(string id, bool enemy) => Invalidate();

    // Built again now if shown, else at the next opening
    private void Invalidate()
    {
        dirty = true;
        if (!shown) return;
        Refresh();
        ShowPage(tabs.Shown, false);
    }

    /// <summary>
    /// Opens it on the page it was left at (the history the first time), or closes it: the page keys work while it is open
    /// </summary>
    public void Show(bool open)
    {
        if (open == shown) return;
        shown = open;
        tabs.Listen(open);
        if (!open) return;
        if (dirty) Refresh();
        ShowPage(Math.Max(0, tabs.Shown), true);
    }

    private void Refresh()
    {
        dirty = false;
        history.Refresh();
        compendium.Refresh();
        RefreshStats();
    }

    private void OnTurned(int page)
    {
        // The original's menus turned no page: only the editions with the new UI sounds play one
        if (Edition.Profile.extraUISounds) sounds.buttonHover.Post(soundEmitter);
        ShowPage(page, false);
    }

    private void ShowPage(int page, bool focus)
    {
        tabs.Show(page);
        bool compendiumPage = page == BestiaryPage || page == ArtifactsPage;
        count.EnableInClassList("hidden", !compendiumPage);
        if (compendiumPage) count.text = compendium.Count(page == BestiaryPage);
        // The page shown marks its discoveries seen: their New badges go at the next build
        if (page == BestiaryPage && Discoveries.AnyNew) { Discoveries.MarkSeen(true); dirty = true; }
        if (page == ArtifactsPage && Discoveries.AnyNew) { Discoveries.MarkSeen(false); dirty = true; }
        tabButtons[BestiaryPage].EnableInClassList(NewTabClassName, data.enemies.Any(enemy => Discoveries.IsNewEnemy(enemy.id)));
        tabButtons[ArtifactsPage].EnableInClassList(NewTabClassName, data.artifacts != null && data.artifacts.artifacts.Any(artifact => artifact != null && Discoveries.IsNewArtifact(artifact.name)));
        if (focus) Focus(page);
    }

    // The page's first replay button or entry, as soon as it is shown; the back button on an empty page
    private void Focus(int page)
    {
        float until = Time.unscaledTime + 1;
        bool done = false;
        root.schedule.Execute(() => {
            VisualElement target = page == HistoryPage ? history.FirstReplay
                : page == StatsPage ? null
                : root.Q<ScrollView>(page == BestiaryPage ? "Bestiary" : "ArtifactList").Q(className: "compendium-entry");
            target ??= close;
            if (!target.IsShown()) return;
            target.Focus();
            done = true;
        }).Every(0).Until(() => done || Time.unscaledTime > until);
    }

    // The totals of every run, the discoveries and the enemies defeated the most
    private void RefreshStats()
    {
        stats.Clear();
        int runs = RunTotals.Runs;
        Row("StatsRuns", runs.ToString());
        Row("StatsVictories", RunTotals.Victories.ToString());
        Row("StatsDefeats", RunTotals.Defeats.ToString());
        Row("StatsAbandoned", RunTotals.Abandoned.ToString());
        Row("StatsWinRate", runs > 0 ? $"{Mathf.RoundToInt(100f * RunTotals.Victories / runs)} %" : "–");
        Row("StatsTime", Hours(RunTotals.Seconds));
        Row("StatsFastest", RunTotals.FastestVictory > 0 ? Localization.Clock(RunTotals.FastestVictory) : "–");
        Row("StatsBestScore", RunStats.BestScore > 0 ? Localization.Stat(RunStats.BestScore) : "–");
        Row("StatsRooms", Localization.Number(RunTotals.Rooms));
        Row("StatsKills", Localization.Number(RunTotals.Kills));
        Row("CompendiumBestiary", compendium.Count(true));
        Row("CompendiumArtifacts", compendium.Count(false));
        IEnumerable<string> most = data.enemies.Where(enemy => enemy != null && Discoveries.Defeats(enemy.id) > 0)
            .OrderByDescending(enemy => Discoveries.Defeats(enemy.id)).Take(3)
            .Select(enemy => $"{Localization.Entity(enemy.id)} ×{Localization.Number(Discoveries.Defeats(enemy.id))}");
        string mostText = string.Join(", ", most);
        Row("StatsMostDefeated", mostText.Length > 0 ? mostText : "–");
    }

    private void Row(string key, string value)
    {
        var row = new VisualElement { focusable = true, tabIndex = 0 };
        row.AddToClassList("journal-stat");
        var name = new Label(Localization.UI(key));
        name.AddToClassList("journal-stat__name");
        var text = new Label(value);
        text.AddToClassList("journal-stat__value");
        row.Add(name);
        row.Add(text);
        stats.Add(row);
    }

    /// <summary>
    /// The dot of a button with something new behind it, shown by its --new class (Menus.uss)
    /// </summary>
    public static VisualElement NewDot()
    {
        var dot = new VisualElement { pickingMode = PickingMode.Ignore };
        dot.AddToClassList("new-dot");
        return dot;
    }

    // "3 h 07" past an hour, "4:07" below
    private static string Hours(float seconds)
    {
        if (seconds < 3600) return Localization.Clock(seconds);
        int minutes = (int)seconds / 60;
        return $"{minutes / 60} h {minutes % 60:00}";
    }
}
