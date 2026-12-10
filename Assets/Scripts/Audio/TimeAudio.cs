using UnityEngine;
using Laconiq.Core;

/// <summary>
/// Gives Wwise the game's time through global game parameters: Pause (0 to 100) while the pause menu stops the game, which
/// muffles the music and the ambience, in an edition with <see cref="EditionProfile.pauseMuffle"/> (not the Classic, whose
/// music played on whole); TimeScale (100 at the normal speed) during a slow motion, which lowers the pitch of the SFX bus
/// and dulls it, as the image slows (the Classic has no slow motion). On Managers/Gameplay.prefab
/// </summary>
public class TimeAudio : MonoBehaviour
{
    [SerializeField, Tooltip("The Pause game parameter")] private AK.Wwise.RTPC pause = new AK.Wwise.RTPC();
    [SerializeField, Tooltip("The TimeScale game parameter")] private AK.Wwise.RTPC timeScale = new AK.Wwise.RTPC();

    private void OnEnable()
    {
        GameTime.PausedChanged += OnPausedChanged;
        GameTime.SlowMotionChanged += OnSlowMotionChanged;
        Edition.Changed += OnEditionChanged;
    }

    private void OnDisable()
    {
        GameTime.PausedChanged -= OnPausedChanged;
        GameTime.SlowMotionChanged -= OnSlowMotionChanged;
        Edition.Changed -= OnEditionChanged;
        // Global game parameters: the next scene starts clear
        Set(pause, 0);
        Set(timeScale, 100);
    }

    private void OnPausedChanged(bool paused) => Set(pause, paused && Edition.Profile.pauseMuffle ? 100 : 0);

    // The edition switched from the pause's options
    private void OnEditionChanged(GameEdition edition) => OnPausedChanged(GameTime.IsPaused);

    private void OnSlowMotionChanged(float scale) => Set(timeScale, scale * 100);

    private static void Set(AK.Wwise.RTPC parameter, float value)
    {
        if (AkUnitySoundEngine.IsInitialized()) parameter.SetGlobalValue(value);
    }
}
