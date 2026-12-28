using UnityEngine;
using Laconiq.Settings;

/// <summary>
/// What the game asks of com.laconiq.settings, which declares, saves and applies the player's settings
/// (<see cref="DisplaySettings"/>, <see cref="VolumeSettings"/>, <see cref="ComfortSettings"/>, <see cref="Laconiq.Settings.GraphicsQuality"/>):
/// its defaults, the keys the versions before the package saved them under, and the settings only the game has. The graphics
/// quality's details are in <see cref="GraphicsDetails"/>
/// </summary>
public static class GameSettings
{
    /// <summary>
    /// The low health's muffle and heartbeat (<see cref="PlayerHurtAudio"/>)
    /// </summary>
    public static readonly BoolSetting LowHealthAudio = new BoolSetting("audio.low-health", true, VolumeSettings.Group).MigrateFrom("LowHealthAudio");

    // The earlier versions saved the shares in percent
    private const double Percent = 100;

    // Before anything reads a setting: a migration declared later would miss the value already read
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure()
    {
        ConfigureDisplay();
        ConfigureVolumes();
        ConfigureComfort();
        GraphicsDetails.Configure();
        Laconiq.UITK.Options.OnText = "@OptionsOn";
        Laconiq.UITK.Options.OffText = "@OptionsOff";
    }

    private static void ConfigureDisplay()
    {
        // Borderless at the screen's resolution from the first launch
        DisplaySettings.ApplyDefaultsAtFirstLaunch = true;
        DisplaySettings.Mode.MigrateFrom("Fullscreen");
        DisplaySettings.Resolution.MigrateFrom("Resolution");
        DisplaySettings.VSync.MigrateFrom("VSync");
        DisplaySettings.FrameRateCap.MigrateFrom("FrameRateCap");
    }

    private static void ConfigureVolumes()
    {
        VolumeSettings.DefaultVolume = 0.5f;
        VolumeSettings.Declare(VolumeSettings.Master).MigrateFrom("MasterVolumeValue", Percent);
        VolumeSettings.Declare(VolumeSettings.Music).MigrateFrom("MusicVolumeValue", Percent);
        VolumeSettings.Declare(VolumeSettings.Sfx).MigrateFrom("SFXVolumeValue", Percent);
        VolumeSettings.Declare(VolumeSettings.Ambiance).MigrateFrom("AmbienceVolume", Percent);
        VolumeSettings.Declare(VolumeSettings.Ui).MigrateFrom("UIVolume", Percent);
        // Lowered: a game left in the background doesn't play over what the player turned to
        VolumeSettings.DefaultWhenUnfocused = UnfocusedAudio.Lower;
        VolumeSettings.LoweredVolume = 0.3f;
        VolumeSettings.WhenUnfocused.MigrateFrom("BackgroundAudio");
        // All the sound is Wwise's, downmixed by WwiseVolumes
        VolumeSettings.MonoAppliesToUnityAudio = false;
        VolumeSettings.Mono.MigrateFrom("MonoAudio");
    }

    private static void ConfigureComfort()
    {
        // The reduced animations still the UI and the camera's sways, not the hits' shakes, which have their own setting
        ComfortSettings.ReducedMotionScale = 1;
        // Common.uss redefines the small and middle font sizes under them
        ComfortSettings.TextSizeClasses = new[] { null, "text-scale-115", "text-scale-130" };
        ComfortSettings.ScreenShake.MigrateFrom("ScreenShake", Percent);
        ComfortSettings.Flashes.MigrateFrom("Flashes", Percent);
        ComfortSettings.TooltipDelay.MigrateFrom("TooltipDelay", Percent);
        ComfortSettings.ReducedImpact.MigrateFrom("ReduceImpact");
        ComfortSettings.ReducedParticles.MigrateFrom("ReducedParticles");
        ComfortSettings.ReducedMotion.MigrateFrom("ReducedMotion");
        ComfortSettings.TextSize.MigrateFrom("TextSize");
        // Saved in exposure stops
        ComfortSettings.Brightness.MigrateFrom("luminosityValue", (stops, _) => Mathf.Pow(2, (float)stops));
        ComfortSettings.Contrast.MigrateFrom("contrastValue");
    }
}
