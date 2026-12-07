using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

[RequireComponent(typeof(EnemyAttack))]
public class DraregAI : EnemyAI
{
    [BoxGroup("Patterns"), Tooltip("One of them is picked randomly for the first phase")]
    [SerializeField] private List<EnemyPatternSet> firstPhaseLayouts = new List<EnemyPatternSet>();
    [BoxGroup("Patterns"), SerializeField] private EnemyPatternSet secondPhase = new EnemyPatternSet();
    [BoxGroup("Patterns"), SerializeField, Tooltip("Cast when the ultimate reaches the player")] private EnemyPatternData ultimateSuccess;
    [BoxGroup("Patterns"), SerializeField, Tooltip("Cast when the ultimate misses the player")] private EnemyPatternData ultimateFail;

    [BoxGroup("Second phase"), SerializeField, Tooltip("Turns between two ultimates")] private int ultimateCooldown = 2;
    [BoxGroup("Second phase"), SerializeField, Tooltip("Turns before the first ultimate")] private int firstUltimateCooldown = 2;
    [BoxGroup("Second phase"), SerializeField, Tooltip("Shown over Drareg while the ultimate comes, by remaining turns: the first one for 1 turn")]
    private List<GameObject> ultimateCountdownIndicators = new List<GameObject>();
    [BoxGroup("Second phase"), SerializeField] private int secondPhaseMovementPoints = 2;

    [BoxGroup("Models"), SerializeField] private GameObject phase1Model;
    [BoxGroup("Models"), SerializeField] private GameObject phase2Model;
    [BoxGroup("Models"), SerializeField] private Avatar phase2Avatar;
    [BoxGroup("Phase transition"), SerializeField, Tooltip("Played as the chains bind Drareg")] private AnimationClip chainedClip;
    [BoxGroup("Entrance"), SerializeField, Tooltip("Played before the first turn of its combat, in an edition with EditionProfile.bossIntro")] private AnimationClip introClip;
    [BoxGroup("Entrance"), SerializeField, Min(0), SuffixLabel("s"), Tooltip("Game seconds the entrance holds the first turn")] private float introDuration = 2.4f;

    [BoxGroup("Phase transition"), SerializeField] private GameObject phaseTransitionVFX;
    [BoxGroup("Phase transition"), SerializeField] private GameObject chainsVFX;
    [BoxGroup("Phase transition"), SerializeField, InlineProperty, HideLabel] private DraregPhaseTransitionAction.Settings transition = new DraregPhaseTransitionAction.Settings();

    private bool isInSecondPhase = false;
    private bool introPlayed;
    private int ultimateCountdown;
    // The countdown's indicators, made once at the first showing, then shown one at a time
    private GameObject[] indicators;
    private EnemyPattern ultimate, ultimateMiss;
    // The tiles marked as a refuge from the coming ultimate (EditionProfile.ultimateRefuge), and the tile it stood on then
    private readonly List<Tile> refuge = new List<Tile>();
    private Tile refugeFrom;

    private void OnEnable() => GameEvents.CombatStarted += OnCombatStarted;

    private void OnDisable()
    {
        GameEvents.CombatStarted -= OnCombatStarted;
        ClearRefuge();
    }

    /// <summary>
    /// While its next turn is the ultimate, marks the tiles where it would miss, found again if it is moved (a push)
    /// </summary>
    private void Update()
    {
        bool shown = isInSecondPhase && ultimateCountdown == 0 && Edition.Profile.ultimateRefuge && stats != null && !stats.IsDead
            && TurnSystem.Instance != null && TurnSystem.Instance.IsCombat && TurnSystem.Instance.Current != this;
        Tile from = shown ? stats.Tile : null;
        if (from == refugeFrom) return;
        ClearRefuge();
        if (from == null) return;
        refugeFrom = from;
        TileSearch reach = ultimateSuccess.range.Create();
        reach.SearchFrom(from);
        TileSearch board = new CircleTileSearch(0, int.MaxValue, from);
        board.Search();
        foreach (Tile tile in board.Tiles)
        {
            if (tile == from || reach.Contains(tile)) continue;
            refuge.Add(tile);
            tile.IsRefuge = true;
        }
    }

    private void ClearRefuge()
    {
        foreach (Tile tile in refuge)
            if (tile != null) tile.IsRefuge = false;
        refuge.Clear();
        refugeFrom = null;
    }

    // Its combat only: the turn order holds it
    private void OnCombatStarted()
    {
        if (introPlayed || !Edition.Profile.bossIntro || !System.Linq.Enumerable.Contains(TurnSystem.Instance.Turns, this)) return;
        introPlayed = true;
        // Its entrance holds the queue, which the first turn waits for: the gesture starts with it, and what is left of it once
        // the time has passed plays out, cut by a move
        EntityAnimator animator = GetComponent<EntityAnimator>();
        ActionManager.AddToBottom(() => {
            GameEvents.StartBossIntro(stats, introDuration);
            if (introClip != null) animator.PlayAttack(introClip);
        });
        ActionManager.AddToBottom(new WaitAction(introDuration));
        ActionManager.AddToBottom(() => { if (animator != null) animator.EndAttack(); });
    }

    public GameObject PhaseTransitionVFX => phaseTransitionVFX;

    public override string LogicalState => isInSecondPhase ? "phase 2, ultimate in " + ultimateCountdown : "phase 1";
    public GameObject ChainsVFX => chainsVFX;

    protected override EnemyPatternSet InitialPatternSet => GameRandom.AI.Pick(firstPhaseLayouts);

    protected override bool UsesPatternSet => false;

    public override IEnumerable<EnemyPatternData> AllPatterns
    {
        get
        {
            foreach (EnemyPatternSet layout in firstPhaseLayouts)
                foreach (EnemyPatternData pattern in layout.patterns) yield return pattern;
            foreach (EnemyPatternData pattern in secondPhase.patterns) yield return pattern;
            yield return ultimateSuccess;
            yield return ultimateFail;
        }
    }

    /// <summary>
    /// In the second phase, casts the ultimate instead of moving and attacking when its cooldown is over
    /// </summary>
    protected override async Awaitable PlaySteps()
    {
        if (!isInSecondPhase || ultimateCountdown != 0)
        {
            await base.PlaySteps();
            return;
        }
        attack.UsePattern(ultimate.CanTarget(attack.CurrentTile, CurrentTarget) ? ultimate : ultimateMiss, CurrentTarget);
        if (await WaitForActions()) EndTurn();
    }

    /// <summary>
    /// Once its second phase has appeared, shows the countdown to the first ultimate at once, rather than at the end of its next
    /// turn (<see cref="EditionProfile.earlyBossCountdown"/>): the turns left, that one included
    /// </summary>
    public void AnnounceUltimate()
    {
        if (isInSecondPhase && Edition.Profile.earlyBossCountdown && !stats.IsDead) ShowUltimateCountdown(ultimateCountdown + 1);
    }

    /// <summary>
    /// Shows the indicator of the turns remaining before the ultimate
    /// </summary>
    private void ShowUltimateCountdown() => ShowUltimateCountdown(ultimateCountdown);

    private void ShowUltimateCountdown(int turns)
    {
        if (indicators == null)
        {
            indicators = new GameObject[ultimateCountdownIndicators.Count];
            for (int i = 0; i < indicators.Length; i++)
            {
                indicators[i] = Instantiate(ultimateCountdownIndicators[i], transform, false);
                indicators[i].transform.localPosition = Vector3.zero;
                EditionMaterials.Apply(indicators[i]);
                indicators[i].SetActive(false);
            }
        }
        // The count's indicator only, none at 0
        for (int i = 0; i < indicators.Length; i++)
            indicators[i].SetActive(i == turns - 1);
    }

    public override void OnTurnStop()
    {
        if (isInSecondPhase)
        {
            ShowUltimateCountdown();
            if (ultimateCountdown == 0) ultimateCountdown = ultimateCooldown;
            else ultimateCountdown -= 1;
        }
        base.OnTurnStop();
    }

    public void SwitchToSecondPhase()
    {
        if (isInSecondPhase) return;
        GetComponent<EntityAnimator>().PlayAttack(chainedClip);
        ActionManager.AddToBottom(new DraregPhaseTransitionAction(this, transition));
        GetComponent<DraregStats>().maxMovementPoints = secondPhaseMovementPoints;
        isInSecondPhase = true;
        ultimateCountdown = firstUltimateCooldown;
        UsePatternSet(secondPhase);
        ultimate = new EnemyPattern(ultimateSuccess);
        ultimateMiss = new EnemyPattern(ultimateFail);
    }

    public void SwitchModel()
    {
        phase1Model.SetActive(false);
        phase2Model.SetActive(true);
        GetComponent<EntityAnimator>().SetAvatar(phase2Avatar);
    }

    public bool IsInSecondPhase { get { return isInSecondPhase; } }
}
