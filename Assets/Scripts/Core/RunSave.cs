using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// A suspended run, written as the player goes from a room to the next (<see cref="Map"/>): the run's seed and where its random streams were (<see cref="GameRandom"/>), the rooms visited, the room entered and the side it was entered
/// from, the player's health and grid, the run's progress, the relics left lying in the rooms visited. The main menu's Continue loads it (<see cref="GameFlow.ContinueRun"/>):
/// the run goes on as the player entered that room. A new run or the run's end deletes it; a new run records the one it drops in
/// the <see cref="RunHistory"/>, abandoned
/// </summary>
public static class RunSave
{
    [Serializable]
    public class Data
    {
        public int version = Version;
        public int seed;
        // The seed was chosen: the run stays unranked
        public bool chosenSeed;
        // Where each stream of GameRandom was
        public List<long> randomStreams = new();
        // The commands of the run's journal (CommandLog) when it was written: a resumed run cuts its journal there
        public int commandCount;
        public Vector2Int room;
        public Direction enteredFrom;
        public List<Vector2Int> visitedRooms = new();
        public int health;
        public List<Item> items = new();
        public string playerName;
        public int score;
        public int visitedRoomCount;
        public List<string> killFamilies = new();
        public List<int> killCounts = new();
        public List<RunHistory.VariantKills> variantKills = new();
        // Seconds played so far, the pauses left out
        public float duration;
        // The edition changed during the run
        public bool mixedEditions;
        // The relics left lying in the rooms visited, laid again where they were when the rooms load
        public List<Relic> relics = new();
    }

    /// <summary>
    /// A relic left lying in a visited room: the room, its place in the room and the IDs of its artifacts
    /// </summary>
    [Serializable]
    public class Relic
    {
        public Vector2Int room;
        public Vector3 position;
        public List<string> artifacts = new();
    }

    /// <summary>
    /// An artifact of the player's grid: its ID, slot and rotation, in the order of the skills
    /// </summary>
    [Serializable]
    public class Item
    {
        public string artifact;
        public Vector2Int slot;
        public int rotation;
    }

    // A save of another version is dropped
    private const int Version = 2;
    private static string FilePath => Path.Combine(Application.persistentDataPath, "run.json");

    /// <summary>
    /// The save the run being loaded goes on from, null for a new run
    /// </summary>
    public static Data Resumed { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        Resumed = null;
    }

    public static bool Exists => SafeFile.Exists(FilePath);

    /// <summary>
    /// The suspended run as Continue would resume it, with when it was written; null if there is none or it can't be resumed
    /// </summary>
    public static (Data data, DateTime written)? Peek()
    {
        if (!Exists) return null;
        Data data = SafeFile.Read<Data>(FilePath, "Run save");
        if (data == null || data.version != Version) return null;
        try
        {
            return (data, File.GetLastWriteTime(FilePath));
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads the save for the run about to load: false if there is none or it can't be read (then deleted)
    /// </summary>
    public static bool Resume()
    {
        Resumed = null;
        if (!Exists) return false;
        Data data = SafeFile.Read<Data>(FilePath, "Run save");
        if (data != null && data.version == Version) Resumed = data;
        if (Resumed == null) Delete();
        return Resumed != null;
    }

    /// <summary>
    /// The next run is a new one
    /// </summary>
    public static void StartNew()
    {
        Resumed = null;
        // The run dropped stays in the history, abandoned
        if (Exists)
        {
            Data dropped = SafeFile.Read<Data>(FilePath, "Run save");
            if (dropped != null && dropped.version == Version) RunHistory.Record(RunHistory.Run.Abandoned(dropped));
        }
        Delete();
    }

    public static void Write(Data data) => SafeFile.Write(FilePath, JsonUtility.ToJson(data), "Run save");

    public static void Delete()
    {
        try
        {
            SafeFile.Delete(FilePath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Run save not deleted: " + exception.Message);
        }
    }
}
