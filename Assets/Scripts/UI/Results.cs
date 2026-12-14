using Laconiq.UITK;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The end of run screen (Assets/UI/Menus/Results.uxml)
/// </summary>
public class Results : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [SerializeField] private UISounds sounds;
    [SerializeField, Tooltip("The rarities' colors of the artifact pieces")] private RarityPalette rarityPalette;
    private VisualElement screen;
    private IVisualElementScheduledItem scoreCount;
    private TetrisInventory artifacts;

    // Between the screen opening and the score counting up; the slot size of the artifacts' grid
    private static readonly CustomStyleProperty<string> countDelayProperty = new("--count-delay");
    private static readonly CustomStyleProperty<string> tickIntervalProperty = new("--tick-interval");
    private static readonly CustomStyleProperty<float> slotSizeProperty = new("--slot-size");

    // Ends the score's count at once, while it counts
    private System.Action finishCount;

    public bool IsShown => screen != null && screen.ClassListContains("open");

    // The UIDocument builds its tree in OnEnable, before any Start
    private void Start()
    {
        screen = document.rootVisualElement.Q("Results");
        // The original's death screen buttons were silent
        MenuScreen.Setup(screen, gameObject, sounds, originalSounds: false);
        SecondClick.Guard(screen.Q<SlantedButton>("Restart"), () => GameFlow.StartRun());
        SecondClick.Guard(screen.Q<SlantedButton>("ReplaySeed"), () => GameFlow.StartRun(GameScene.Map != null ? GameScene.Map.Seed : 0));
        SecondClick.Guard(screen.Q<SlantedButton>("MainMenu"), GameFlow.LoadMainMenu);
        // Not focused on opening: Space, which ends the turns, is also the submit key
        MenuScreen.FocusFirstOnNavigation(screen);
        // A click anywhere shows the score at once
        screen.RegisterCallback<PointerDownEvent>(_ => finishCount?.Invoke(), TrickleDown.TrickleDown);
    }

    private void OnEnable()
    {
        GameEvents.RunEnded += DisplayResultCanvas;
        GameEvents.ScoreRanked += ShowRank;
        GameInput.Controls.Menus.Back.performed += OnBack;
    }

    // Back shows the score at once too
    private void OnBack(UnityEngine.InputSystem.InputAction.CallbackContext context) => finishCount?.Invoke();

    private void OnDisable()
    {
        GameEvents.RunEnded -= DisplayResultCanvas;
        GameInput.Controls.Menus.Back.performed -= OnBack;
        GameEvents.ScoreRanked -= ShowRank;
    }

    /// <summary>
    /// The score's world rank among every player's best, once the platform gave it (Steam). The Classic's sheet hides it: the
    /// original had no leaderboard
    /// </summary>
    private void ShowRank(int rank, bool newBest)
    {
        if (screen == null) return;
        Label label = screen.Q<Label>("Rank");
        // The new record is said once: by the best score under it when this computer's best is beaten too
        bool said = screen.Q<Label>("Best").ClassListContains("results__best--new");
        label.text = string.Format(Localization.UI(newBest && !said ? "ResultsRankNewBest" : "ResultsRank"), Localization.Stat(rank));
        label.RemoveFromClassList("hidden");
    }

    private void DisplayResultCanvas(bool isVictory)
    {
        screen.AddToClassList("open");
        // Until the platform ranks the score
        screen.Q<Label>("Rank").AddToClassList("hidden");

        ShowScore(GameScene.Run.Score, GameScene.Run.RecordBest());
        screen.Q<Label>("Summary").text = Summary(isVictory);
        ShowArtifacts(GameScene.Player.Inventory.Data);

        Label message = screen.Q<Label>("Message");
        message.text = Localization.UI(isVictory ? "EndScreenVictory" : "EndScreenDefeat");
        message.EnableInClassList("victory", isVictory);
        message.EnableInClassList("defeat", !isVictory);
        screen.Q<SeedTag>().Refresh();
        GameScene.UI.NotifyMenuChanged();
    }

    private static string ScoreText(int score) => string.Format(Localization.UI("EndScreenScore"), Localization.Stat(score));

    /// <summary>
    /// The score, counting up from 0 with a tick (<see cref="EditionProfile.scoreCount"/>), then the best score under it:
    /// "New record!" when this run beat it, the best one otherwise, nothing before the first
    /// </summary>
    private void ShowScore(int score, (int before, bool beaten) best)
    {
        Label label = screen.Q<Label>("Score");
        Label bestLabel = screen.Q<Label>("Best");
        bestLabel.text = best.beaten ? Localization.UI("ResultsNewBest")
            : best.before > 0 ? string.Format(Localization.UI("ResultsBest"), Localization.Stat(best.before)) : "";
        bestLabel.EnableInClassList("results__best--new", best.beaten);
        scoreCount?.Pause();
        finishCount = null;
        float duration = Edition.Profile.scoreCount;
        if (duration <= 0 || score <= 0)
        {
            label.text = ScoreText(score);
            bestLabel.RemoveFromClassList("results__best--waiting");
            return;
        }
        label.text = ScoreText(0);
        bestLabel.AddToClassList("results__best--waiting");
        label.customStyle.TryGetSeconds(countDelayProperty, out float delay);
        label.customStyle.TryGetSeconds(tickIntervalProperty, out float tickInterval);
        float start = Time.unscaledTime + delay, lastTick = float.NegativeInfinity;
        int shown = 0;
        finishCount = () => start = Time.unscaledTime - duration;
        scoreCount = label.schedule.Execute(() => {
            // Fast, then slowing down to the score
            float t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
            int value = Mathf.RoundToInt(score * (1 - Mathf.Pow(1 - t, 3)));
            if (value != shown)
            {
                shown = value;
                label.text = ScoreText(value);
                if (Edition.Profile.extraUISounds && Time.unscaledTime - lastTick >= tickInterval)
                {
                    lastTick = Time.unscaledTime;
                    sounds.buttonHover.Post(gameObject);
                }
            }
            if (t < 1) return;
            scoreCount.Pause();
            finishCount = null;
            bestLabel.RemoveFromClassList("results__best--waiting");
        }).Every(16);
    }

    /// <summary>
    /// The artifacts the player ended the run with, small, in their places in the grid of the inventory (a
    /// <see cref="TetrisInventory"/> of <c>--slot-size</c> cells). The Classic's sheet hides them: the original showed the score alone
    /// </summary>
    private void ShowArtifacts(TetrisInventoryData data)
    {
        if (artifacts == null)
        {
            VisualElement grid = screen.Q("Artifacts");
            artifacts = new TetrisInventory(grid.customStyle.TryGetValue(slotSizeProperty, out float size) ? size : 32, "results__slot");
            artifacts.Bind(grid, rarityPalette);
        }
        artifacts.Show(data);
    }

    /// <summary>
    /// The run in a few lines (<see cref="RunHistory.Run.SummaryLines"/>), as the main menu's history shows it too. The Classic's
    /// sheet hides it: the original showed the score alone
    /// </summary>
    private static string Summary(bool isVictory)
    {
        var lines = RunHistory.Run.Of(GameScene.Run, isVictory, false).SummaryLines(true);
        // What the run added to the compendium
        if (Discoveries.RunFinds.Count > 0)
            lines.Add(string.Format(Localization.UI("ResultsDiscoveries"), string.Join(", ", Discoveries.RunFinds.Select(find =>
                find.enemy ? Localization.Entity(find.id) : Localization.Artifact(find.id, "Title")))));
        return string.Join("\n", lines);
    }
}
