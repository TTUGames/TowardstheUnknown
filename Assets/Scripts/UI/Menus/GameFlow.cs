using UnityEngine;
using Laconiq.Core;
using Laconiq.UITK;

/// <summary>
/// Moves between the build scenes: 0 is the pre-menu, 1 the main menu and 2 the game.
/// The scenes load in the background behind com.laconiq.uitk's wipe (<see cref="ScreenTransition"/>, <see cref="TransitionSetup"/>);
/// a scene load is a cut when the edition's profile has no sceneWipe
/// </summary>
public static class GameFlow
{
    public const int MainMenuScene = 1;
    public const int GameScene = 2;

    /// <summary>
    /// True from the start of a scene change until the new scene is shown: further requests are ignored
    /// </summary>
    public static bool IsLoading { get; private set; }

    /// <summary>
    /// The wipe of a scene load starts covering the screen, with the real seconds it takes: the scene left fades its sounds out
    /// over it (<see cref="FadeOnSceneLeave"/>). Not raised by a cut
    /// </summary>
    public static event System.Action<float> SceneLeaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        IsLoading = false;
        SceneLeaving = null;
    }

    // The version heads the Player.log, for the bug reports
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LogVersion() {
        Debug.Log($"{Application.productName} {BuildInfo.Label} (Unity {Application.unityVersion}, {Application.platform})");
    }

    public static void LoadMainMenu() => Load(MainMenuScene);

    /// <summary>
    /// A new run: the suspended one is dropped
    /// </summary>
    /// <param name="seed">The seed chosen in the main menu (an unranked run, <see cref="Map.IsRanked"/>); 0 draws one</param>
    public static void StartRun(int seed = 0)
    {
        if (IsLoading) return;
        RunSave.StartNew();
        GameRandom.Request(seed);
        Load(GameScene);
    }

    /// <summary>
    /// Goes on with the suspended run (<see cref="RunSave"/>), if it can be read
    /// </summary>
    /// <returns>False if the save could not be resumed (unreadable, or from another version: it is deleted)</returns>
    public static bool ContinueRun()
    {
        if (IsLoading) return true;
        if (!RunSave.Resume()) return false;
        Load(GameScene);
        return true;
    }

    public static void Quit() => Application.Quit();

    private static void Load(int sceneIndex)
    {
        if (IsLoading) return;
        IsLoading = true;
        //Leaving from the pause menu, or during a slow motion
        GameTime.SetPaused(false);
        GameTime.Clear();
        ScreenTransition.LoadScene(sceneIndex, () => IsLoading = false, new ScreenTransition.Options {
            // The original release cut to the loaded scene
            Instant = !Edition.Profile.sceneWipe,
            OnCovering = seconds => { if (seconds > 0) SceneLeaving?.Invoke(seconds); },
            // The wipe of an edition without the extra interface sounds (the Classic) is silent
            Sounds = () => Edition.Profile.extraUISounds,
        });
    }
}
