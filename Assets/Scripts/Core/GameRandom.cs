using System.Collections.Generic;
using Laconiq.Core;
using UnityEngine;

/// <summary>
/// The run's randomness: every gameplay draw comes from one of its streams, derived from the run's seed, so that a run
/// replays the same from its seed and the player's inputs (map, loot, damage rolls, the AI's choices). Each domain has its
/// own stream: a damage roll more doesn't shift the loot that follows. The cosmetic draws (grass, wind, blood, fidgets) stay
/// on <see cref="Random"/> and never touch these. The streams are com.laconiq.core's <see cref="RandomStreams"/>. <see cref="Map"/> seeds it as
/// it wakes, before generating; a suspended run (<see cref="RunSave"/>) restores the streams where they were
/// </summary>
public static class GameRandom
{
    private const string MapStream = "Map", LootStream = "Loot", CombatStream = "Combat", AIStream = "AI", RunStream = "Run";

    // The run's streams (com.laconiq.core), each derived from the seed by its name
    private static RandomStreams streams;

    /// <summary>
    /// The run's seed, never 0
    /// </summary>
    public static int Seed => streams.Seed;

    /// <summary>
    /// The seed was chosen (by the player at launch, a test, the generator's seed field) rather than drawn: the run is
    /// replayable at will, so it doesn't count for the scores (<see cref="global::Map.IsRanked"/>)
    /// </summary>
    public static bool Chosen { get; private set; }

    /// <summary>
    /// The map's layout and the rooms and layouts picked
    /// </summary>
    public static RandomStream Map => streams[MapStream];

    /// <summary>
    /// The artifacts of the chests and rewards
    /// </summary>
    public static RandomStream Loot => streams[LootStream];

    /// <summary>
    /// The damage rolls
    /// </summary>
    public static RandomStream Combat => streams[CombatStream];

    /// <summary>
    /// The enemies' choices (Drareg's first patterns)
    /// </summary>
    public static RandomStream AI => streams[AIStream];

    /// <summary>
    /// The rest of the run (the player's name)
    /// </summary>
    public static RandomStream Run => streams[RunStream];

    // A seed asked for the next run (a test, a seed chosen at launch); 0 draws one
    private static int requested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        requested = 0;
        Begin(0);
    }

    static GameRandom() => Begin(0);

    /// <summary>
    /// The next run (<see cref="Begin"/> with no seed of its own) uses this seed
    /// </summary>
    public static void Request(int seed) => requested = seed;

    /// <summary>
    /// Starts the run's streams from <paramref name="seed"/>; 0 takes the requested seed, or draws a new one
    /// </summary>
    /// <param name="chosen">The seed given was chosen (<see cref="Chosen"/>); a requested one always is</param>
    public static void Begin(int seed, bool chosen = false) {
        if (seed == 0 && requested != 0) {
            seed = requested;
            chosen = true;
        }
        requested = 0;
        // A seed of 0 is drawn by the streams: never a chosen one
        Chosen = chosen && seed != 0;
        streams = new RandomStreams(seed);
    }

    /// <summary>
    /// A seed of its own for one thing of the run (a room at a position), stable whatever was drawn before
    /// </summary>
    public static int Derive(int key, int salt = 0) => streams.Derive(key, salt);

    /// <summary>
    /// Where each stream is, to save and restore (<see cref="RunSave"/>): all five, in a fixed order, drawn from or not
    /// </summary>
    public static List<RandomStreams.StreamState> Save() {
        var states = new List<RandomStreams.StreamState>();
        foreach (string name in new[] { MapStream, LootStream, CombatStream, AIStream, RunStream })
            states.Add(new RandomStreams.StreamState { name = name, state = (long)streams[name].State });
        return states;
    }

    /// <summary>
    /// Puts the streams back where <see cref="Save"/> found them
    /// </summary>
    public static void Restore(List<RandomStreams.StreamState> states) => streams.Restore(states);
}
