using System;
using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Laconiq.Core;
using Laconiq.Input;
using Laconiq.UITK;
using Laconiq.Localization;

/// <summary>
/// Binds the settings view (Assets/UI/Menus/Options.uxml) shared by the main menu and the pause menu
/// </summary>
public class OptionsView
{
    private const string SelectedLanguageClassName = "outline-button--selected";
    private const string ValueClassName = "setting__value";
    private const string RelocalizingClassName = "options--relocalizing";
    // Milliseconds the faded texts hold before fading back in: long enough for the style to take it
    private const long RelocalizingHold = 60;

    private readonly VisualElement root;
    private readonly VisualElement languages;
    private readonly VisualElement editions;
    private readonly PageTabs tabs;
    private readonly List<VisualElement> pages;
    private readonly SecondClick resetConfirm;
    private readonly ControlsPage controls;
    // The controls' page, which ControlsPage resets; the others reset the settings they hold
    private readonly VisualElement controlsPage;
    private readonly SlantedButton autoQuality;
    private readonly Label autoQualityResult;
    // The calibration's logo and its color at the default settings, from its style
    private readonly VisualElement calibrationMark;
    private UnityEngine.Color calibrationColor = UnityEngine.Color.black;
    private static readonly CustomStyleProperty<UnityEngine.Color> CalibrationColorProperty = new("--calibration-color");

    /// <param name="root">The Options.uxml instance</param>
    /// <param name="back">Called by the back button</param>
    public OptionsView(VisualElement root, Action back)
    {
        this.root = root;
        KeyText.Bind(root.Q<Label>("EditionShortcut"), "OptionsEditionShortcut", () => GameInput.Controls.Menus.SwitchEdition);
        foreach (GameSetting setting in Enum.GetValues(typeof(GameSetting)))
        {
            GameSetting boundSetting = setting;
            if (GameSettings.IsSwitch(setting))
                Switch(setting).clicked += () => {
                    // To the next value, back to the first after the last
                    GameSettings.Set(boundSetting, GameSettings.Next(boundSetting));
                    ShowSwitch(boundSetting);
                    // The sync changes the frame rates the cap offers
                    if (boundSetting == GameSetting.VSync) ShowSwitch(GameSetting.FrameRateCap);
                    // The preset sets the details, which in turn make the preset or Custom
                    if (Array.IndexOf(GraphicsQuality.Settings, boundSetting) >= 0) ShowQuality();
                };
            else
            {
                Slider slider = Slider(setting);
                slider.fill = true;
                // Its value, after it on its line
                var value = new Label();
                value.AddToClassList(ValueClassName);
                slider.parent.Add(value);
                slider.RegisterValueChangedCallback(evt => {
                    GameSettings.Set(boundSetting, evt.newValue);
                    value.text = FormatValue(boundSetting, evt.newValue);
                    if (boundSetting is GameSetting.Luminosity or GameSetting.Contrast) GradeCalibration();
                });
            }
        }
        // Resetting a page asks for a second click: a stray click would lose its settings
        var reset = root.Q<SlantedButton>("Reset");
        resetConfirm = new SecondClick(reset, "MenuConfirm");
        reset.clicked += () => {
            if (Edition.Profile.confirmations && !resetConfirm.Confirm()) return;
            if (pages[tabs.Shown] == controlsPage) controls.ResetToDefault();
            else ResetToDefault(pages[tabs.Shown]);
        };
        root.Q<Button>("Back").clicked += back;
        autoQuality = root.Q<SlantedButton>("AutoQuality");
        autoQualityResult = root.Q<Label>("AutoQualityResult");
        autoQuality.clicked += AutoQuality;
        root.Q<Button>("OpenLogs").clicked += ErrorLog.OpenFolder;
        var copyInfo = root.Q<SlantedButton>("CopyInfo");
        copyInfo.clicked += () => {
            UnityEngine.GUIUtility.systemCopyBuffer = Progress.BugReportInfo();
            Acknowledge(copyInfo, "OptionsCopyInfo", "OptionsCopied");
        };
        var hintsAgain = root.Q<SlantedButton>("ShowHintsAgain");
        hintsAgain.clicked += () => {
            Progress.ShowHintsAgain();
            Acknowledge(hintsAgain, "OptionsHintsAgain", "OptionsDone");
        };
        var erase = root.Q<SlantedButton>("EraseProgress");
        var eraseConfirm = new SecondClick(erase, "OptionsEraseConfirm");
        erase.clicked += () => {
            if (!eraseConfirm.Confirm()) return;
            Progress.Erase();
            Acknowledge(erase, "OptionsEraseProgress", "OptionsDone");
        };

        controlsPage = root.Q("Controls");
        controls = new ControlsPage(controlsPage);
        pages = root.Query(className: "options__page").ToList();
        tabs = new PageTabs(root.Query<Button>(className: "options-tab").ToList(), pages, root.Q<Label>("PreviousPageKey"), root.Q<Label>("NextPageKey"));
        tabs.Turned += _ => OnPageShown();

        calibrationMark = root.Q(className: "calibration__mark");
        calibrationMark.RegisterCallback<CustomStyleResolvedEvent>(_ => {
            if (calibrationMark.customStyle.TryGetValue(CalibrationColorProperty, out UnityEngine.Color color)) calibrationColor = color;
            GradeCalibration();
        });

        languages = root.Q("Languages");
        foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
        {
            SlantedButton button = AddChoice(languages, locale);
            button.text = Loc.DisplayName(locale);
            button.clicked += () => {
                Loc.SelectLanguage(locale);
                HighlightLanguage();
                // The values are written as the language writes numbers
                foreach (GameSetting setting in Enum.GetValues(typeof(GameSetting)))
                    if (!GameSettings.IsSwitch(setting)) ShowSlider(setting, GameSettings.Get(setting));
            };
        }

        editions = root.Q("Editions");
        foreach (GameEdition edition in Enum.GetValues(typeof(GameEdition)))
        {
            SlantedButton button = AddChoice(editions, edition);
            button.key = "Edition" + edition;
            // Behind the wipe of the transitions, which blocks the pointer meanwhile
            button.clicked += () => Edition.SwitchTo(edition);
        }
        // Also changed by its key while the options are shown
        void OnEditionChanged(GameEdition edition) => HighlightEdition();
        Edition.Changed += OnEditionChanged;
        root.RegisterCallback<DetachFromPanelEvent>(_ => Edition.Changed -= OnEditionChanged);

        // The texts rewritten in another language fade back in (the Classic's sheet keeps them as they are)
        VisualElement view = root.Q(className: "options");
        void OnLocaleChanged(Locale locale)
        {
            if (view == null || !IsShown) return;
            // Written by the code: the localized labels follow the language by themselves
            ShowLogErrors();
            view.AddToClassList(RelocalizingClassName);
            view.schedule.Execute(() => view.RemoveFromClassList(RelocalizingClassName)).StartingIn(RelocalizingHold);
        }
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        root.RegisterCallback<DetachFromPanelEvent>(_ => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged);
    }

    public bool IsShown => !root.ClassListContains("hidden");

    /// <summary>
    /// Adds a button of a row of choices (the languages, the editions), holding its value
    /// </summary>
    private static SlantedButton AddChoice(VisualElement row, object value)
    {
        var button = new SlantedButton { corners = Corners.TopLeft | Corners.BottomRight, userData = value };
        button.AddToClassList("outline-button");
        button.AddToClassList("panel");
        row.Add(button);
        return button;
    }

    public void Show(bool show)
    {
        root.EnableInClassList("hidden", !show);
        resetConfirm.Cancel();
        controls.Cancel();
        tabs.Listen(show);
        // The sliders write as they move: written to disk once the options close, so that a crash doesn't lose them
        if (!show)
        {
            Prefs.Save();
            return;
        }
        ShowPage(0);
        autoQualityResult.text = Localization.UI("OptionsAutoQualityHint");
        ShowLogErrors();
        HighlightLanguage();
        HighlightEdition();
        foreach (GameSetting setting in Enum.GetValues(typeof(GameSetting)))
            if (GameSettings.IsSwitch(setting)) ShowSwitch(setting);
            else ShowSlider(setting, GameSettings.Get(setting));
    }

    // The quality's switches and the render scale, after the preset or the automatic choice changed them
    private void ShowQuality()
    {
        foreach (GameSetting setting in GraphicsQuality.Settings) ShowSwitch(setting);
        ShowSlider(GameSetting.RenderScale, GameSettings.Get(GameSetting.RenderScale));
    }

    // Tries the presets on this machine and keeps the one that holds the frame rate, the render scale lowered if none does
    private void AutoQuality()
    {
        if (QualityBenchmark.Running) return;
        autoQuality.SetEnabled(false);
        // The menu's blurred panels cost more than the 3D on a weak machine: the game is measured without them, so the
        // menu is hidden meanwhile (the whole screen of the options, down to its document's root)
        VisualElement screen = root;
        while (screen.parent != null && screen.parent != screen.panel.visualTree) screen = screen.parent;
        screen.style.display = DisplayStyle.None;
        QualityBenchmark.Run(
            ShowQuality,
            result => {
                screen.style.display = StyleKeyword.Null;
                autoQuality.SetEnabled(true);
                autoQualityResult.text = string.Format(Localization.UI("OptionsAutoQualityDone"), Localization.UI(GraphicsQuality.PresetKeys[result.preset]), UnityEngine.Mathf.RoundToInt(result.renderScale), UnityEngine.Mathf.RoundToInt(result.fps));
                ShowQuality();
            });
    }

    private static readonly CustomStyleProperty<string> acknowledgeDurationProperty = new("--acknowledge-duration");

    // The button reads what it did for a moment (--acknowledge-duration), then its key again
    private static void Acknowledge(SlantedButton button, string key, string doneKey)
    {
        button.key = doneKey;
        button.schedule.Execute(() => button.key = key).StartingIn(button.customStyle.Milliseconds(acknowledgeDurationProperty, 1500));
    }

    // How many errors were logged since the launch, so that a player knows a bug report is worth it
    private void ShowLogErrors()
    {
        int count = ErrorLog.Count;
        root.Q<Label>("LogErrors").text = count > 0 ? Localization.UI("OptionsLogErrors", count) : "";
    }

    private void ShowPage(int index)
    {
        tabs.Show(index);
        OnPageShown();
    }

    // The reset asked for, and a key awaited, belonged to the page left
    private void OnPageShown()
    {
        resetConfirm.Cancel();
        controls.Cancel();
        if (pages[tabs.Shown] == controlsPage) controls.Refresh();
    }

    private SlantedButton Switch(GameSetting setting) => root.Q<SlantedButton>(setting.ToString());

    private void ShowSwitch(GameSetting setting)
    {
        float value = GameSettings.Get(setting);
        SlantedButton button = Switch(setting);
        string key = GameSettings.ChoiceKey(setting, value);
        button.key = key;
        if (key == null) button.text = GameSettings.ChoiceText(setting, value);
        // A switch on reads in the accent; the other choices stay plain
        button.EnableInClassList(SelectedLanguageClassName, key == "OptionsOn");
    }

    private void HighlightLanguage()
    {
        foreach (VisualElement button in languages.Children())
            button.EnableInClassList(SelectedLanguageClassName, (Locale)button.userData == LocalizationSettings.SelectedLocale);
    }

    private void HighlightEdition()
    {
        foreach (VisualElement button in editions.Children())
            button.EnableInClassList(SelectedLanguageClassName, (GameEdition)button.userData == Edition.Current);
    }

    private Slider Slider(GameSetting setting) => root.Q<Slider>(setting.ToString());

    private void ShowSlider(GameSetting setting, float value)
    {
        Slider slider = Slider(setting);
        slider.SetValueWithoutNotify(value);
        slider.parent.Q<Label>(className: ValueClassName).text = FormatValue(setting, value);
        if (setting is GameSetting.Luminosity or GameSetting.Contrast) GradeCalibration();
    }

    // The calibration's logo as the 3D shows its color with the luminosity and contrast settings
    private void GradeCalibration()
    {
        if (calibrationMark == null) return;
        float exposure = GameSettings.Get(GameSetting.Luminosity), contrast = GameSettings.Get(GameSetting.Contrast);
        UnityEngine.Color linear = calibrationColor.linear;
        var graded = new UnityEngine.Color(Grade(linear.r, exposure, contrast), Grade(linear.g, exposure, contrast), Grade(linear.b, exposure, contrast));
        calibrationMark.style.unityBackgroundImageTintColor = graded.gamma;
    }

    // URP's color grading of a linear value: the post exposure (2 to its stops), then the contrast around the middle grey in
    // ACEScc's log space (ALEXA LogC), as its color lookup does
    private static float Grade(float linear, float exposure, float contrast)
    {
        const float cut = 0.011361f, a = 5.555556f, b = 0.047996f, c = 0.244161f, d = 0.386036f, e = 5.301883f, f = 0.092819f;
        const float middleGrey = 0.4135884f;
        float x = linear * UnityEngine.Mathf.Pow(2, exposure);
        float log = x > cut ? c * UnityEngine.Mathf.Log10(a * x + b) + d : e * x + f;
        log = (log - middleGrey) * (1 + contrast / 100) + middleGrey;
        float graded = log > e * cut + f ? (UnityEngine.Mathf.Pow(10, (log - d) / c) - b) / a : (log - f) / e;
        return UnityEngine.Mathf.Max(0, graded);
    }

    /// <summary>
    /// A slider's value as shown after it, in percent as the selected language writes them: the volumes and the shake, the
    /// luminosity as the image's brightness (its exposure, in stops, turned into a factor: 100 % untouched), the contrast signed
    /// </summary>
    private static string FormatValue(GameSetting setting, float value) => setting switch {
        GameSetting.Luminosity => Loc.Percent(UnityEngine.Mathf.Pow(2, value)),
        GameSetting.Contrast => (UnityEngine.Mathf.RoundToInt(value) > 0 ? "+" : "") + Loc.Percent(value / 100),
        _ => Loc.Percent(value / 100),
    };

    // The settings of a page are those whose control it holds, named after them (Options.uxml)
    private void ResetToDefault(VisualElement shownPage)
    {
        foreach (GameSetting setting in Enum.GetValues(typeof(GameSetting)))
        {
            if (shownPage.Q(setting.ToString()) == null) continue;
            float value = GameSettings.Default(setting);
            GameSettings.Set(setting, value);
            if (GameSettings.IsSwitch(setting)) ShowSwitch(setting);
            else ShowSlider(setting, value);
        }
    }
}
