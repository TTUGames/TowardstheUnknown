using Laconiq.UITK;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Covers the screen with a <see cref="SlantedWipe"/>, loads a scene in the background or changes what is shown
/// (the <see cref="Edition"/>), then reveals it; a scene load is a cut when the edition's profile has no sceneWipe. Created by <see cref="GameFlow"/> and the options, kept across a load;
/// the wipe blocks the pointer while it is shown
/// </summary>
public class SceneTransition : MonoBehaviour
{
    // Above every other document of the panel
    private const float SortingOrder = 1000;

    private SlantedWipe wipe;
    private static int playing;
    // The transition covering the screen, for ShowLoading
    private static SceneTransition covering;
    private VisualElement loading;
    private Label loadingPercent;
    private bool loadingNow;
    // What the cover waits for, from 0 to 1, shown beside the diamond; null when unknown (a scene's load)
    private static Func<float> loadingProgress;
    // How long the announcement after the reveal stays, then fades out (UssTime), set on it by Common.uss
    private static readonly CustomStyleProperty<string> showDurationProperty = new("--show-duration");
    private static readonly CustomStyleProperty<string> hideDurationProperty = new("--hide-duration");
    // A long cover shows it is working: a diamond turning in a corner, from then on (--loading-delay of .loading-diamond)
    private static readonly CustomStyleProperty<string> loadingDelayProperty = new("--loading-delay");
    private const float LoadingTurnSpeed = 270;

    /// <summary>
    /// A transition covers the screen, or is about to
    /// </summary>
    public static bool IsPlaying => playing > 0;

    /// <summary>
    /// The wipe of a scene load starts covering the screen, with the real seconds it takes: the scene left fades its sounds out
    /// over it (<see cref="FadeOnSceneLeave"/>). Not raised by a cut
    /// </summary>
    public static event Action<float> SceneLeaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        playing = 0;
        covering = null;
        loadingProgress = null;
        SceneLeaving = null;
    }

    /// <summary>
    /// Shows the loading diamond at once, without its delay nor its fade: the change behind the wipe is about to block on one
    /// long frame (an edition shown for the first time compiles its pipeline states as it renders), during which the
    /// diamond can't turn; drawn on the next frame, it stays on screen meanwhile. Nothing in a cut
    /// </summary>
    /// <summary>
    /// Tells how far the work behind the cover is, from 0 to 1, written beside the loading diamond ("42 %") while it shows;
    /// null hides it. Cleared when the cover lifts
    /// </summary>
    public static void SetProgress(Func<float> progress) => loadingProgress = progress;

    public static void ShowLoading()
    {
        if (covering == null || covering.loading == null) return;
        covering.loadingNow = true;
        covering.loading.AddToClassList("loading-diamond--now");
        covering.loading.AddToClassList("loading-diamond--shown");
    }

    /// <summary>
    /// Loads the build scene <paramref name="sceneIndex"/> behind a wipe, then calls <paramref name="onDone"/>
    /// </summary>
    public static void Play(int sceneIndex, Action onDone)
    {
        SceneTransition transition = Create();
        // The original release cut to the loaded scene
        transition.wipe.Instant = !Edition.Profile.sceneWipe;
        transition.wipe.Covering += () => SceneLeaving?.Invoke(transition.wipe.Duration);
        transition.Run(LoadScene(sceneIndex), onDone);
    }

    /// <summary>
    /// Runs <paramref name="whileCovered"/> behind a wipe, then calls <paramref name="onDone"/> once the screen is revealed, and
    /// shows the text <paramref name="announcement"/> gives then, if any, a moment at the top of the screen. A long change
    /// spreads over frames, so that the loading diamond turns
    /// </summary>
    public static void Play(IEnumerator whileCovered, Action onDone, Func<string> announcement = null) =>
        Create().Run(whileCovered, onDone, announcement);

    private static SceneTransition Create()
    {
        // Inactive until configured: the UIDocument joins its panel in OnEnable
        GameObject go = new GameObject(nameof(SceneTransition));
        go.SetActive(false);
        DontDestroyOnLoad(go);
        UIDocument document = go.AddComponent<UIDocument>();
        document.panelSettings = GameAssets.Instance.panelSettings;
        document.sortingOrder = SortingOrder;
        SceneTransition transition = go.AddComponent<SceneTransition>();
        go.SetActive(true);

        // The wipe of the room transitions (Common.uss)
        transition.wipe = new SlantedWipe();
        transition.wipe.AddToClassList("slanted-wipe");
        transition.wipe.AddToClassList("stretch");
        document.rootVisualElement.Add(transition.wipe);
        // A cut (EditionProfile.sceneWipe off) is silent, and so is the wipe of an edition without the extra interface sounds
        // (the Classic), read as each step plays: a switch to the Anniversary covers silently and reveals with its sound
        UISounds sounds = GameAssets.Instance.uiSounds;
        if (sounds != null)
        {
            transition.wipe.Covering += () => { if (Edition.Profile.extraUISounds) sounds.wipeCover.Post(go); };
            transition.wipe.Revealing += () => { if (Edition.Profile.extraUISounds) sounds.wipeReveal.Post(go); };
        }
        return transition;
    }

    private void Run(IEnumerator whileCovered, Action onDone, Func<string> announcement = null) => StartCoroutine(Transition(whileCovered, onDone, announcement));

    private IEnumerator Transition(IEnumerator whileCovered, Action onDone, Func<string> announcement)
    {
        playing++;
        yield return wipe.Cover(unscaledTime: true);
        // The cover's last step is not drawn yet: what follows may block for a while (a scene's load, the Classic's assets
        // and shaders on the first switch), and would freeze the screen on the bands just short of covering it
        yield return null;
        // A cut (the Classic) shows nothing while it loads
        loading = wipe.Instant ? null : AddLoadingDiamond();
        covering = this;
        bool covered = true;
        if (loading != null) StartCoroutine(TurnLoadingDiamond(loading, loadingPercent, () => covered, () => loadingNow));
        yield return whileCovered;
        covered = false;
        covering = null;
        loadingProgress = null;
        loading?.RemoveFromHierarchy();
        loadingPercent?.RemoveFromHierarchy();
        loading = null;
        yield return wipe.Reveal(unscaledTime: true);
        playing--;
        onDone?.Invoke();
        if (announcement != null) yield return Announce(announcement());
        Destroy(gameObject);
    }

    private VisualElement AddLoadingDiamond()
    {
        var diamond = new VisualElement { pickingMode = PickingMode.Ignore };
        diamond.AddToClassList("loading-diamond");
        GetComponent<UIDocument>().rootVisualElement.Add(diamond);
        loadingPercent = new Label { pickingMode = PickingMode.Ignore };
        loadingPercent.AddToClassList("loading-percent");
        GetComponent<UIDocument>().rootVisualElement.Add(loadingPercent);
        return diamond;
    }

    // Shown once the cover lasts, turning in real time while the screen stays covered, with the progress beside it if known
    private static IEnumerator TurnLoadingDiamond(VisualElement diamond, Label percent, Func<bool> covered, Func<bool> now)
    {
        // Once its style is resolved
        yield return null;
        diamond.customStyle.TryGetSeconds(loadingDelayProperty, out float delay);
        float start = Time.unscaledTime;
        while (covered())
        {
            float time = Time.unscaledTime - start;
            bool shown = time >= delay || now();
            diamond.EnableInClassList("loading-diamond--shown", shown);
            diamond.style.rotate = new Rotate(45 + time * LoadingTurnSpeed);
            percent.EnableInClassList("loading-diamond--shown", shown && loadingProgress != null);
            if (loadingProgress != null) percent.text = OptionsView.Percent(Mathf.Clamp01(loadingProgress()) * 100);
            yield return null;
        }
    }

    /// <summary>
    /// A label at the top of the 16:9 area (edition-toast of Common.uss, the Classic's plain rectangle) that fades in, stays,
    /// then fades out; it ignores the pointer, and the transition no longer counts as playing meanwhile
    /// </summary>
    private IEnumerator Announce(string text)
    {
        var area = new VisualElement { pickingMode = PickingMode.Ignore };
        area.AddToClassList("stretch");
        var toast = new SlantedLabel { text = text, pickingMode = PickingMode.Ignore, corners = Corners.TopLeft | Corners.BottomRight };
        toast.AddToClassList("edition-toast");
        toast.AddToClassList("panel");
        area.Add(toast);
        GetComponent<UIDocument>().rootVisualElement.Add(area);
        MenuScreen.Setup(area, gameObject, GameAssets.Instance.uiSounds, originalSounds: false);
        // Once its style is resolved, so that its opacity transitions
        yield return null;
        toast.AddToClassList("edition-toast--shown");
        toast.customStyle.TryGetSeconds(showDurationProperty, out float show);
        yield return new WaitForSecondsRealtime(show);
        toast.RemoveFromClassList("edition-toast--shown");
        toast.customStyle.TryGetSeconds(hideDurationProperty, out float hide);
        yield return new WaitForSecondsRealtime(hide);
    }

    private static IEnumerator LoadScene(int sceneIndex)
    {
        yield return SceneManager.LoadSceneAsync(sceneIndex);
        // Lets the new scene run its Start (the map loads its first room)
        yield return null;
        // Then stays while its first frames are long (on Metal, its pipeline states compile as they first render), so that
        // the reveal is smooth: a few short frames in a row, or SettleTimeout seconds at most
        float end = Time.realtimeSinceStartup + SettleTimeout;
        int settled = 0;
        while (settled < SettledFrames && Time.realtimeSinceStartup < end)
        {
            yield return null;
            settled = Time.unscaledDeltaTime <= LongFrame ? settled + 1 : 0;
        }
    }

    // A frame longer than this, in seconds, is a hitch the reveal waits out
    private const float LongFrame = 1 / 20f;
    private const int SettledFrames = 3;
    private const float SettleTimeout = 1;
}
