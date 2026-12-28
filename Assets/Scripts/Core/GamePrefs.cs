using System;
using System.Collections.Generic;
using Laconiq.Core;
using UnityEngine;

/// <summary>
/// Sets up the settings file of <see cref="Prefs"/> (com.laconiq.core): the player's settings and progress (options,
/// edition, language, bindings, best score, hints seen) in <c>settings.json</c>, synced by Steam Auto-Cloud, and the
/// settings of the machine (display, graphics quality, calibration: com.laconiq.settings adds theirs to <see cref="MachineKeys"/>) in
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
    private static readonly string[] FloatKeys = {
        "MasterVolumeValue", "MusicVolumeValue", "SFXVolumeValue", "UIVolume", "AmbienceVolume", "LowHealthAudio", "BackgroundAudio", "MonoAudio",
        "ScreenShake", "ReduceImpact", "Flashes", "TooltipDelay", "ReducedParticles", "ReducedMotion", "TextSize",
        "luminosityValue", "contrastValue", "Fullscreen", "VSync", "RenderScale", "AirQuality", "AmbientOcclusion", "ShadowQuality", "WaterReflections",
    };
    private static readonly string[] HintIds = { "Deploy", "Turn", "EndTurn", "Chest" };

    // The machine's settings under the names they had before com.laconiq.settings, still in the files of the players who
    // haven't launched the game since: out of this list, they would go to the file synced by Steam
    private static readonly HashSet<string> MachineKeys = new() {
        "Fullscreen", "VSync", "RenderScale", "Resolution", "FrameRateCap", "Quality", "AirQuality", "AmbientOcclusion", "ShadowQuality",
        "WaterReflections", "luminosityValue", "contrastValue",
    };

    // A configuration, not a state: set again at each Play mode, before anything reads the settings
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure()
    {
        Prefs.FileName = "settings.json";
        Prefs.LocalFileName = "display.json";
        Prefs.IsLocalKey = MachineKeys.Contains;
        Prefs.ImportWhenMissing = ImportPlayerPrefs;
    }

    // The settings of the versions before the file, under their old names: com.laconiq.settings then migrates them (GameSettings)
    private static void ImportPlayerPrefs()
    {
        foreach (string key in IntKeys) Import(key, () => Prefs.SetInt(key, PlayerPrefs.GetInt(key)));
        foreach (string id in HintIds) Import(HintPrefix + id, () => Prefs.SetInt(HintPrefix + id, PlayerPrefs.GetInt(HintPrefix + id)));
        foreach (string key in StringKeys) Import(key, () => Prefs.SetString(key, PlayerPrefs.GetString(key)));
        foreach (string key in FloatKeys) Import(key, () => Prefs.SetFloat(key, PlayerPrefs.GetFloat(key)));
    }

    // A key saved as another type reads as the fallback: HasKey tells it was saved
    private static void Import(string key, Action take)
    {
        if (PlayerPrefs.HasKey(key)) take();
    }
}
