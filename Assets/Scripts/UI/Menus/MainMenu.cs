using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Laconiq.Core;
using Laconiq.UITK;

/// <summary>
/// The main menu (Assets/UI/Menus/MainMenu.uxml): home, options, the journal (<see cref="JournalView"/>: the last runs, the
/// compendium of the enemies and artifacts discovered, the statistics), credits and the welcome shown on the first launch.
/// Back to the home, the focus goes to the button that opened the screen left.
/// A badge in a corner of the home gives the version and the edition played, and opens the options where it is chosen
/// With a suspended run (<see cref="RunSave"/>), Continue goes on with it and Play
/// asks for a second click before dropping it. A seed typed in the bottom left field starts Play's run on it, unranked
/// (<see cref="Map.IsRanked"/>)
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const string DisclaimerSeenKey = "DisclaimerSeen";

    [SerializeField] private PanelRenderer document;
    [SerializeField] private UISounds sounds;
    [SerializeField, Tooltip("Every artifact: the history draws the runs' final grids")] private ArtifactCatalog catalog;
    [SerializeField, Tooltip("The rarities' colors of the artifact pieces")] private RarityPalette rarityPalette;
    [SerializeField, Tooltip("The enemies and artifacts the journal's compendium lists")] private CompendiumData compendium;

    private VisualElement home;
    private VisualElement optionsScreen;
    private VisualElement credits;
    private VisualElement journalScreen;
    private JournalView journal;
    private MenuButton journalButton;
    // The home's button that opened the screen shown, focused again back to the home
    private Button opener;
    private VisualElement disclaimer;
    private OptionsView options;
    private SlantedButton badge;
    private MenuButton continueButton;
    private SecondClick newRunConfirm;
    private TextField seedField;
    private Label continueNote;
    // Continue was clicked on a save that could not be resumed: the button stays, disabled, saying so
    private bool continueFailed;

    private void Start() => PanelScreen.OnBuilt(document, Build);

    private void Build(VisualElement root)
    {
        home = root.Q("Home");
        optionsScreen = root.Q("OptionsScreen");
        credits = root.Q("Credits");
        disclaimer = root.Q("Disclaimer");
        journalScreen = root.Q("JournalScreen");
        journal = new JournalView(journalScreen.Q("Journal"), compendium, catalog, rarityPalette, () => CanContinue, ShowHome, sounds, gameObject);
        options = new OptionsView(optionsScreen.Q("Options").parent, ShowHome);
        MenuScreen.Setup(root, gameObject, sounds);

        continueButton = home.Q<MenuButton>("Continue");
        continueButton.clicked += OnContinue;
        continueNote = home.Q<Label>("ContinueNote");
        var play = home.Q<MenuButton>("Play");
        newRunConfirm = new SecondClick(play, "MenuConfirmAbandon");
        play.clicked += OnPlay;
        seedField = home.Q<TextField>("SeedField");
        seedField.RegisterValueChangedCallback(OnSeedTyped);
        // Enter in the field plays the seed typed, as the Play button
        seedField.RegisterCallback<KeyDownEvent>(OnSeedKey, TrickleDown.TrickleDown);
        RefreshSeedPlaceholder();
        Edition.Changed += OnEditionChanged;
        home.Q<Button>("OpenOptions").clicked += ShowOptions;
        // The button clicked or submitted is the one to focus back
        home.Query<Button>().ForEach(button => button.clicked += () => opener = button);
        badge = home.Q<SlantedButton>("EditionBadge");
        badge.clicked += ShowOptions;
        RefreshBadge(Edition.Current);
        Edition.Changed += RefreshBadge;
        ShowCrashNote(home.Q<Label>("CrashNote"));
        StartCoroutine(EditionPrewarm.WhileIdle());
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        journalButton = home.Q<MenuButton>("OpenJournal");
        journalButton.clicked += ShowJournal;
        journalButton.Add(JournalView.NewDot());
        home.Q<Button>("OpenCredits").clicked += ShowCredits;
        home.Q<Button>("Quit").clicked += GameFlow.Quit;
        credits.Q<Button>("CloseCredits").clicked += ShowHome;
        disclaimer.Q<Button>("CloseDisclaimer").clicked += CloseDisclaimer;

        // Read by the CI, which launches each Windows build up to here before sending it to Steam (smoke-run.ps1)
        Debug.Log("[MainMenu] Ready");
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
        journal?.Show(false);
        journal?.Dispose();
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshBadge(Edition.Current);
        RefreshBest();
        RefreshSeedPlaceholder();
    }

    private void RefreshSeedPlaceholder() => seedField.textEdition.placeholder = Localization.UI("SeedRandom");

    private void OnPlay()
    {
        // Dropping a suspended run always asks for a second click, in every edition: the Classic's Continue is new too
        if (!CanContinue || newRunConfirm.Confirm()) GameFlow.StartRun(ReadSeed());
    }

    private void OnSeedKey(KeyDownEvent key)
    {
        if (key.keyCode != KeyCode.Return && key.keyCode != KeyCode.KeypadEnter) return;
        key.StopPropagation();
        OnPlay();
    }

    private void OnContinue()
    {
        if (GameFlow.ContinueRun()) return;
        continueFailed = true;
        RefreshContinue();
    }

    // Digits only, a seed being a positive int: a number past the largest seed becomes it; a seed typed says its run is unranked
    private void OnSeedTyped(ChangeEvent<string> change)
    {
        string digits = new string(change.newValue.Where(char.IsDigit).ToArray());
        if (digits.Length > 0 && !int.TryParse(digits, out _)) digits = int.MaxValue.ToString();
        if (digits != change.newValue) seedField.SetValueWithoutNotify(digits);
        home.Q("SeedUnranked").EnableInClassList("hidden", ReadSeed() == 0);
    }

    /// <summary>
    /// The seed typed in the field, 0 if none (or out of range): the run draws one
    /// </summary>
    private int ReadSeed() => int.TryParse(seedField.value, out int seed) && seed > 0 ? seed : 0;

    // "v2.0.0 (412.abc1234) · Anniversary": the build, from the CI
    private void RefreshBadge(GameEdition edition) => badge.text = $"{BuildInfo.Label} · {Localization.UI("Edition" + edition)}";

    private static bool CanContinue => RunSave.Exists;

    // Once per launch, after a session that ended without quitting: the run resumes at the room's entry, and the logs say why
    private static bool crashNoted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => crashNoted = false;

    private static void ShowCrashNote(Label note)
    {
        if (!ErrorLog.CrashedLastTime || crashNoted) return;
        crashNoted = true;
        note.RemoveFromClassList("hidden");
        note.RegisterCallback<ClickEvent>(_ =>
        {
            ErrorLog.OpenFolder();
            note.AddToClassList("hidden");
        });
    }

    // "3 salles visitées · 34 PV · il y a 2 h": what Continue gives back, and what Play would drop; the room it resumes in
    // counts (the save is written as it is entered, before it is counted)
    private static string ContinueSummary()
    {
        if (RunSave.Peek() is not { } save) return "";
        return string.Join(" · ", Localization.UI("ContinueRoom", save.data.visitedRoomCount + 1), Localization.UI("ContinueHealth", save.data.health),
            RunHistoryView.RelativeDate(save.written));
    }

    private void OnEditionChanged(GameEdition edition)
    {
        RefreshContinue();
        RefreshBest();
    }

    // Continue shows with a suspended run, in an edition that has them
    private void RefreshContinue()
    {
        bool shown = CanContinue || continueFailed;
        continueButton.EnableInClassList("hidden", !shown);
        continueButton.SetEnabled(!continueFailed);
        continueNote.EnableInClassList("hidden", !shown);
        continueNote.EnableInClassList("main-menu__continue-note--failed", continueFailed);
        continueNote.text = continueFailed ? Localization.UI("ContinueFailed") : ContinueSummary();
        continueButton.parent.Q(className: "main-menu__continue-separator").EnableInClassList("hidden", !shown);
        // The Classic's sheet lays its absolute buttons out again under it
        home.EnableInClassList("main-menu--continue", shown);
        newRunConfirm.Cancel();
    }

    private void OnEnable()
    {
        GameInput.Controls.Menus.Back.performed += OnBack;
        GameInput.Controls.Menus.Cancel.performed += OnBack;
    }

    private void OnDisable()
    {
        GameInput.Controls.Menus.Back.performed -= OnBack;
        GameInput.Controls.Menus.Cancel.performed -= OnBack;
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
        journalButton.EnableInClassList("main-menu__journal--new", Discoveries.AnyNew);
        Show(home);
        // Back from a screen, to the button that opened it, if still shown
        if (opener != null && opener.IsShown() && opener.enabledInHierarchy) home.schedule.Execute(() => opener.Focus()).StartingIn(1);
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

    private void ShowJournal()
    {
        Show(journalScreen, false);
        journal.Show(true);
    }

    /// <summary>
    /// Opens one screen and closes the others
    /// </summary>
    private void Show(VisualElement screen, bool focusFirst = true)
    {
        // Leaving the options closes them: their keys stop, their settings are written to disk
        if (screen != optionsScreen && optionsScreen.ClassListContains("open")) options.Show(false);
        // Leaving the journal stops its page keys
        if (screen != journalScreen) journal.Show(false);
        foreach (VisualElement other in new[] { home, optionsScreen, journalScreen, credits, disclaimer })
            other.EnableInClassList("open", other == screen);
        // The home focuses its first button only when no button opened a screen
        if (focusFirst && (screen != home || opener == null)) UIFocus.FocusFirst(screen);
    }

    private void CloseDisclaimer()
    {
        Prefs.SetInt(DisclaimerSeenKey, 1);
        Prefs.Save();
        ShowHome();
    }
}
