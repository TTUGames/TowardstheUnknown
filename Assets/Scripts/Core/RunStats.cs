using System.Collections.Generic;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// The run's progress shown on the character sheet, the pause and the results: the player's name, kills, visited rooms,
/// score, time played and the enemy that dealt the player's last hit.
/// Counted from the game events: gameplay never writes to it. A random run's end is recorded in the <see cref="RunHistory"/>
/// </summary>
public class RunStats : MonoBehaviour
{
    [SerializeField] private List<string> playerNames = new List<string>();

    // By ID of the kill family
    private readonly Dictionary<string, int> kills = new Dictionary<string, int>();
    private readonly List<RunHistory.VariantKills> variantKills = new();

    public string PlayerName { get; private set; }
    public int KillCount { get; private set; }
    public int VisitedRoomCount { get; private set; }
    public int Score { get; private set; }

    // When the run started, in game time: the pause, which stops it, is left out
    private float startTime;

    /// <summary>
    /// The kills by ID of the kill family
    /// </summary>
    public IReadOnlyDictionary<string, int> Kills => kills;

    /// <summary>
    /// Among the kills, those of an ID other than its family's (the Great Kameiko among the Kameiko)
    /// </summary>
    public IReadOnlyList<RunHistory.VariantKills> VariantKills => variantKills;

    /// <summary>
    /// Seconds played since the run started, the pauses left out, frozen at the run's end
    /// </summary>
    public float Duration => (ended ? endTime : Time.time) - startTime;

    /// <summary>
    /// The entity whose turn it was when the player last lost health: the one that killed it, after a defeat; null if none
    /// </summary>
    public EntityData LastHitBy { get; private set; }

    private float endTime;
    private bool ended;

    /// <summary>
    /// The edition changed during the run (F2, the options): the history says it was played in both
    /// </summary>
    public bool MixedEditions { get; private set; }

    /// <summary>
    /// Raised once a kill or a visited room is counted
    /// </summary>
    public event System.Action Changed;

    private void Awake()
    {
        startTime = Time.time;
        if (RunSave.Resumed != null) Restore(RunSave.Resumed);
    }

    // Once the map has started the run's randomness (GameRandom), in its Awake
    private void Start()
    {
        if (string.IsNullOrEmpty(PlayerName)) PlayerName = GameRandom.Run.Pick(playerNames);
    }

    /// <summary>
    /// Writes the progress into a run's save
    /// </summary>
    public void Save(RunSave.Data save)
    {
        save.playerName = PlayerName;
        save.score = Score;
        save.visitedRoomCount = VisitedRoomCount;
        save.duration = Duration;
        save.mixedEditions = MixedEditions;
        foreach (KeyValuePair<string, int> kill in kills)
        {
            save.killFamilies.Add(kill.Key);
            save.killCounts.Add(kill.Value);
        }
        foreach (RunHistory.VariantKills variant in variantKills)
            save.variantKills.Add(new RunHistory.VariantKills { family = variant.family, id = variant.id, count = variant.count });
    }

    // A suspended run's progress
    private void Restore(RunSave.Data save)
    {
        if (!string.IsNullOrEmpty(save.playerName)) PlayerName = save.playerName;
        Score = save.score;
        VisitedRoomCount = save.visitedRoomCount;
        // The time played before the suspension goes on
        startTime -= save.duration;
        MixedEditions = save.mixedEditions;
        for (int i = 0; i < save.killFamilies.Count && i < save.killCounts.Count; i++)
        {
            kills[save.killFamilies[i]] = save.killCounts[i];
            KillCount += save.killCounts[i];
        }
        foreach (RunHistory.VariantKills variant in save.variantKills)
            variantKills.Add(new RunHistory.VariantKills { family = variant.family, id = variant.id, count = variant.count });
    }

    private void OnEnable()
    {
        GameEvents.EntityDied += OnEntityDied;
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.DamageTaken += OnDamageTaken;
        GameEvents.RunEnded += OnRunEnded;
        Edition.Changed += OnEditionChanged;
    }

    private void OnEditionChanged(GameEdition edition)
    {
        if (!ended) MixedEditions = true;
    }

    private void OnDisable()
    {
        Edition.Changed -= OnEditionChanged;
        GameEvents.EntityDied -= OnEntityDied;
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.DamageTaken -= OnDamageTaken;
        GameEvents.RunEnded -= OnRunEnded;
    }

    private void OnDamageTaken(EntityStats entity, int damage, int healthLost)
    {
        if (entity.type != EntityType.PLAYER || healthLost <= 0) return;
        EntityTurn attacker = TurnSystem.Instance != null ? TurnSystem.Instance.Current : null;
        if (attacker != null && attacker.TryGetComponent(out EntityStats stats) && stats != entity) LastHitBy = stats.Data;
    }

    private void OnRunEnded(bool isVictory)
    {
        if (ended) return;
        ended = true;
        endTime = Time.time;
        (int _, bool beaten) = RecordBest();
        // The main menu's history keeps the real runs, not the test maps'
        if (GameScene.Map != null && GameScene.Map.IsRandomRun) RunHistory.Record(RunHistory.Run.Of(this, isVictory, beaten));
    }

    // The best score of the random runs, kept on this computer
    private const string BestScoreKey = "BestScore";
    // The best score before this run, once the run ended
    private int? bestBefore;

    /// <summary>
    /// The best score of the random runs played on this computer, 0 if none
    /// </summary>
    public static int BestScore => Prefs.GetInt(BestScoreKey, 0);

    public static void ClearBestScore() => Prefs.DeleteKey(BestScoreKey);

    /// <summary>
    /// The best score before this run, and whether this run beat it; once, at the end of the run, a ranked run's higher score
    /// becomes the best (the tests' fixed maps and the chosen seeds don't count, <see cref="Map.IsRanked"/>)
    /// </summary>
    public (int before, bool beaten) RecordBest()
    {
        bool counts = GameScene.Map != null && GameScene.Map.IsRanked;
        if (bestBefore == null)
        {
            bestBefore = BestScore;
            if (counts && Score > bestBefore)
            {
                Prefs.SetInt(BestScoreKey, Score);
                Prefs.Save();
            }
        }
        return (bestBefore.Value, counts && Score > bestBefore.Value);
    }

    private void OnEntityDied(EntityStats entity)
    {
        Score += entity.Data.score;
        if (entity is EnemyStats)
        {
            string family = entity.Data.KillFamily.ID;
            kills[family] = KillsOf(family) + 1;
            if (entity.ID != family)
            {
                RunHistory.VariantKills variant = variantKills.Find(kill => kill.id == entity.ID);
                if (variant == null) variantKills.Add(variant = new RunHistory.VariantKills { family = family, id = entity.ID });
                variant.count++;
            }
            KillCount++;
            Changed?.Invoke();
        }
    }

    private void OnRoomEntered(Room room, bool firstVisit)
    {
        if (!firstVisit || room.type == RoomType.SPAWN) return;
        VisitedRoomCount++;
        Changed?.Invoke();
    }

    /// <summary>
    /// The enemies killed of a kill family, given by its entity ID: "Kameiko" counts the Great Kameikos too
    /// </summary>
    public int KillsOf(string family) => kills.TryGetValue(family, out int count) ? count : 0;
}
