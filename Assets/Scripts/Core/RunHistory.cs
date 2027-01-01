using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Laconiq.Core;
using Laconiq.Save;

/// <summary>
/// The last runs played to their end, the latest first, in <c>Saves/runs.save</c> of the game's data folder (a
/// <see cref="SaveStore{TData}"/> of com.laconiq.save, which Steam Auto-Cloud can sync as <c>settings.json</c>): what the results showed of each, for the main menu's history.
/// <see cref="RunStats"/> records a randomly generated run as it ends, <see cref="RunSave.StartNew"/> a suspended one dropped
/// (abandoned); the test maps are left out. The editor keeps its own file. Past <see cref="MaxRuns"/>, the oldest runs go,
/// except the best ranked one and the first victory (<see cref="Best"/>, <see cref="FirstVictory"/>). Each run recorded adds to
/// the <see cref="RunTotals"/>
/// </summary>
public static class RunHistory
{
    /// <summary>
    /// The runs kept, the older ones dropped
    /// </summary>
    public const int MaxRuns = 20;

    /// <summary>
    /// A run as it ended: what the results showed of it
    /// </summary>
    [Serializable]
    public class Run
    {
        // When it ended, in UTC (ISO 8601, round trip)
        public string date;
        // The GameEdition it was played in, the last one if it changed during the run (mixedEditions)
        public string edition;
        public bool mixedEditions;
        public bool victory;
        // Dropped for a new run before its end: neither a victory nor a defeat
        public bool abandoned;
        // The game's version (Application.version): a seed may play differently in another
        public string version;
        // The character's name (RunStats.PlayerName)
        public string playerName;
        public int score;
        // The score beat the best of the ranked runs
        public bool newBest;
        public bool ranked;
        public int seed;
        // Seconds played, the pauses left out
        public float duration;
        public int rooms;
        public int killCount;
        // The kills by kill family (an EntityData ID), in the order they came
        public List<string> killFamilies = new();
        public List<int> killCounts = new();
        // Among them, the kills of an ID other than its family's (the Great Kameiko among the Kameiko)
        public List<VariantKills> variantKills = new();
        // The EntityData ID that dealt the fatal blow, empty if none
        public string killedBy;
        // The player's grid at the end
        public List<RunSave.Item> items = new();

        public DateTime Date => DateTime.TryParse(date, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime value) ? value : DateTime.MinValue;

        /// <summary>
        /// The run being played, as it ends
        /// </summary>
        public static Run Of(RunStats stats, bool victory, bool newBest)
        {
            Map map = GameScene.Map;
            var data = new RunSave.Data
            {
                seed = map != null ? map.Seed : 0,
                items = GameScene.Player != null ? CommandLog.Snapshot() : new List<RunSave.Item>(),
            };
            stats.Save(data);
            Run run = From(data);
            run.victory = victory;
            run.newBest = newBest;
            run.ranked = map != null && map.IsRanked;
            run.killedBy = !victory && stats.LastHitBy != null ? stats.LastHitBy.ID : "";
            return run;
        }

        /// <summary>
        /// A suspended run dropped for a new one, as its save left it
        /// </summary>
        public static Run Abandoned(RunSave.Data save)
        {
            Run run = From(save);
            run.abandoned = true;
            run.ranked = !save.chosenSeed;
            return run;
        }

        // The progress of a run, as saved, ending now
        private static Run From(RunSave.Data save) => new Run
        {
            date = DateTime.UtcNow.ToString("o"),
            edition = Edition.Current.ToString(),
            mixedEditions = save.mixedEditions,
            version = BuildInfo.Version,
            playerName = save.playerName,
            score = save.score,
            seed = save.seed,
            duration = save.duration,
            rooms = save.visitedRoomCount,
            killCount = save.killCounts.Sum(),
            killFamilies = save.killFamilies,
            killCounts = save.killCounts,
            variantKills = save.variantKills,
            killedBy = "",
            items = save.items,
        };

        /// <summary>
        /// The edition's name, "Mixed" if the run changed edition (UI keys Edition&lt;GameEdition&gt;, EditionMixed)
        /// </summary>
        public string EditionName => Localization.UI(mixedEditions ? "EditionMixed" : "Edition" + edition);

        /// <summary>
        /// Played in another version of the game than this one (a CI build of the same version is not another one)
        /// </summary>
        public bool OtherVersion => !string.IsNullOrEmpty(version) && version != BuildInfo.Version;

        // "Kameiko ×5 dont Grand Kameiko ×2": a family's kills, and those of its variants among them
        private string FamilyKills(string family, int count)
        {
            string variants = string.Join(", ", variantKills.Where(variant => variant.family == family)
                .Select(variant => $"{Localization.Entity(variant.id)} ×{variant.count}"));
            return $"{Localization.Entity(family)} ×{count}" + (variants.Length > 0 ? " " + string.Format(Localization.UI("ResultsKillsAmong"), variants) : "");
        }

        /// <summary>
        /// The run in a few lines: its length, the rooms crossed, the enemies defeated by family, what dealt the fatal blow, and
        /// the edition it was played in if asked (UI keys ResultsDuration, ResultsRooms, ResultsKills, ResultsKilledBy, ResultsEdition)
        /// </summary>
        public List<string> SummaryLines(bool withEdition)
        {
            var lines = new List<string>
            {
                string.Format(Localization.UI("ResultsDuration"), Localization.Clock(duration)),
                string.Format(Localization.UI("ResultsRooms"), rooms),
            };
            string families = string.Join(", ", killFamilies.Zip(killCounts, FamilyKills));
            lines.Add(string.Format(Localization.UI("ResultsKills"), killCount) + (families.Length > 0 ? $" ({families})" : ""));
            if (!string.IsNullOrEmpty(killedBy)) lines.Add(string.Format(Localization.UI("ResultsKilledBy"), Localization.Entity(killedBy)));
            if (withEdition) lines.Add(string.Format(Localization.UI("ResultsEdition"), EditionName));
            return lines;
        }
    }

    /// <summary>
    /// The kills of an enemy ID counted in another's family
    /// </summary>
    [Serializable]
    public class VariantKills
    {
        public string family;
        public string id;
        public int count;
    }

    [Serializable]
    private class Data
    {
        public List<Run> runs = new();
    }

    // The file of the versions before com.laconiq.save, with its version in the data
    [Serializable]
    private class LegacyData
    {
        public int version;
        public List<Run> runs = new();
    }

    // The format of Data, in the file's header: a file of another version is not read
    private const int Version = 1;
    private static List<Run> runs;
    private static SaveStore<Data> store;

    // The editor keeps its own history, as Prefs its own settings
    private static string Slot => Application.isEditor ? "runs-editor" : "runs";
    private static string LegacyPath => Path.Combine(Application.persistentDataPath, Application.isEditor ? "runs-editor.json" : "runs.json");

    // Made on first use, on the main thread. It has one slot: no last slot to remember
    private static SaveStore<Data> Store => store ??= new SaveStore<Data>(Version) { LastSlotKey = null };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        runs = null;
        store = null;
    }

    /// <summary>
    /// The runs kept, the latest first
    /// </summary>
    public static IReadOnlyList<Run> Runs => Loaded();

    /// <summary>
    /// Forgets every run (<see cref="Progress.Erase"/>)
    /// </summary>
    public static void Clear()
    {
        runs = new List<Run>();
        try
        {
            Store.Delete(Slot);
            // Not taken over again at the next launch
            if (SafeFile.Exists(LegacyPath)) SafeFile.Delete(LegacyPath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Run history not deleted: " + exception.Message);
        }
    }

    /// <summary>
    /// Adds a run that ended, first, and writes the file
    /// </summary>
    public static void Record(Run run)
    {
        List<Run> list = Loaded();
        RunTotals.Add(run);
        list.Insert(0, run);
        // The oldest go first, the best and the first victory stay
        for (int i = list.Count - 1; list.Count > MaxRuns && i >= 0; i--)
            if (list[i] != Best && list[i] != FirstVictory) list.RemoveAt(i);
        Store.Write(Slot, new Data { runs = list });
        // The totals
        Prefs.Save();
    }

    /// <summary>
    /// The ranked run of the best score, null if none
    /// </summary>
    public static Run Best => Loaded().Where(run => run.ranked && !run.abandoned && run.score > 0).OrderByDescending(run => run.score).FirstOrDefault();

    /// <summary>
    /// The oldest victory kept, null if none
    /// </summary>
    public static Run FirstVictory => Loaded().LastOrDefault(run => run.victory);

    private static List<Run> Loaded()
    {
        if (runs != null) return runs;
        if (!Store.Exists(Slot)) TakeOverLegacy();
        runs = Store.TryRead(Slot, out Data data) && data.runs != null ? data.runs : new List<Run>();
        return runs;
    }

    // The history of the versions before com.laconiq.save (runs.json), written once into the store, then kept aside
    private static void TakeOverLegacy()
    {
        if (!SafeFile.Exists(LegacyPath)) return;
        LegacyData legacy = SafeFile.Read<LegacyData>(LegacyPath, "Run history");
        if (legacy == null || legacy.version != Version || legacy.runs == null) return;
        if (!Store.Write(Slot, new Data { runs = legacy.runs })) return;
        SafeFile.Keep(LegacyPath, "old");
        SafeFile.Delete(LegacyPath);
    }
}
