using UnityEngine;
using Laconiq.Core;

/// <summary>
/// The totals of every random run recorded on this computer, for the journal's statistics: runs, victories, defeats and runs
/// abandoned, time played, rooms visited, enemies defeated and the fastest victory. Kept in <see cref="Prefs"/> (Totals.*), added
/// to by <see cref="RunHistory.Record"/>; the first read counts the runs the history kept from before
/// </summary>
public static class RunTotals
{
    private const string Prefix = "Totals.";
    private const string CaughtUpKey = Prefix + "CaughtUp";

    public static int Runs => Read("Runs");
    public static int Victories => Read("Victories");
    public static int Abandoned => Read("Abandoned");
    public static int Defeats => Runs - Victories - Abandoned;
    public static int Rooms => Read("Rooms");
    public static int Kills => Read("Kills");
    public static float Seconds => CaughtUp(() => Prefs.GetFloat(Prefix + "Seconds"));

    /// <summary>
    /// The shortest victory in seconds, 0 before the first
    /// </summary>
    public static float FastestVictory => CaughtUp(() => Prefs.GetFloat(Prefix + "FastestVictory"));

    /// <summary>
    /// Sets every total back to 0 (<see cref="Progress.Erase"/>)
    /// </summary>
    public static void Clear()
    {
        Prefs.DeleteKeys(Prefix);
        Prefs.SetInt(CaughtUpKey, 1);
    }

    /// <summary>
    /// Adds a run recorded in the history: its result, time, rooms and kills
    /// </summary>
    public static void Add(RunHistory.Run run)
    {
        CaughtUp(() => 0);
        Count(run);
    }

    private static int Read(string name) => CaughtUp(() => Prefs.GetInt(Prefix + name));

    private static T CaughtUp<T>(System.Func<T> read)
    {
        if (Prefs.GetInt(CaughtUpKey, 0) == 0)
        {
            Prefs.SetInt(CaughtUpKey, 1);
            foreach (RunHistory.Run run in RunHistory.Runs) Count(run);
        }
        return read();
    }

    private static void Count(RunHistory.Run run)
    {
        Increment("Runs", 1);
        if (run.victory) Increment("Victories", 1);
        if (run.abandoned) Increment("Abandoned", 1);
        Increment("Rooms", run.rooms);
        Increment("Kills", run.killCount);
        Prefs.SetFloat(Prefix + "Seconds", Prefs.GetFloat(Prefix + "Seconds") + Mathf.Max(0, run.duration));
        float fastest = Prefs.GetFloat(Prefix + "FastestVictory");
        if (run.victory && run.duration > 0 && (fastest <= 0 || run.duration < fastest)) Prefs.SetFloat(Prefix + "FastestVictory", run.duration);
    }

    private static void Increment(string name, int amount) => Prefs.SetInt(Prefix + name, Prefs.GetInt(Prefix + name) + amount);
}
