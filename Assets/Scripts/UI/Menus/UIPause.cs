using UnityEngine;
using UnityEngine.UIElements;
using Laconiq.Core;
using Laconiq.UITK;

/// <summary>
/// The pause menu (Assets/UI/Menus/PauseMenu.uxml), its options and the journal (<see cref="JournalView"/>), which the
/// Classic's sheet hides
/// </summary>
public class UIPause : MonoBehaviour
{
    [SerializeField] private PanelRenderer document;
    [SerializeField] private UISounds sounds;
    [SerializeField] private ChangeUI changeUI;
    [SerializeField, Tooltip("The enemies and artifacts the journal's compendium lists")] private CompendiumData compendium;
    [SerializeField, Tooltip("Every artifact: the journal's history draws the runs' final grids")] private ArtifactCatalog catalog;
    [SerializeField, Tooltip("The rarities' colors of the artifact pieces")] private RarityPalette rarityPalette;

    public bool IsPaused { get; private set; }

    private VisualElement screen;
    private VisualElement main;
    private VisualElement panel;
    private OptionsView options;
    private JournalView journal;
    private VisualElement journalView;
    private VisualElement summary;
    private const string OptionsOpenClassName = "pause--options";

    private void Start() => PanelScreen.OnBuilt(document, Build);

    private void Build(VisualElement root)
    {
        screen = root.Q("Pause");
        main = screen.Q("Main");
        panel = main.parent;
        summary = screen.Q("RunSummary");
        options = new OptionsView(screen.Q("Options").parent, BackOptions);
        journalView = screen.Q("Journal").parent;
        // A run is going on: replaying a seed of the history drops it after a second click
        journal = new JournalView(journalView, compendium, catalog, rarityPalette, () => true, BackOptions, sounds, gameObject);
        MenuScreen.Setup(screen, gameObject, sounds);

        screen.Q<Button>("OpenOptions").clicked += OpenOptions;
        screen.Q<Button>("OpenJournal").clicked += OpenJournal;
        screen.Q<Button>("Resume").clicked += () => ToggleOptions(false);
        SecondClick.Guard(screen.Q<MenuButton>("NewRun"), () => GameFlow.StartRun(), "MenuConfirmAbandon");
        SecondClick.Guard(screen.Q<MenuButton>("MainMenu"), GameFlow.LoadMainMenu);
        SecondClick.Guard(screen.Q<MenuButton>("Quit"), GameFlow.Quit);
    }

    private void OnDestroy()
    {
        if (IsPaused) GameTime.SetPaused(false);
        // Their page keys stop with the scene
        options?.Show(false);
        journal?.Show(false);
        journal?.Dispose();
    }

    public void ChangeStateOptions()
    {
        if (changeUI.Inventory.IsOpen)
            changeUI.Inventory.Toggle();
        else if (IsPaused && (options.IsShown || journal.IsShown))
            BackOptions();
        else
            ToggleOptions(!IsPaused);
    }

    public void ToggleOptions(bool state)
    {
        // Not built yet, the scene's first frame: the focus lost then doesn't open it
        if (screen == null) return;
        // The original's pause was silent
        if (state != IsPaused && Edition.Profile.extraUISounds) (state ? sounds.pauseOpen : sounds.pauseClose).Post(gameObject);
        IsPaused = state;
        //Freezes the actions, the enemy turns and the animations behind the menu
        GameTime.SetPaused(state);
        screen.EnableInClassList("open", state);
        BackOptions();
        if (!state)
            screen.focusController?.focusedElement?.Blur();
        else
        {
            UIFocus.FocusFirst(main);
            // The run's seeds (summary, the Classic's), not those of the journal's past runs
            screen.Query<SeedTag>().ForEach(seed => { if (!journalView.Contains(seed)) seed.Refresh(); });
            RefreshSummary();
            // Nothing to go back to before the second room: the save is written on the way to it
            screen.Q(className: "pause__note").EnableInClassList("hidden", !RunSave.Exists);
        }
        changeUI.NotifyMenuChanged();
    }

    private const string WidePanelClassName = "side-panel--wide";
    // The journal's panel: the Classic's sheet gives it the main menu's panel, not the original pause's narrow picture
    private const string JournalPanelClassName = "side-panel--journal";

    private void OpenOptions()
    {
        main.AddToClassList("hidden");
        // The panel widens for the options
        panel.AddToClassList(WidePanelClassName);
        options.Show(true);
        summary.AddToClassList("hidden");
        // The Classic's seed, outside the summary, hides with it (ClassicMenus.uss)
        screen.AddToClassList(OptionsOpenClassName);
        UIFocus.FocusFirst(screen.Q("Options"));
    }

    // The journal in the options' place: the panel widens, the summary hides
    private void OpenJournal()
    {
        main.AddToClassList("hidden");
        panel.AddToClassList(WidePanelClassName);
        panel.AddToClassList(JournalPanelClassName);
        summary.AddToClassList("hidden");
        screen.AddToClassList(OptionsOpenClassName);
        journalView.RemoveFromClassList("hidden");
        journal.Show(true);
    }

    private void BackOptions()
    {
        bool wasShown = options.IsShown || journal.IsShown;
        options.Show(false);
        journal.Show(false);
        journalView.AddToClassList("hidden");
        summary.RemoveFromClassList("hidden");
        screen.RemoveFromClassList(OptionsOpenClassName);
        // In the language the options may have just changed
        if (IsPaused) RefreshSummary();
        panel.RemoveFromClassList(WidePanelClassName);
        panel.RemoveFromClassList(JournalPanelClassName);
        main.RemoveFromClassList("hidden");
        if (wasShown && IsPaused) UIFocus.FocusFirst(main);
    }

    /// <summary>
    /// The run so far: rooms visited, enemies defeated, time played and score
    /// </summary>
    private void RefreshSummary()
    {
        RunStats run = GameScene.Run;
        if (run == null) return;
        summary.Q<Label>("SummaryRooms").text = string.Format(Localization.UI("PlayerProgressVisitedRoom"), run.VisitedRoomCount);
        summary.Q<Label>("SummaryKills").text = string.Format(Localization.UI("PauseSummaryKills"), run.KillCount);
        summary.Q<Label>("SummaryTime").text = string.Format(Localization.UI("PauseSummaryTime"), Localization.Clock(run.Duration));
        summary.Q<Label>("SummaryScore").text = string.Format(Localization.UI("PlayerProgressScore"), Localization.Number(run.Score));
    }
}
