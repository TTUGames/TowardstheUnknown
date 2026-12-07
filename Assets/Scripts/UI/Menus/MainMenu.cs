using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

/// <summary>
/// The main menu (Assets/UI/Menus/MainMenu.uxml): home, options, the last runs' history (<see cref="RunHistoryView"/>), the
/// compendium of the enemies and artifacts discovered (<see cref="CompendiumView"/>), credits and the disclaimer shown on the
/// first launch.
/// A badge in a corner of the home gives the version and the edition played, and opens the options where it is chosen
/// With a suspended run (<see cref="RunSave"/>), Continue goes on with it and Play
/// asks for a second click before dropping it. A seed typed in the bottom left field starts Play's run on it, unranked
/// (<see cref="Map.IsRanked"/>)
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const string DisclaimerSeenKey = "DisclaimerSeen";

    [SerializeField] private UIDocument document;
    [SerializeField] private UISounds sounds;
    [SerializeField, Tooltip("Every artifact: the history draws the runs' final grids")] private ArtifactCatalog catalog;
    [SerializeField, Tooltip("The rarities' colors of the artifact pieces")] private RarityPalette rarityPalette;
    [SerializeField, Tooltip("The enemies and artifacts the compendium lists")] private CompendiumData compendium;

    private VisualElement home;
    private VisualElement optionsScreen;
    private VisualElement credits;
    private VisualElement historyScreen;
    private RunHistoryView history;
    private VisualElement compendiumScreen;
    private CompendiumView compendiumView;
    private VisualElement disclaimer;
    private OptionsView options;
    private SlantedButton badge;
    private MenuButton continueButton;
    private SecondClick newRunConfirm;
    private TextField seedField;

    // The UIDocument builds its tree in OnEnable, before any Start
    private void Start()
    {
        VisualElement root = document.rootVisualElement;
        home = root.Q("Home");
        optionsScreen = root.Q("OptionsScreen");
        credits = root.Q("Credits");
        disclaimer = root.Q("Disclaimer");
        historyScreen = root.Q("History");
        history = new RunHistoryView(historyScreen, catalog, rarityPalette, () => CanContinue, ShowHome);
        compendiumScreen = root.Q("Compendium");
        compendiumView = new CompendiumView(compendiumScreen, compendium, rarityPalette, ShowHome);
        options = new OptionsView(optionsScreen.Q("Options").parent, ShowHome);
        MenuScreen.Setup(root, gameObject, sounds);

        continueButton = home.Q<MenuButton>("Continue");
        continueButton.clicked += GameFlow.ContinueRun;
        var play = home.Q<MenuButton>("Play");
        newRunConfirm = new SecondClick(play, "MenuConfirm");
        play.clicked += () => {
            // Dropping a suspended run always asks for a second click, in every edition: the Classic's Continue is new too
            if (!CanContinue || newRunConfirm.Confirm()) GameFlow.StartRun(ReadSeed());
        };
        seedField = home.Q<TextField>("SeedField");
        seedField.RegisterValueChangedCallback(OnSeedTyped);
        RefreshSeedPlaceholder();
        Edition.Changed += OnEditionChanged;
        home.Q<Button>("OpenOptions").clicked += ShowOptions;
        badge = home.Q<SlantedButton>("EditionBadge");
        badge.clicked += ShowOptions;
        RefreshBadge(Edition.Current);
        Edition.Changed += RefreshBadge;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        home.Q<Button>("OpenHistory").clicked += ShowHistory;
        home.Q<Button>("OpenCompendium").clicked += ShowCompendium;
        home.Q<Button>("OpenCredits").clicked += ShowCredits;
        home.Q<Button>("Quit").clicked += GameFlow.Quit;
        credits.Q<Button>("CloseCredits").clicked += ShowHome;
        disclaimer.Q<Button>("CloseDisclaimer").clicked += CloseDisclaimer;

        ShowHome();
        if (Prefs.GetInt(DisclaimerSeenKey, 0) == 0)
            Show(disclaimer);
    }

    private void OnDestroy()
    {
        Edition.Changed -= RefreshBadge;
        Edition.Changed -= OnEditionChanged;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        options?.Show(false);
        compendiumView?.Show(false);
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshBadge(Edition.Current);
        RefreshBest();
        RefreshSeedPlaceholder();
        if (historyScreen.ClassListContains("open")) history.Refresh();
        if (compendiumScreen.ClassListContains("open")) compendiumView.Refresh();
    }

    private void RefreshSeedPlaceholder() => seedField.textEdition.placeholder = Localization.UI("SeedRandom");

    // Digits only, a seed being a positive int; a seed typed says its run is unranked
    private void OnSeedTyped(ChangeEvent<string> change)
    {
        string digits = new string(change.newValue.Where(char.IsDigit).ToArray());
        if (digits != change.newValue) seedField.SetValueWithoutNotify(digits);
        home.Q("SeedUnranked").EnableInClassList("hidden", ReadSeed() == 0);
    }

    /// <summary>
    /// The seed typed in the field, 0 if none (or out of range): the run draws one
    /// </summary>
    private int ReadSeed() => int.TryParse(seedField.value, out int seed) && seed > 0 ? seed : 0;

    // "v2.0.0 · Anniversary"
    private void RefreshBadge(GameEdition edition) => badge.text = $"v{Application.version} · {Localization.UI("Edition" + edition)}";

    private static bool CanContinue => RunSave.Exists;

    private void OnEditionChanged(GameEdition edition)
    {
        RefreshContinue();
        RefreshBest();
    }

    // Continue shows with a suspended run, in an edition that has them
    private void RefreshContinue()
    {
        bool shown = CanContinue;
        continueButton.EnableInClassList("hidden", !shown);
        continueButton.parent.Q(className: "main-menu__continue-separator").EnableInClassList("hidden", !shown);
        // The Classic's sheet lays its absolute buttons out again under it
        home.EnableInClassList("main-menu--continue", shown);
        newRunConfirm.Cancel();
    }

    private void OnEnable()
    {
        GameInput.Controls.Menus.Back.performed += OnBack;
    }

    private void OnDisable()
    {
        GameInput.Controls.Menus.Back.performed -= OnBack;
    }

    private void OnBack(InputAction.CallbackContext context)
    {
        if (disclaimer.ClassListContains("open"))
            CloseDisclaimer();
        else if (!home.ClassListContains("open"))
            ShowHome();
    }

    private void ShowHome()
    {
        RefreshContinue();
        RefreshBest();
        Show(home);
    }

    // The best score of the random runs, written as the edition writes numbers; hidden before the first
    private void RefreshBest()
    {
        int best = RunStats.BestScore;
        Label label = home.Q<Label>("BestScore");
        label.EnableInClassList("hidden", best <= 0);
        label.text = string.Format(Localization.UI("ResultsBest"), Localization.Stat(best));
    }

    private void ShowOptions()
    {
        Show(optionsScreen);
        options.Show(true);
    }

    private void ShowCredits() => Show(credits);

    private void ShowCompendium()
    {
        Show(compendiumScreen);
        compendiumView.Show(true);
    }

    private void ShowHistory()
    {
        history.Refresh();
        Show(historyScreen);
    }

    /// <summary>
    /// Opens one screen and closes the others
    /// </summary>
    private void Show(VisualElement screen)
    {
        // Leaving the options closes them: their keys stop, their settings are written to disk
        if (screen != optionsScreen && optionsScreen.ClassListContains("open")) options.Show(false);
        // Leaving the compendium stops its page keys
        if (screen != compendiumScreen) compendiumView.Show(false);
        foreach (VisualElement other in new[] { home, optionsScreen, historyScreen, compendiumScreen, credits, disclaimer })
            other.EnableInClassList("open", other == screen);
        MenuScreen.FocusFirst(screen);
    }

    private void CloseDisclaimer()
    {
        Prefs.SetInt(DisclaimerSeenKey, 1);
        Prefs.Save();
        ShowHome();
    }
}
