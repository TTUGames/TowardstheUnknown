using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Laconiq.Core;
using Laconiq.Input;
using Laconiq.Settings;
using Laconiq.UITK;
using Laconiq.Localization;

/// <summary>
/// Binds the settings view (Assets/UI/Menus/Options.uxml) shared by the main menu and the pause menu
/// </summary>
public class OptionsView
{
    private const string SelectedLanguageClassName = "outline-button--selected";
    private const string RelocalizingClassName = "options--relocalizing";
    // Milliseconds the faded texts hold before fading back in: long enough for the style to take it
    private const long RelocalizingHold = 60;

    // The UI keys of the choices, by value
    private static readonly string[] textSizeKeys = { "@OptionsTextNormal", "@OptionsTextLarge", "@OptionsTextLarger" };
    private static readonly string[] displayModeKeys = { "@OptionsWindowed", "@OptionsBorderless", "@OptionsExclusive" };
    private static readonly string[] airKeys = { "@OptionsOff", "@OptionsQualityLow", "@OptionsQualityHigh" };
    private static readonly string[] shadowKeys = { "@OptionsQualityLow", "@OptionsQualityHigh" };
    private static readonly string[] backgroundAudioKeys = { "@OptionsBackgroundKeep", "@OptionsBackgroundLower", "@OptionsBackgroundMute" };

    private readonly VisualElement root;
    private readonly VisualElement languages;
    private readonly VisualElement editions;
    private readonly PageTabs tabs;
    private readonly List<VisualElement> pages;
    private readonly OptionBindings bindings;
    // The settings by control, for the reset of a page
    private readonly List<(VisualElement control, Setting setting)> settings = new();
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
        bindings = new OptionBindings(root);
        BindGame();
        BindVideo();
        BindQuality();
        BindAudio();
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

        SettingsRegistry.Changed += ShowStates;
        root.RegisterCallback<DetachFromPanelEvent>(_ => SettingsRegistry.Changed -= ShowStates);

        languages = root.Q("Languages");
        foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
        {
            SlantedButton button = AddChoice(languages, locale);
            button.text = Loc.DisplayName(locale);
            button.clicked += () => {
                Loc.SelectLanguage(locale);
                HighlightLanguage();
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
            bindings.Refresh();
            view.AddToClassList(RelocalizingClassName);
            view.schedule.Execute(() => view.RemoveFromClassList(RelocalizingClassName)).StartingIn(RelocalizingHold);
        }
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        root.RegisterCallback<DetachFromPanelEvent>(_ => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged);
    }

    private void BindGame()
    {
        Bind("ScreenShake", ComfortSettings.ScreenShake);
        Bind("ReduceImpact", ComfortSettings.ReducedImpact);
        Bind("Flashes", ComfortSettings.Flashes);
        Bind("TooltipDelay", ComfortSettings.TooltipDelay, OptionRows.Percent);
        Bind("ReducedMotion", ComfortSettings.ReducedMotion);
        Bind("TextSize", ComfortSettings.TextSize, size => textSizeKeys[size]);
    }

    private void BindVideo()
    {
        Bind("Luminosity", ComfortSettings.Brightness, OptionRows.Percent);
        Bind("Contrast", ComfortSettings.Contrast, contrast => (contrast > 0 ? "+" : "") + OptionRows.Percent(contrast / 100));
        // The name, the logo, then the slider
        root.Q("Calibration").PlaceBehind(root.Q<SettingSlider>("Luminosity").Slider);
        bindings.Bind(Control<OptionCycler>("Fullscreen", DisplaySettings.Mode), DisplaySettings.Mode, mode => displayModeKeys[(int)mode]);
        bindings.Bind(Control<OptionCycler>("Resolution", DisplaySettings.Resolution),
            () => DisplaySettings.Resolutions.Select(DisplaySettings.ResolutionText).ToList(),
            () => DisplaySettings.ResolutionIndex, index => DisplaySettings.ResolutionIndex = index);
        Bind("VSync", DisplaySettings.VSync);
        bindings.Bind(Control<OptionCycler>("FrameRateCap", DisplaySettings.FrameRateCap), FrameRateTexts,
            () => DisplaySettings.FrameRateIndex, index => DisplaySettings.FrameRateIndex = index);
    }

    private void BindQuality()
    {
        // The preset sets the details, which in turn make the preset or Custom
        bindings.Bind(Control<OptionCycler>("Quality", GraphicsQuality.Preset), GraphicsQuality.Preset);
        Bind("RenderScale", GraphicsQuality.RenderScale, OptionRows.Percent);
        Bind("ReducedParticles", ComfortSettings.ReducedParticles);
        Bind("AirQuality", GraphicsDetails.Air, step => airKeys[step]);
        Bind("AmbientOcclusion", GraphicsDetails.AmbientOcclusion);
        Bind("ShadowQuality", GraphicsDetails.Shadows, step => shadowKeys[step]);
        Bind("WaterReflections", GraphicsDetails.WaterReflections);
    }

    private void BindAudio()
    {
        Bind("MasterVolume", VolumeSettings.Channel(VolumeSettings.Master));
        Bind("MusicVolume", VolumeSettings.Channel(VolumeSettings.Music));
        Bind("SFXVolume", VolumeSettings.Channel(VolumeSettings.Sfx));
        Bind("AmbienceVolume", VolumeSettings.Channel(VolumeSettings.Ambiance));
        Bind("UIVolume", VolumeSettings.Channel(VolumeSettings.Ui));
        Bind("LowHealthAudio", GameSettings.LowHealthAudio);
        bindings.Bind(Control<OptionCycler>("BackgroundAudio", VolumeSettings.WhenUnfocused), VolumeSettings.WhenUnfocused, choice => backgroundAudioKeys[(int)choice]);
        Bind("MonoAudio", VolumeSettings.Mono);
    }

    // The control of a setting, by its name in Options.uxml
    private T Control<T>(string name, Setting setting) where T : VisualElement
    {
        var control = root.Q<T>(name);
        settings.Add((control, setting));
        return control;
    }

    private void Bind(string name, FloatSetting setting, Func<float, string> format = null) =>
        bindings.Bind(Control<SettingSlider>(name, setting), setting, format);

    private void Bind(string name, ChoiceSetting setting, Func<int, string> key) =>
        bindings.Bind(Control<OptionCycler>(name, setting), setting, key);

    private void Bind(string name, BoolSetting setting) => bindings.Bind(Control<OptionCycler>(name, setting), setting);

    // "60 i/s", the screen's rate last: "Écran (120 i/s)"
    private static List<string> FrameRateTexts()
    {
        IReadOnlyList<int> rates = DisplaySettings.FrameRates;
        return rates.Select((rate, index) =>
            string.Format(Localization.UI(index == rates.Count - 1 ? "OptionsFrameRateScreen" : "OptionsFrameRateValue"), rate)).ToList();
    }

    // What the bindings don't show: a switch on reads in the accent, the other choices stay plain; the calibration's logo
    private void ShowStates(Setting changed = null)
    {
        foreach (var (control, setting) in settings)
            if (setting is BoolSetting toggle) control.EnableInClassList(SelectedLanguageClassName, toggle.Value);
        GradeCalibration();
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
            SettingsRegistry.Save();
            return;
        }
        ShowPage(0);
        autoQualityResult.text = Localization.UI("OptionsAutoQualityHint");
        ShowLogErrors();
        HighlightLanguage();
        HighlightEdition();
        bindings.Refresh();
        ShowStates();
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
        QualityBenchmark.Run(null, result => {
            screen.style.display = StyleKeyword.Null;
            autoQuality.SetEnabled(true);
            autoQualityResult.text = string.Format(Localization.UI("OptionsAutoQualityDone"), UiText.Resolve(GraphicsQuality.PresetLabel(result.Level)),
                UnityEngine.Mathf.RoundToInt(result.RenderScale * 100), UnityEngine.Mathf.RoundToInt(result.FrameRate));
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

    // The calibration's logo as the 3D shows its color with the luminosity and contrast settings
    private void GradeCalibration()
    {
        if (calibrationMark == null) return;
        float exposure = BrightnessVolume.Exposure(ComfortSettings.Brightness.Value), contrast = ComfortSettings.Contrast.Value;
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

    // The settings of a page are those whose control it holds
    private void ResetToDefault(VisualElement shownPage)
    {
        foreach (var (control, setting) in settings)
            if (shownPage.Contains(control)) setting.Reset();
    }
}
