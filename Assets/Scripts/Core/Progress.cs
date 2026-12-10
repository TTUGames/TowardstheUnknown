using System;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// What the game keeps over the runs, erased at once from the options: the history, the totals, the discoveries and defeats,
/// the best score. The settings, the keys and the run suspended stay
/// </summary>
public static class Progress
{
    /// <summary>
    /// The progress was erased: the journal builds its pages again
    /// </summary>
    public static event Action Erased;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        Erased = null;
    }

    public static void Erase()
    {
        RunHistory.Clear();
        RunTotals.Clear();
        Discoveries.Clear();
        RunStats.ClearBestScore();
        Prefs.Save();
        Erased?.Invoke();
    }

    /// <summary>
    /// The hints seen are shown again (<see cref="HintCard"/>)
    /// </summary>
    public static void ShowHintsAgain()
    {
        Prefs.DeleteKeys(GamePrefs.HintPrefix);
        Prefs.Save();
    }

    /// <summary>
    /// What a bug report needs, on one line to paste: the version, the edition, the system, the run's seed, the errors logged
    /// and where the log is
    /// </summary>
    public static string BugReportInfo()
    {
        string seed = GameScene.Map != null ? GameScene.Map.Seed.ToString() : "-";
        return $"{Application.productName} {BuildInfo.Label} · {Edition.Current} · {SystemInfo.operatingSystem} · "
            + $"{SystemInfo.graphicsDeviceName} · seed {seed} · {ErrorLog.Count} error(s) · {Application.consoleLogPath}";
    }
}
