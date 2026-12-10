using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// The display's part of the settings: the display mode, which Alt+Enter also changes, the resolutions offered and the
/// frame rate cap with the vertical sync
/// </summary>
public static partial class GameSettings
{
    // The display mode is applied once per launch: Alt+Enter changes it behind the settings' back, and each scene's Load would undo it
    private static bool fullscreenApplied;
    // The display modes of the Fullscreen setting, by value: 0 and 1 are the values saved before the exclusive mode
    private static readonly FullScreenMode[] displayModes = { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };
    private static readonly string[] displayModeKeys = { "OptionsWindowed", "OptionsBorderless", "OptionsExclusive" };
    // The display mode last seen on the screen, to notice Alt+Enter's; null until the next frame reads it
    private static FullScreenMode? watchedMode;
    // The resolutions offered, the screen's own and its 16:9 ones from 1280 x 720, smallest first, and those a window takes
    // with its frame and the taskbar (WindowShare of the screen); null until first read
    private static List<Vector2Int> resolutions, windowResolutions;
    private const float WindowShare = 0.9f;
    private const string ResolutionKey = "Resolution";
    // The frame rate cap, in frames per second, 0 for the screen's rate; the rates offered without the sync (with it, the
    // screen's rate divided), none under MinFrameRate nor over the screen's
    private const string FrameRateKey = "FrameRateCap";
    private const int MinFrameRate = 30;
    private static readonly int[] frameRates = { 30, 60, 75, 90, 120, 144, 165, 240 };

    /// <summary>
    /// The screen's own resolution and its 16:9 and 16:10 ones from 1280 x 720, smallest first (the game's area fills a screen between the two, Letterbox)
    /// </summary>
    private static List<Vector2Int> Resolutions
    {
        get
        {
            if (resolutions != null) return resolutions;
            Vector2Int native = NativeResolution;
            resolutions = Screen.resolutions
                .Select(resolution => new Vector2Int(resolution.width, resolution.height))
                .Where(size => size.x >= 1280 && size.y >= 720 && size.x <= native.x && size.y <= native.y && (size.x * 9 == size.y * 16 || size.x * 10 == size.y * 16))
                .Append(native)
                .Distinct()
                .OrderBy(size => size.x * size.y)
                .ToList();
            return resolutions;
        }
    }

    private static Vector2Int NativeResolution
    {
        get
        {
            Resolution screen = Screen.currentResolution;
            return new Vector2Int(Display.main.systemWidth > 0 ? Display.main.systemWidth : screen.width, Display.main.systemHeight > 0 ? Display.main.systemHeight : screen.height);
        }
    }

    /// <summary>
    /// The resolutions a window takes on the screen, with its frame and the taskbar: at the screen's own, Windows would crop
    /// the window to the screen; the smallest if none fits
    /// </summary>
    private static List<Vector2Int> WindowResolutions
    {
        get
        {
            if (windowResolutions != null) return windowResolutions;
            Vector2Int native = NativeResolution;
            windowResolutions = Resolutions.Where(size => size.x <= native.x * WindowShare && size.y <= native.y * WindowShare).ToList();
            if (windowResolutions.Count == 0) windowResolutions.Add(Resolutions[0]);
            return windowResolutions;
        }
    }

    // The resolutions offered in a display mode: a window's in a window (the editor's game view takes them all)
    private static List<Vector2Int> Offered(FullScreenMode mode) =>
        mode == FullScreenMode.Windowed && !Application.isEditor ? WindowResolutions : Resolutions;

    private static List<Vector2Int> Offered() => Offered(displayModes[Mathf.Clamp((int)Get(GameSetting.Fullscreen), 0, displayModes.Length - 1)]);

    // The saved resolution's place in the list; the largest if none is saved or it isn't offered (a window's are smaller than the screen)
    private static int ResolutionIndex(List<Vector2Int> offered)
    {
        string saved = Prefs.GetString(ResolutionKey, "");
        int index = offered.FindIndex(size => $"{size.x}x{size.y}" == saved);
        return index >= 0 ? index : offered.Count - 1;
    }

    /// <summary>
    /// Called each frame (<see cref="SettingsLoader"/>): Alt+Enter changes the display mode behind the settings' back, with
    /// no event; the mode it chose is saved at once, so that quitting before the next scene keeps it, and a window takes the
    /// chosen resolution rather than a size of its own. The editor's game view is left as it is
    /// </summary>
    public static void WatchDisplayMode()
    {
        if (Application.isEditor || !fullscreenApplied) return;
        FullScreenMode mode = Screen.fullScreenMode;
        if (watchedMode == mode) return;
        bool seen = watchedMode != null;
        watchedMode = mode;
        if (!seen) return;
        float value = Get(GameSetting.Fullscreen);
        Prefs.SetFloat(Key(GameSetting.Fullscreen), value);
        if (mode == FullScreenMode.Windowed) ApplyDisplay(value);
        Changed?.Invoke(GameSetting.Fullscreen);
    }

    // The screen's refresh rate, rounded; 0 if unknown
    public static int RefreshRate => Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

    /// <summary>
    /// The frame rates the cap offers, lowest first, the screen's last: with the sync, the screen's rate divided by 1 to 4 (the
    /// sync paces the frames, an even share of the screen's); without it, the usual rates under the screen's. None under 30
    /// </summary>
    private static List<int> FrameRates()
    {
        int refresh = RefreshRate;
        var rates = new List<int>();
        if (refresh <= 0)
        {
            rates.Add(0);
            return rates;
        }
        if (Get(GameSetting.VSync) > 0)
            for (int divider = 4; divider >= 2; divider--)
            {
                int rate = Mathf.RoundToInt(refresh / (float)divider);
                if (rate >= MinFrameRate) rates.Add(rate);
            }
        else
            rates.AddRange(frameRates.Where(rate => rate >= MinFrameRate && rate < refresh));
        rates.Add(refresh);
        return rates;
    }

    // The saved cap's place among the rates offered: the highest one not over it, the screen's if none is saved
    private static int FrameRateIndex()
    {
        List<int> rates = FrameRates();
        int saved = Prefs.GetInt(FrameRateKey, 0);
        if (saved <= 0) return rates.Count - 1;
        int index = rates.FindLastIndex(rate => rate <= saved);
        return index >= 0 ? index : 0;
    }

    /// <summary>
    /// The sync and the cap: with the sync, every 1 to 4 screen refreshes (the cap's share of the screen's rate); without it,
    /// the cap, or the screen's rate (frames beyond it would never show)
    /// </summary>
    private static void ApplyFrameRate()
    {
        List<int> rates = FrameRates();
        int refresh = RefreshRate, cap = rates[FrameRateIndex()];
        if (Get(GameSetting.VSync) > 0)
        {
            QualitySettings.vSyncCount = refresh > 0 && cap > 0 ? Mathf.Clamp(Mathf.RoundToInt(refresh / (float)cap), 1, 4) : 1;
            Application.targetFrameRate = -1;
        }
        else
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap > 0 ? cap : -1;
        }
    }

    /// <summary>
    /// The display mode with the chosen resolution: the window's size, or the screen's mode in exclusive full screen; the
    /// borderless full screen draws the game at it, scaled to the screen. The editor's game view stays as it is
    /// </summary>
    private static void ApplyDisplay(float mode)
    {
        if (Application.isEditor) return;
        FullScreenMode target = displayModes[Mathf.Clamp((int)mode, 0, displayModes.Length - 1)];
        List<Vector2Int> offered = Offered(target);
        Vector2Int size = offered[ResolutionIndex(offered)];
        Screen.SetResolution(size.x, size.y, target);
        // The switch lands at the end of the frame: the watch reads the new mode from the next one, not taking it for Alt+Enter's
        watchedMode = null;
    }
}
