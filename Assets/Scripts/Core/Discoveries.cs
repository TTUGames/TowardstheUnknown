using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the player has met over the runs, for the main menu's compendium: the enemies met (by <c>EntityData</c> ID), how many
/// of each were defeated in all, and the artifacts held (by <c>ArtifactData</c> ID). Kept in <see cref="Prefs"/> (keys
/// DiscoveredEnemies and DiscoveredArtifacts, lists of IDs, and Defeated.&lt;ID&gt;); <see cref="DiscoveryTracker"/> fills it
/// from the game events of the random runs. <see cref="Prefs.Save"/> writes them
/// </summary>
public static class Discoveries
{
    private const string EnemiesKey = "DiscoveredEnemies";
    private const string ArtifactsKey = "DiscoveredArtifacts";
    private const string DefeatsPrefix = "Defeated.";
    private const char Separator = ',';

    private static HashSet<string> enemies, artifacts;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        enemies = null;
        artifacts = null;
    }

    public static bool HasEnemy(string id) => Read(ref enemies, EnemiesKey).Contains(id);

    public static bool HasArtifact(string id) => Read(ref artifacts, ArtifactsKey).Contains(id);

    /// <summary>
    /// The enemies of an ID defeated over every run
    /// </summary>
    public static int Defeats(string id) => Prefs.GetInt(DefeatsPrefix + id, 0);

    /// <summary>
    /// Notes an enemy met: true the first time
    /// </summary>
    public static bool DiscoverEnemy(string id) => Add(ref enemies, EnemiesKey, id);

    /// <summary>
    /// Notes an artifact held: true the first time
    /// </summary>
    public static bool DiscoverArtifact(string id) => Add(ref artifacts, ArtifactsKey, id);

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
