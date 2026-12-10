using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Laconiq.Core;

public enum GameSetting { MasterVolume, MusicVolume, SFXVolume, Luminosity, Contrast, ScreenShake, Fullscreen, VSync, UIVolume, AmbienceVolume, LowHealthAudio, RenderScale, ReduceImpact, Resolution, Flashes, TooltipDelay, ReducedParticles, ReducedMotion, TextSize, FrameRateCap, Quality, AirQuality, AmbientOcclusion, ShadowQuality, WaterReflections, BackgroundAudio, MonoAudio }

/// <summary>
/// Saves the player settings in the settings file (<see cref="Prefs"/>) and applies them to Wwise, to the color adjustments volume, to the camera shake, to the flashes and to the tooltips' delay
/// </summary>
public static partial class GameSettings
{
    private static Volume colorVolume;
    // The contrast the places add to the setting's (ContrastOffset, the antechamber's), the settings' volume overriding theirs
    private static float contrastOffset;
    // The game parameter of each volume setting
    private static readonly Dictionary<GameSetting, AK.Wwise.RTPC> volumes = new();
    // The bus MonoAudio downmixes to a single channel (SettingsLoader)
    private static string masterBus;
    // The game's window has the focus: otherwise the BackgroundAudio setting lowers or mutes the master volume
    private static bool focused = true;
    private static readonly string[] backgroundAudioKeys = { "OptionsBackgroundKeep", "OptionsBackgroundLower", "OptionsBackgroundMute" };
    // The share of the master volume BackgroundAudio's Lower keeps
    private const float BackgroundLowered = 0.3f;

    /// <summary>
    /// The strength of the camera shakes, from 0 to 1
    /// </summary>
    public static float ScreenShake { get; private set; } = 1;

    /// <summary>
    /// Raised when a setting is changed (the options), with the setting
    /// </summary>
    public static event System.Action<GameSetting> Changed;

    /// <summary>
    /// The hits neither freeze nor slow the time, and the camera doesn't zoom in on them (an accessibility setting)
    /// </summary>
    public static bool ReducedImpact { get; private set; }

    /// <summary>
    /// The strength of the flashes, from 0 to 1: the hits' white flash, the enemies' flare when hit and their flicker at low health
    /// </summary>
    public static float Flashes { get; private set; } = 1;

    /// <summary>
    /// The factor of the tooltips' delay, from 0 (at once) to 2 (twice as long as the edition's): 1 keeps the edition's delays
    /// </summary>
    public static float TooltipDelay { get; private set; } = 1;

    /// <summary>
    /// Fewer big snowflakes and no wind trails in front of the board (<see cref="ParticleReduction"/>), an accessibility setting.
    /// Read from the saved settings on first use: what reads it as a scene starts may come before <see cref="Load"/>
    /// </summary>
    public static bool ReducedParticles => reducedParticles ??= Get(GameSetting.ReducedParticles) > 0;
    private static bool? reducedParticles;

    /// <summary>
    /// The HUD's loops stop beating and the panels stop sliding (the reduced-motion class of the screens, <see cref="MenuScreen"/>),
    /// an accessibility setting; read from the saved settings on first use, as <see cref="ReducedParticles"/>
    /// </summary>
    public static bool ReducedMotion => reducedMotion ??= Get(GameSetting.ReducedMotion) > 0;
    private static bool? reducedMotion;

    /// <summary>
    /// The size of the UI's small and middle texts: 0 as designed, 1 larger, 2 larger still (the text-scale classes of the
    /// screens, <see cref="MenuScreen"/>); read from the saved settings on first use, as <see cref="ReducedParticles"/>
    /// </summary>
    public static int TextSize => textSize ??= Mathf.Clamp((int)Get(GameSetting.TextSize), 0, textSizeKeys.Length - 1);
    private static int? textSize;
    private static readonly string[] textSizeKeys = { "OptionsTextNormal", "OptionsTextLarge", "OptionsTextLarger" };

    // Play mode starts without a domain reload: back to the defaults until Load applies the saved settings
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        colorVolume = null;
        contrastOffset = 0;
        volumes.Clear();
        masterBus = null;
        focused = true;
        ScreenShake = 1;
        ReducedImpact = false;
        Flashes = 1;
        TooltipDelay = 1;
        reducedParticles = null;
        reducedMotion = null;
        textSize = null;
        fullscreenApplied = false;
        watchedMode = null;
        Changed = null;
        resolutions = windowResolutions = null;
    }

    /// <summary>
    /// Sets the volume the luminosity and contrast settings are applied to and the game parameters of the volume
    /// settings, then applies every saved setting
    /// </summary>
    public static void Load(Volume volume, AK.Wwise.RTPC master, AK.Wwise.RTPC music, AK.Wwise.RTPC sfx, AK.Wwise.RTPC ui,
        AK.Wwise.RTPC ambience, string monoBus)
    {
        colorVolume = volume;
        masterBus = monoBus;
        volumes[GameSetting.MasterVolume] = master;
        volumes[GameSetting.MusicVolume] = music;
        volumes[GameSetting.SFXVolume] = sfx;
        volumes[GameSetting.UIVolume] = ui;
        volumes[GameSetting.AmbienceVolume] = ambience;
        foreach (GameSetting setting in System.Enum.GetValues(typeof(GameSetting)))
        {
            // Set with the display mode
            if (setting == GameSetting.Resolution) continue;
            if (setting == GameSetting.Fullscreen && fullscreenApplied)
            {
                // Keeps the mode Alt+Enter may have chosen, saved for the next launch
                Prefs.SetFloat(Key(setting), Get(setting));
                continue;
            }
            Apply(setting, Get(setting));
        }
        fullscreenApplied = true;
    }

    /// <summary>
    /// The game's window gains or loses the focus: away from it, the master volume follows the BackgroundAudio setting
    /// (kept, lowered or muted); the editor keeps its sound, its window losing the focus to every other tool
    /// </summary>
    public static void SetFocused(bool focus)
    {
        if (focus == focused) return;
        focused = focus;
        Apply(GameSetting.MasterVolume, Get(GameSetting.MasterVolume));
    }

    /// <summary>
    /// Adds a contrast to the setting's while a place shows (<see cref="ContrastOffset"/>), negative to take it away
    /// </summary>
    public static void AddContrastOffset(float contrast)
    {
        contrastOffset += contrast;
        Apply(GameSetting.Contrast, Get(GameSetting.Contrast));
    }

    /// <summary>
    /// The saved value; the display mode as it is in a build, which Alt+Enter changes without the settings
    /// </summary>
    public static float Get(GameSetting setting)
    {
        if (setting == GameSetting.Resolution) return ResolutionIndex(Offered());
        if (setting == GameSetting.FrameRateCap) return FrameRateIndex();
        // The preset the details match, or Custom
        if (setting == GameSetting.Quality) return GraphicsQuality.Preset();
        if (setting == GameSetting.Fullscreen && !Application.isEditor && fullscreenApplied)
            return Screen.fullScreenMode switch {
                FullScreenMode.Windowed => 0,
                FullScreenMode.ExclusiveFullScreen => 2,
                _ => 1,
            };
        return Prefs.GetFloat(Key(setting), Default(setting));
    }

    /// <summary>
    /// The settings chosen among a few values by a button that steps through them, rather than a slider: on or off, the
    /// display mode, the resolution
    /// </summary>
    public static bool IsSwitch(GameSetting setting) => setting is GameSetting.Fullscreen or GameSetting.VSync or GameSetting.LowHealthAudio
        or GameSetting.ReduceImpact or GameSetting.Resolution or GameSetting.ReducedParticles or GameSetting.ReducedMotion or GameSetting.TextSize or GameSetting.FrameRateCap
        or GameSetting.Quality or GameSetting.AirQuality or GameSetting.AmbientOcclusion or GameSetting.ShadowQuality or GameSetting.WaterReflections
        or GameSetting.BackgroundAudio or GameSetting.MonoAudio;

    /// <summary>
    /// How many values a <see cref="IsSwitch"/> setting steps through
    /// </summary>
    public static int Choices(GameSetting setting) => setting switch {
        GameSetting.Fullscreen => displayModes.Length,
        GameSetting.Resolution => Offered().Count,
        GameSetting.TextSize => textSizeKeys.Length,
        GameSetting.FrameRateCap => FrameRates().Count,
        // The presets the button steps through: Custom is only shown
        GameSetting.Quality or GameSetting.AirQuality => 3,
        GameSetting.BackgroundAudio => backgroundAudioKeys.Length,
        _ => 2,
    };

    /// <summary>
    /// The value a <see cref="IsSwitch"/> setting's button steps to: the next one, back to the first after the last; the
    /// quality's presets loop from High to Low, and Custom goes to Low
    /// </summary>
    public static float Next(GameSetting setting)
    {
        float current = Get(setting);
        if (setting == GameSetting.Quality) return current >= GraphicsQuality.High ? GraphicsQuality.Low : current + 1;
        return (current + 1) % Choices(setting);
    }

    /// <summary>
    /// The UI key of a <see cref="IsSwitch"/> setting's value, or null for the resolution, written by <see cref="ChoiceText"/>
    /// </summary>
    public static string ChoiceKey(GameSetting setting, float value) => setting switch {
        GameSetting.Fullscreen => displayModeKeys[Mathf.Clamp((int)value, 0, displayModeKeys.Length - 1)],
        GameSetting.Resolution or GameSetting.FrameRateCap => null,
        GameSetting.TextSize => textSizeKeys[Mathf.Clamp((int)value, 0, textSizeKeys.Length - 1)],
        GameSetting.Quality => GraphicsQuality.PresetKeys[Mathf.Clamp((int)value, 0, GraphicsQuality.PresetKeys.Length - 1)],
        GameSetting.AirQuality => value < 1 ? "OptionsOff" : value < 2 ? "OptionsQualityLow" : "OptionsQualityHigh",
        GameSetting.ShadowQuality => value > 0 ? "OptionsQualityHigh" : "OptionsQualityLow",
        GameSetting.BackgroundAudio => backgroundAudioKeys[Mathf.Clamp((int)value, 0, backgroundAudioKeys.Length - 1)],
        _ => value > 0 ? "OptionsOn" : "OptionsOff",
    };

    /// <summary>
    /// A resolution as shown: 1920 × 1080; a frame rate cap: "60 i/s", the screen's "Écran (120 i/s)"
    /// </summary>
    public static string ChoiceText(GameSetting setting, float value)
    {
        if (setting == GameSetting.FrameRateCap)
        {
            List<int> rates = FrameRates();
            int index = Mathf.Clamp((int)value, 0, rates.Count - 1);
            return string.Format(Localization.UI(index == rates.Count - 1 ? "OptionsFrameRateScreen" : "OptionsFrameRateValue"), rates[index]);
        }
        List<Vector2Int> offered = Offered();
        Vector2Int size = offered[Mathf.Clamp((int)value, 0, offered.Count - 1)];
        return $"{size.x} \u00D7 {size.y}";
    }

    public static void Set(GameSetting setting, float value)
    {
        if (setting == GameSetting.Resolution)
        {
            List<Vector2Int> offered = Offered();
            Vector2Int size = offered[Mathf.Clamp((int)value, 0, offered.Count - 1)];
            Prefs.SetString(ResolutionKey, $"{size.x}x{size.y}");
            ApplyDisplay(Get(GameSetting.Fullscreen));
            return;
        }
        if (setting == GameSetting.FrameRateCap)
        {
            List<int> rates = FrameRates();
            int index = Mathf.Clamp((int)value, 0, rates.Count - 1);
            // The screen's rate is saved as 0: it follows the screen
            Prefs.SetInt(FrameRateKey, index == rates.Count - 1 ? 0 : rates[index]);
            ApplyFrameRate();
            Changed?.Invoke(setting);
            return;
        }
        if (setting == GameSetting.Quality)
        {
            // Sets each detail: nothing for Custom, which only reads as the details' own mix
            if (value < GraphicsQuality.Custom) GraphicsQuality.SetPreset(Mathf.RoundToInt(value));
            Changed?.Invoke(setting);
            return;
        }
        Prefs.SetFloat(Key(setting), value);
        Apply(setting, value);
        Changed?.Invoke(setting);
    }

    public static float Default(GameSetting setting) => setting switch {
        GameSetting.MasterVolume or GameSetting.MusicVolume or GameSetting.SFXVolume or GameSetting.UIVolume or GameSetting.AmbienceVolume => 50,
        GameSetting.ScreenShake or GameSetting.Flashes or GameSetting.TooltipDelay => 100,
        GameSetting.RenderScale => 100,
        GameSetting.Fullscreen or GameSetting.VSync or GameSetting.LowHealthAudio => 1,
        // The best: the authored look
        GameSetting.Quality or GameSetting.AirQuality => GraphicsQuality.High,
        GameSetting.ShadowQuality or GameSetting.WaterReflections => 1,
        // Lowered: a game left in the background doesn't play over what the player turned to
        GameSetting.BackgroundAudio => 1,
        GameSetting.Resolution => Offered().Count - 1,
        GameSetting.FrameRateCap => FrameRates().Count - 1,
        _ => 0,
    };

    //These keys are already stored on the players' computers
    /// <summary>
    /// The keys of the settings that belong to the machine rather than the player (display, graphics quality, the screen's
    /// calibration): <see cref="Prefs"/> keeps them in their own file, out of Steam Cloud
    /// </summary>
    public static readonly HashSet<string> MachineKeys = new[] {
        GameSetting.Fullscreen, GameSetting.VSync, GameSetting.RenderScale, GameSetting.Resolution, GameSetting.FrameRateCap,
        GameSetting.Quality, GameSetting.AirQuality, GameSetting.AmbientOcclusion, GameSetting.ShadowQuality, GameSetting.WaterReflections,
        GameSetting.Luminosity, GameSetting.Contrast,
    }.Select(Key).ToHashSet();

    public static string Key(GameSetting setting) => setting switch {
        GameSetting.MasterVolume => "MasterVolumeValue",
        GameSetting.MusicVolume => "MusicVolumeValue",
        GameSetting.SFXVolume => "SFXVolumeValue",
        GameSetting.Luminosity => "luminosityValue",
        GameSetting.Contrast => "contrastValue",
        _ => setting.ToString(),
    };

    private static void Apply(GameSetting setting, float value)
    {
        switch (setting)
        {
            case GameSetting.MasterVolume:
                if (volumes.TryGetValue(setting, out AK.Wwise.RTPC master)) master?.SetGlobalValue(value * BackgroundShare());
                break;
            case GameSetting.BackgroundAudio:
                Apply(GameSetting.MasterVolume, Get(GameSetting.MasterVolume));
                break;
            case GameSetting.MonoAudio:
                ApplyMono(value > 0);
                break;
            case GameSetting.MusicVolume:
            case GameSetting.SFXVolume:
            case GameSetting.UIVolume:
            case GameSetting.AmbienceVolume:
                // None before Load
                if (volumes.TryGetValue(setting, out AK.Wwise.RTPC parameter)) parameter?.SetGlobalValue(value);
                break;
            case GameSetting.ScreenShake:
                ScreenShake = Mathf.Clamp01(value / 100);
                break;
            case GameSetting.ReduceImpact:
                ReducedImpact = value > 0;
                break;
            case GameSetting.Flashes:
                Flashes = Mathf.Clamp01(value / 100);
                break;
            case GameSetting.TooltipDelay:
                TooltipDelay = Mathf.Clamp(value / 100, 0, 2);
                break;
            case GameSetting.ReducedParticles:
                reducedParticles = value > 0;
                break;
            case GameSetting.ReducedMotion:
                reducedMotion = value > 0;
                break;
            case GameSetting.TextSize:
                textSize = Mathf.Clamp((int)value, 0, textSizeKeys.Length - 1);
                break;
            case GameSetting.Fullscreen:
                ApplyDisplay(value);
                break;
            case GameSetting.VSync:
            case GameSetting.FrameRateCap:
                ApplyFrameRate();
                break;
            case GameSetting.Quality:
                break;
            case GameSetting.RenderScale:
            case GameSetting.AirQuality:
            case GameSetting.AmbientOcclusion:
            case GameSetting.ShadowQuality:
            case GameSetting.WaterReflections:
                GraphicsQuality.Apply(setting, value);
                break;
            default:
                if (colorVolume == null || !colorVolume.profile.TryGet(out ColorAdjustments colorAdjustments)) return;
                if (setting == GameSetting.Luminosity) colorAdjustments.postExposure.Override(value);
                else colorAdjustments.contrast.Override(value + contrastOffset);
                break;
        }
    }

    // The share of the master volume kept while the window doesn't have the focus
    private static float BackgroundShare()
    {
        if (focused) return 1;
        return Get(GameSetting.BackgroundAudio) switch { < 1 => 1, < 2 => BackgroundLowered, _ => 0 };
    }

    /// <summary>
    /// Applies the MonoAudio setting again, once the sound engine has started
    /// </summary>
    public static void ApplyMono() => ApplyMono(Get(GameSetting.MonoAudio) > 0);

    // Downmixes the master bus to one channel, played on both speakers, or gives it back its authored configuration
    private static void ApplyMono(bool mono)
    {
        // None before Load, or the sound engine not started
        if (string.IsNullOrEmpty(masterBus) || !AkUnitySoundEngine.IsInitialized()) return;
        using AkChannelConfig config = mono ? AkChannelConfig.Standard(AkUnitySoundEngine.AK_SPEAKER_SETUP_MONO) : new AkChannelConfig();
        AkUnitySoundEngine.SetBusConfig(masterBus, config);
    }
}
