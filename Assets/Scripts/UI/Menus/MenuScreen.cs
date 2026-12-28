using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Laconiq.UITK;
using Laconiq.Settings;

/// <summary>
/// Behaviours shared by the UI Toolkit menus
/// </summary>
public static class MenuScreen
{
    public const string CapsClassName = MenuBehaviours.CapsClass;
    // In capitals with the original's case only (EditionProfile.originalCase), or only without it
    private const string OriginalCapsClassName = "caps--original";
    private const string NewCapsClassName = "caps--new";
    public const string ClassicClassName = "classic";
    private const string ReducedMotionClassName = "reduced-motion";
    // Between two ticks of a moving slider, in real time (UssTime), set on it by Common.uss
    private static readonly CustomStyleProperty<string> tickIntervalProperty = new("--tick-interval");
    // Between the appearance of two buttons of a menu list (UssTime), set on it by Common.uss
    private static readonly CustomStyleProperty<string> staggerDelayProperty = new("--stagger-delay");

    /// <summary>
    /// Keeps the screen in the 16:9 area, follows the edition (the classic class), plays the hover and click sounds of the
    /// buttons (the hover's as a slider moves) and uppercases the texts with the caps class (USS has no text-transform)
    /// </summary>
    /// <param name="originalSounds">Whether the original's buttons of this screen played the sounds: otherwise only the
    /// editions with <see cref="EditionProfile.extraUISounds"/> play them</param>
    public static void Setup(VisualElement root, GameObject soundEmitter, UISounds sounds, bool originalSounds = true)
    {
        bool Sounds() => originalSounds || Edition.Profile.extraUISounds;

        // Alt+Enter changes the display mode: the focused button must not take its Enter
        root.RegisterCallback<NavigationSubmitEvent>(evt => {
            if (evt.altKey) evt.StopImmediatePropagation();
        }, TrickleDown.TrickleDown);
        Letterbox.Fit(root);
        FollowEdition(root);
        FollowSettings(root);
        StaggerMenuLists(root);

        // Enter events don't bubble: they are caught on their way down to the hovered button
        root.RegisterCallback<PointerEnterEvent>(evt => {
            if (IsButton(evt.target) && ((VisualElement)evt.target).enabledInHierarchy && Sounds())
                sounds.buttonHover.Post(soundEmitter);
        }, TrickleDown.TrickleDown);
        root.RegisterCallback<ClickEvent>(evt => {
            if (IsButton(evt.target) && Sounds())
                sounds.buttonClick.Post(soundEmitter);
        });
        // A slider ticks as it moves, at most every --tick-interval
        float lastTick = float.NegativeInfinity;
        root.RegisterCallback<ChangeEvent<float>>(evt => {
            if (evt.target is not Slider slider || !Edition.Profile.extraUISounds) return;
            slider.customStyle.TryGetSeconds(tickIntervalProperty, out float interval);
            if (Time.unscaledTime - lastTick < interval) return;
            lastTick = Time.unscaledTime;
            sounds.buttonHover.Post(soundEmitter);
        }, TrickleDown.TrickleDown);
        // The focus moved by the keyboard or the gamepad sounds as a hover; a focus given by the code or a click doesn't
        bool navigating = false;
        root.RegisterCallback<NavigationMoveEvent>(_ => {
            navigating = true;
            root.schedule.Execute(() => navigating = false);
        }, TrickleDown.TrickleDown);
        root.RegisterCallback<FocusInEvent>(evt => {
            if (navigating && IsButton(evt.target) && Sounds())
                sounds.buttonHover.Post(soundEmitter);
            navigating = false;
        }, TrickleDown.TrickleDown);
        // The focus a click gives is only kept for the keyboard and the gamepad; the caps texts are uppercased, those arriving later too
        MenuBehaviours.Setup(root, new MenuBehaviours.Options { Sounds = false, StaggerLists = false });
    }

    // The settings' choices are buttons too
    private static bool IsButton(IEventHandler target) => target is Button or SlantedCycler;

    /// <summary>
    /// The <c>classic</c> class on the root while the Classic edition is shown: the Classic sheets (Classic.uss and its area
    /// sheets, put on the root by <see cref="ClassicStyles"/>) restyle the screen under it
    /// </summary>
    private static void FollowEdition(VisualElement root)
    {
        void Show(GameEdition edition)
        {
            root.EnableInClassList(ClassicClassName, edition == GameEdition.Classic);
            FollowCase(root);
        }

        Show(Edition.Current);
        Edition.Changed += Show;
        if (root.panel != null) ClassicStyles.Attach(root);
        root.RegisterCallback<DetachFromPanelEvent>(_ => {
            Edition.Changed -= Show;
            ClassicStyles.Detach(root);
        });
        root.RegisterCallback<AttachToPanelEvent>(_ => {
            Edition.Changed -= Show;
            Edition.Changed += Show;
            Show(Edition.Current);
            ClassicStyles.Attach(root);
        });
    }

    // The caps class on the texts whose case follows the edition's (EditionProfile.originalCase); a text losing it gets its
    // localized text back, which the caps class had rewritten
    private static void FollowCase(VisualElement root)
    {
        bool original = Edition.Profile.originalCase;
        void Apply(TextElement text, bool caps)
        {
            if (text.ClassListContains(CapsClassName) == caps) return;
            text.EnableInClassList(CapsClassName, caps);
            if (caps) text.text = MenuBehaviours.UppercaseOutsideTags(text.text);
            else if (text is ILocalizedText localized) localized.key = localized.key;
        }
        root.Query<TextElement>(className: OriginalCapsClassName).ForEach(text => Apply(text, original));
        root.Query<TextElement>(className: NewCapsClassName).ForEach(text => Apply(text, !original));
    }

    /// <summary>
    /// The settings' classes on the root: <c>reduced-motion</c> while the reduced animations setting is on (the sheets' rules
    /// under it keep the sliding elements in place, they only fade, and the panels move at once) and the text size's
    /// (text-scale-115, text-scale-130), under which Common.uss redefines the small and middle font size tokens
    /// </summary>
    private static void FollowSettings(VisualElement root)
    {
        void Show(Setting setting)
        {
            root.EnableInClassList(ReducedMotionClassName, ComfortSettings.ReducedMotion);
            ComfortSettings.ApplyTextSize(root);
        }

        Show(null);
        SettingsRegistry.Changed += Show;
        root.RegisterCallback<DetachFromPanelEvent>(_ => SettingsRegistry.Changed -= Show);
        root.RegisterCallback<AttachToPanelEvent>(_ => {
            SettingsRegistry.Changed -= Show;
            SettingsRegistry.Changed += Show;
            Show(null);
        });
    }

    /// <summary>
    /// The buttons of the menu lists slide in one after the other (transitions of Common.uss: translate, opacity, color),
    /// --stagger-delay apart: set at once if the list's style is resolved, and again each time it is
    /// </summary>
    private static void StaggerMenuLists(VisualElement root)
    {
        root.Query(className: "menu-list").ForEach(list => {
            void Stagger()
            {
                list.customStyle.TryGetSeconds(staggerDelayProperty, out float stagger);
                int index = 0;
                foreach (VisualElement child in list.Children())
                {
                    if (child is not MenuButton) continue;
                    float delay = stagger * index++;
                    child.style.transitionDelay = new List<TimeValue> { new(delay), new(delay), new(0) };
                }
            }
            Stagger();
            list.RegisterCallback<CustomStyleResolvedEvent>(_ => Stagger());
        });
    }
}
