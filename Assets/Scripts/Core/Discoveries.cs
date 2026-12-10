using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// What the player has met over the runs, for the main menu's compendium: the enemies met (by <c>EntityData</c> ID), how many
/// of each were defeated in all, and the artifacts held (by <c>ArtifactData</c> ID). Kept in <see cref="Prefs"/> (keys
/// DiscoveredEnemies and DiscoveredArtifacts, lists of IDs, and Defeated.&lt;ID&gt;); <see cref="DiscoveryTracker"/> fills it
/// from the game events of the random runs. <see cref="Prefs.Save"/> writes them.
/// The journal marks what it has shown (SeenEnemies, SeenArtifacts): the others are new to it. The first read catches up the
/// runs played before the compendium existed from the <see cref="RunHistory"/> (their grids, kills and fatal blows)
/// </summary>
public static class Discoveries
{
    private const string EnemiesKey = "DiscoveredEnemies";
    private const string ArtifactsKey = "DiscoveredArtifacts";
    private const string DefeatsPrefix = "Defeated.";
    private const string SeenEnemiesKey = "SeenEnemies";
    private const string SeenArtifactsKey = "SeenArtifacts";
    private const string CaughtUpKey = "DiscoveriesCaughtUp";
    private const string GlimpsedKey = "GlimpsedArtifacts";
    private const char Separator = ',';

    private static HashSet<string> enemies, artifacts, seenEnemies, seenArtifacts, glimpsed;
    private static readonly List<(string id, bool enemy)> runFinds = new();

    /// <summary>
    /// A first discovery: its ID, and whether it is an enemy (else an artifact)
    /// </summary>
    public static event System.Action<string, bool> Discovered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        enemies = null;
        artifacts = null;
        seenEnemies = null;
        seenArtifacts = null;
        glimpsed = null;
        runFinds.Clear();
        Discovered = null;
    }

    public static bool HasEnemy(string id) => Enemies.Contains(id);

    public static bool HasArtifact(string id) => Artifacts.Contains(id);

    /// <summary>
    /// Seen in a chest, held or not: the journal shows its piece and name, its effects once held
    /// </summary>
    public static bool HasGlimpsed(string id) => HasArtifact(id) || Read(ref glimpsed, GlimpsedKey).Contains(id);

    /// <summary>
    /// Notes an artifact seen in a chest opened
    /// </summary>
    public static void GlimpseArtifact(string id) => Add(ref glimpsed, GlimpsedKey, id);

    /// <summary>
    /// Discovered, and not shown by the journal yet
    /// </summary>
    public static bool IsNewEnemy(string id) => HasEnemy(id) && !Read(ref seenEnemies, SeenEnemiesKey).Contains(id);

    public static bool IsNewArtifact(string id) => HasArtifact(id) && !Read(ref seenArtifacts, SeenArtifactsKey).Contains(id);

    /// <summary>
    /// Something discovered is new to the journal
    /// </summary>
    public static bool AnyNew => Enemies.Any(IsNewEnemy) || Artifacts.Any(IsNewArtifact);

    /// <summary>
    /// The journal showed the discoveries of a page: they are new no more
    /// </summary>
    public static void MarkSeen(bool enemyPage)
    {
        if (enemyPage) foreach (string id in Enemies.ToList()) Add(ref seenEnemies, SeenEnemiesKey, id);
        else foreach (string id in Artifacts.ToList()) Add(ref seenArtifacts, SeenArtifactsKey, id);
    }

    /// <summary>
    /// The first discoveries of the run being played, in their order: cleared by <see cref="StartRun"/>
    /// </summary>
    public static IReadOnlyList<(string id, bool enemy)> RunFinds => runFinds;

    public static void StartRun() => runFinds.Clear();

    /// <summary>
    /// Forgets every discovery, defeat and seen mark (<see cref="Progress.Erase"/>); the history being cleared too, nothing to catch up
    /// </summary>
    public static void Clear()
    {
        foreach (string key in new[] { EnemiesKey, ArtifactsKey, SeenEnemiesKey, SeenArtifactsKey, GlimpsedKey }) Prefs.DeleteKey(key);
        Prefs.DeleteKeys(DefeatsPrefix);
        Prefs.SetInt(CaughtUpKey, 1);
        enemies = artifacts = seenEnemies = seenArtifacts = glimpsed = null;
        runFinds.Clear();
    }

    private static HashSet<string> Enemies => CaughtUp(Read(ref enemies, EnemiesKey));

    private static HashSet<string> Artifacts
    {
        get
        {
            Read(ref enemies, EnemiesKey);
            CaughtUp(enemies);
            return Read(ref artifacts, ArtifactsKey);
        }
    }

    // Once: the runs of the history played before the compendium, their grids, kills and fatal blows
    private static HashSet<string> CaughtUp(HashSet<string> set)
    {
        if (Prefs.GetInt(CaughtUpKey, 0) != 0) return set;
        Prefs.SetInt(CaughtUpKey, 1);
        foreach (RunHistory.Run run in RunHistory.Runs)
        {
            foreach (RunSave.Item item in run.items) Add(ref artifacts, ArtifactsKey, item.artifact);
            foreach (string family in run.killFamilies) Add(ref enemies, EnemiesKey, family);
            Add(ref enemies, EnemiesKey, run.killedBy);
        }
        return set;
    }

    /// <summary>
    /// The enemies of an ID defeated over every run
    /// </summary>
    public static int Defeats(string id) => Prefs.GetInt(DefeatsPrefix + id, 0);

    /// <summary>
    /// Notes an enemy met: true the first time
    /// </summary>
    public static bool DiscoverEnemy(string id) => Find(Add(ref enemies, EnemiesKey, id), id, true);

    /// <summary>
    /// Notes an artifact held: true the first time
    /// </summary>
    public static bool DiscoverArtifact(string id) => Find(Add(ref artifacts, ArtifactsKey, id), id, false);

    private static bool Find(bool first, string id, bool enemy)
    {
        if (!first) return false;
        runFinds.Add((id, enemy));
        Discovered?.Invoke(id, enemy);
        return true;
    }

    public static void AddDefeat(string id) => Prefs.SetInt(DefeatsPrefix + id, Defeats(id) + 1);

    private static HashSet<string> Read(ref HashSet<string> set, string key)
    {
        if (set != null) return set;
        set = new HashSet<string>();
        foreach (string id in Prefs.GetString(key, "").Split(Separator))
            if (id.Length > 0) set.Add(id);
        return set;
    }

    private static bool Add(ref HashSet<string> set, string key, string id)
    {
        if (string.IsNullOrEmpty(id) || !Read(ref set, key).Add(id)) return false;
        Prefs.SetString(key, string.Join(Separator, set));
        return true;
    }
}
