using Laconiq.UITK;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Sets up com.laconiq.uitk's <see cref="ScreenTransition"/>, the wipe of the scene loads (<see cref="GameFlow"/>) and of the
/// edition switch (<see cref="Edition.SwitchTo"/>): in the game's panel, the <see cref="SlantedWipe"/> of the room changes
/// (slanted-wipe of Common.uss, the Classic's plain fade), the loading diamond turning in a corner as the indicator, and the
/// wipe's sounds (<see cref="UISounds.wipeCover"/>, <see cref="UISounds.wipeReveal"/>) on the package's
/// <see cref="UiSounds"/>
/// </summary>
public static class TransitionSetup
{
    private const float LoadingTurnSpeed = 270;
    // The diamond of the transition under way, for ShowLoading
    private static VisualElement diamond;
    private static GameObject soundEmitter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        diamond = null;
        soundEmitter = null;
    }

    // After the package forgets its sound listeners (SubsystemRegistration)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Configure()
    {
        ScreenTransition.PanelSettings = GameAssets.Instance.panelSettings;
        ScreenTransition.Effect = () => {
            var wipe = new SlantedWipe();
            wipe.AddToClassList("slanted-wipe");
            return wipe;
        };
        ScreenTransition.LoadingIndicator = CreateDiamond;
        UiSounds.Played += OnSound;
    }

    /// <summary>
    /// Shows the loading diamond at once, without its delay nor its fade: the change behind the wipe is about to block on one
    /// long frame (an edition shown for the first time compiles its pipeline states as it renders), during which the diamond
    /// can't turn; yield one frame after it, so that it is drawn and stays on screen meanwhile. Nothing in a cut
    /// </summary>
    public static void ShowLoading()
    {
        ScreenTransition.ShowLoading();
        diamond?.AddToClassList("loading-diamond--now");
    }

    // A square turned to a diamond, turning in real time while it is on screen (--loading-delay of .loading-diamond)
    private static VisualElement CreateDiamond()
    {
        var element = new VisualElement();
        element.AddToClassList("loading-diamond");
        float start = Time.unscaledTime;
        element.schedule.Execute(() => element.style.rotate = new Rotate(45 + (Time.unscaledTime - start) * LoadingTurnSpeed)).Every(0);
        element.RegisterCallback<DetachFromPanelEvent>(_ => { if (diamond == element) diamond = null; });
        diamond = element;
        return element;
    }

    private static void OnSound(UiSound sound, VisualElement source)
    {
        UISounds sounds = GameAssets.Instance.uiSounds;
        if (sounds == null) return;
        if (sound == UiSound.TransitionCover) sounds.wipeCover.Post(Emitter());
        else if (sound == UiSound.TransitionReveal) sounds.wipeReveal.Post(Emitter());
    }

    // The wipe outlives the scenes: so does the object its sounds play on
    private static GameObject Emitter()
    {
        if (soundEmitter != null) return soundEmitter;
        soundEmitter = new GameObject("TransitionSounds");
        Object.DontDestroyOnLoad(soundEmitter);
        return soundEmitter;
    }
}
