using System.Collections;
using UnityEngine;

/// <summary>
/// Owns <c>Time.timeScale</c>, which the pause and the combat feedback share:
/// the pause stops the time, a hit stop freezes it for an instant, a slow motion slows it
/// </summary>
public static class GameTime
{
    private const float HitStopScale = 0;

    private static bool paused;
    // The time held behind an edition switch's wipe (Edition.SwitchTo), without the pause's sounds
    private static bool held;
    // In unscaled time
    private static float hitStopEnd;
    private static float slowMotionEnd;
    private static float slowMotionScale = 1;
    // The scale last told by SlowMotionChanged
    private static float toldScale = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        paused = false;
        held = false;
        PausedChanged = null;
        SlowMotionChanged = null;
        toldScale = 1;
        Clear();
    }

    /// <summary>
    /// Fired when the pause starts or ends, for what the time scale doesn't stop (the looping sounds)
    /// </summary>
    public static event System.Action<bool> PausedChanged;

    /// <summary>
    /// Fired when a slow motion starts or ends, with its time scale (1 once over), for the sounds, which the time scale doesn't
    /// slow (<see cref="TimeAudio"/>); the hit stops, an instant, and the pause leave it alone
    /// </summary>
    public static event System.Action<float> SlowMotionChanged;

    /// <summary>
    /// Stops the time behind the pause menu
    /// </summary>
    public static bool Paused
    {
        get => paused;
        set
        {
            bool changed = value != paused;
            paused = value;
            Apply();
            if (changed) PausedChanged?.Invoke(value);
        }
    }

    /// <summary>
    /// Stops the time while an edition switch covers the screen: nothing plays unseen behind it (an enemy's turn, a
    /// deployment). Unlike <see cref="Paused"/>, the sounds and the pause's muffle are left alone
    /// </summary>
    public static bool Held
    {
        get => held;
        set
        {
            held = value;
            Apply();
        }
    }

    /// <summary>
    /// Freezes the time for an instant, in real seconds
    /// </summary>
    public static void HitStop(float seconds) => Extend(ref hitStopEnd, seconds);

    /// <summary>
    /// Slows the time down to the scale, for real seconds
    /// </summary>
    public static void SlowMotion(float scale, float seconds)
    {
        slowMotionScale = Time.unscaledTime < slowMotionEnd ? Mathf.Min(slowMotionScale, scale) : scale;
        Extend(ref slowMotionEnd, seconds);
    }

    /// <summary>
    /// Ends the hit stops and slow motions, when a scene changes
    /// </summary>
    public static void Clear()
    {
        hitStopEnd = slowMotionEnd = 0;
        slowMotionScale = 1;
        Apply();
    }

    private static void Extend(ref float end, float seconds)
    {
        if (seconds <= 0) return;
        end = Mathf.Max(end, Time.unscaledTime + seconds);
        Apply();
        ActionManager.Run(ApplyAfter(seconds));
    }

    private static IEnumerator ApplyAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        Apply();
    }

    private static void Apply()
    {
        float now = Time.unscaledTime;
        if (paused || held) Time.timeScale = 0;
        else if (now < hitStopEnd) Time.timeScale = HitStopScale;
        else Time.timeScale = now < slowMotionEnd ? slowMotionScale : 1;
        float slowMotion = now < slowMotionEnd ? slowMotionScale : 1;
        if (slowMotion != toldScale)
        {
            toldScale = slowMotion;
            SlowMotionChanged?.Invoke(slowMotion);
        }
    }
}
