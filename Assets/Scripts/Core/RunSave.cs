using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Laconiq.Core;
using Laconiq.Save;

/// <summary>
/// A suspended run, written as the player goes from a room to the next (<see cref="Map"/>) in <c>Saves/run.save</c> of the game's data
/// folder (a <see cref="SaveStore{TData}"/> of com.laconiq.save: replaced at once, the previous one kept as its backup): the run's seed and where its random streams were (<see cref="GameRandom"/>), the rooms visited, the room entered and the side it was entered
/// from, the player's health and grid, the run's progress, the relics left lying in the rooms visited. The main menu's Continue loads it (<see cref="GameFlow.ContinueRun"/>):
/// the run goes on as the player entered that room. A new run or the run's end deletes it; a new run records the one it drops in
/// the <see cref="RunHistory"/>, abandoned
/// </summary>
public static class RunSave
{
    [Serializable]
    public class Data
    {
        public int seed;
        // The seed was chosen: the run stays unranked
        public bool chosenSeed;
        // Where each stream of GameRandom was
        public List<RandomStreams.StreamState> randomStreams = new();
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

    // The format of Data, in the file's header: a save of another version is dropped
    private const int Version = 3;
    private const string Slot = "run";
    // The file of the versions before com.laconiq.save, whose runs can't go on (their seed gave another map): removed
    private static string LegacyPath => Path.Combine(Application.persistentDataPath, "run.json");
    private static SaveStore<Data> store;

    // Made on first use, on the main thread. It has one slot: no last slot to remember
    private static SaveStore<Data> Store
    {
        get
        {
            if (store != null) return store;
            store = new SaveStore<Data>(Version) { LastSlotKey = null };
            if (SafeFile.Exists(LegacyPath)) SafeFile.Delete(LegacyPath);
            return store;
        }
    }

    /// <summary>
    /// The save the run being loaded goes on from, null for a new run
    /// </summary>
    public static Data Resumed { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        Resumed = null;
        store = null;
    }

    // The save, null if there is none, it can't be read (nor its backup) or is of another version
    private static Data Read() => Store.TryRead(Slot, out Data data) ? data : null;

    public static bool Exists => Store.Exists(Slot);

    /// <summary>
    /// The suspended run as Continue would resume it, with when it was written; null if there is none or it can't be resumed
    /// </summary>
    public static (Data data, DateTime written)? Peek()
    {
        Data data = Read();
        if (data == null) return null;
        return (data, SaveFiles.Info(Store.Folder, Slot).SavedAt);
    }

    /// <summary>
    /// Reads the save for the run about to load: false if there is none or it can't be read (then deleted)
    /// </summary>
    public static bool Resume()
    {
        Resumed = Read();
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
        Data dropped = Read();
        if (dropped != null) RunHistory.Record(RunHistory.Run.Abandoned(dropped));
        Delete();
    }

    // At once, not in the background: the game may be quit right after
    public static void Write(Data data) => Store.Write(Slot, data);

    public static void Delete()
    {
        try
        {
            Store.Delete(Slot);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Run save not deleted: " + exception.Message);
        }
    }
}
