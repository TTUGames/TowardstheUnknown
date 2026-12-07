using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// The last runs played to their end, the latest first, in <c>runs.json</c> of the game's data folder (next to
/// <c>settings.json</c>, which Steam Auto-Cloud can sync too): what the results showed of each, for the main menu's history.
/// <see cref="RunStats"/> records a randomly generated run as it ends; the test maps are left out. The editor keeps its own file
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
        // The GameEdition it was played in
        public string edition;
        public bool victory;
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
            return new Run
            {
                date = DateTime.UtcNow.ToString("o"),
                edition = Edition.Current.ToString(),
                victory = victory,
                score = stats.Score,
                newBest = newBest,
                ranked = map != null && map.IsRanked,
                seed = map != null ? map.Seed : 0,
                duration = stats.Duration,
                rooms = stats.VisitedRoomCount,
                killCount = stats.KillCount,
                killFamilies = stats.Kills.Keys.ToList(),
                killCounts = stats.Kills.Values.ToList(),
                killedBy = !victory && stats.LastHitBy != null ? stats.LastHitBy.ID : "",
                items = GameScene.Player != null ? CommandLog.Snapshot() : new List<RunSave.Item>(),
            };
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
            string families = string.Join(", ", killFamilies.Zip(killCounts, (family, count) => $"{Localization.Entity(family)} ×{count}"));
            lines.Add(string.Format(Localization.UI("ResultsKills"), killCount) + (families.Length > 0 ? $" ({families})" : ""));
            if (!string.IsNullOrEmpty(killedBy)) lines.Add(string.Format(Localization.UI("ResultsKilledBy"), Localization.Entity(killedBy)));
            if (withEdition) lines.Add(string.Format(Localization.UI("ResultsEdition"), Localization.UI("Edition" + edition)));
            return lines;
        }
    }

    [Serializable]
    private class Data
    {
        public int version = Version;
        public List<Run> runs = new();
    }

    // A file of another version is dropped
    private const int Version = 1;
    private static List<Run> runs;

    private static string FilePath => Path.Combine(Application.persistentDataPath, Application.isEditor ? "runs-editor.json" : "runs.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        runs = null;
    }

    /// <summary>
    /// The runs kept, the latest first
    /// </summary>
    public static IReadOnlyList<Run> Runs => Loaded();

    /// <summary>
    /// Adds a run that ended, first, and writes the file
    /// </summary>
    public static void Record(Run run)
    {
        List<Run> list = Loaded();
        list.Insert(0, run);
        if (list.Count > MaxRuns) list.RemoveRange(MaxRuns, list.Count - MaxRuns);
        SafeFile.Write(FilePath, JsonUtility.ToJson(new Data { runs = list }), "Run history");
    }

    private static List<Run> Loaded()
    {
        if (runs != null) return runs;
        Data data = File.Exists(FilePath) ? SafeFile.Read<Data>(FilePath, "Run history") : null;
        runs = data != null && data.version == Version && data.runs != null ? data.runs : new List<Run>();
        return runs;
    }
}
