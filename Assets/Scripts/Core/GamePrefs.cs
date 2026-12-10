using System;
using Laconiq.Core;
using UnityEngine;

/// <summary>
/// Sets up the settings file of <see cref="Prefs"/> (com.laconiq.core): the player's settings and progress (options,
/// edition, language, bindings, best score, hints seen) in <c>settings.json</c>, synced by Steam Auto-Cloud, and the
/// settings of the machine (<see cref="GameSettings.MachineKeys"/>: display, graphics quality, calibration) in
/// <c>display.json</c>, left out of it: a 4K desktop doesn't give its resolution to a laptop. On first use without a file,
/// the keys earlier versions saved in the PlayerPrefs are taken over
/// </summary>
public static class GamePrefs
{
    /// <summary>
    /// The prefix of the keys of the hints seen, followed by their id
    /// </summary>
    public const string HintPrefix = "HintSeen.";

    // The keys earlier versions saved in the PlayerPrefs, taken over once
    private static readonly string[] IntKeys = { "Edition", "BestScore", "DisclaimerSeen", "FrameRateCap" };
    private static readonly string[] StringKeys = { "Bindings", "Language", "Resolution" };
    private static readonly string[] HintIds = { "Deploy", "Turn", "EndTurn", "Chest" };

    // A configuration, not a state: set again at each Play mode, before anything reads the settings
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure()
    {
        Prefs.FileName = "settings.json";
        Prefs.LocalFileName = "display.json";
        Prefs.IsLocalKey = GameSettings.MachineKeys.Contains;
        Prefs.ImportWhenMissing = ImportPlayerPrefs;
    }

    // The settings of the versions before the file: every other GameSetting is a float (under its old name for the first ones)
    private static void ImportPlayerPrefs()
    {
        foreach (string key in IntKeys) Import(key, () => Prefs.SetInt(key, PlayerPrefs.GetInt(key)));
        foreach (string id in HintIds) Import(HintPrefix + id, () => Prefs.SetInt(HintPrefix + id, PlayerPrefs.GetInt(HintPrefix + id)));
        foreach (string key in StringKeys) Import(key, () => Prefs.SetString(key, PlayerPrefs.GetString(key)));
        foreach (GameSetting setting in Enum.GetValues(typeof(GameSetting)))
        {
            // Saved apart, as "Resolution" and "FrameRateCap" above
            if (setting is GameSetting.Resolution or GameSetting.FrameRateCap) continue;
            string key = GameSettings.Key(setting);
            Import(key, () => Prefs.SetFloat(key, PlayerPrefs.GetFloat(key)));
        }
    }

    // A key saved as another type reads as the fallback: HasKey tells it was saved
    private static void Import(string key, Action take)
    {
        if (PlayerPrefs.HasKey(key)) take();
    }
}
