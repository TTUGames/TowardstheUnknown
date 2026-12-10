using System.Collections;
using UnityEngine;
using Laconiq.Core;

/// <summary>
/// Gets the other edition ready while the main menu waits, so that the first switch is nearly at once: its shader variants
/// compile a little each frame, and the Classic's assets load in the background for a player who switched once already
/// (<see cref="Edition.SwitchedKey"/>); one who never switches loads none of them. Run by <see cref="MainMenu"/>, stopped
/// with it
/// </summary>
public static class EditionPrewarm
{
    // Seconds after the menu shows, its own loading done
    private const float Delay = 1.5f;
    // Milliseconds of each frame spent compiling, light enough not to show in the menu's animations
    private const float Budget = 2;

    public static IEnumerator WhileIdle()
    {
        yield return new WaitForSecondsRealtime(Delay);
        GameEdition other = Edition.IsClassic ? GameEdition.Anniversary : GameEdition.Classic;
        EditionSkin skin = GameAssets.Instance.classicSkin;
        if (other == GameEdition.Classic && skin != null && Prefs.GetInt(Edition.SwitchedKey, 0) == 1) yield return skin.Preload();
        EditionProfile profile = GameAssets.Instance.EditionProfile(other);
        while (!ShaderWarmup.Step(profile, Budget)) yield return null;
    }
}
