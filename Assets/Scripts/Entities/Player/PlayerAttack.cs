using System.Collections;
using UnityEngine;

/// <summary>
/// The attack mode of the player: shows the range of the selected artifact and its targets under the pointer, and casts it on the clicked tile.
/// Casts clicked during another one are paid and queued, then launched one after the other.
/// </summary>
public class PlayerAttack : MonoBehaviour, IPlayerMode
{
    private InventoryManager inventory;
    private PlayerStats playerStats;
    private PlayerTurn playerTurn;

    public Artifact currentArtifact { get; private set; }

    /// <summary>
    /// Fired when the player selects an artifact it can't cast: not enough energy, cooldown or no use left this turn
    /// </summary>
    public event System.Action<Artifact> ArtifactRefused;

    /// <summary>
    /// Fired when the entities the selected artifact would hit change, with none when the targeting stops
    /// </summary>
    public event System.Action<Artifact, System.Collections.Generic.IReadOnlyList<EntityStats>> TargetsPreviewed;

    private readonly System.Collections.Generic.List<EntityStats> previewedTargets = new();

    /// <summary>
    /// A cast clicked while another one plays: on the clicked entity, which it follows if it moves, else on the clicked tile
    /// </summary>
    public readonly struct QueuedCast
    {
        public readonly Artifact Artifact;
        public readonly Tile Tile;
        public readonly TacticsMove Target;

        public QueuedCast(Artifact artifact, Tile tile, TacticsMove target)
        {
            Artifact = artifact;
            Tile = tile;
            Target = target;
        }

        public Tile TargetedTile => Target != null ? Target.CurrentTile : Tile;
    }

    private readonly System.Collections.Generic.List<QueuedCast> queuedCasts = new();
    // A move clicked during the casts, made once they are done if the tile is then in reach (paid then), marked meanwhile
    private Tile queuedMove;

    /// <summary>
    /// The casts waiting for the current one to end, in order
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<QueuedCast> QueuedCasts => queuedCasts;

    /// <summary>
    /// Fired when a cast is queued, launched or dropped
    /// </summary>
    public event System.Action QueueChanged;

    /// <summary>
    /// Whether a cast or a chain of casts plays, during which the player can aim and queue the next ones
    /// </summary>
    public bool IsCasting { get; private set; }

    [SerializeField, Tooltip("Seconds of an attack's recovery kept when a queued cast follows it")] private float chainedRecovery = 0.1f;

    //Whether the selected artifact's range is shown and a click casts it
    private bool aiming;
    private bool endTurnRequested;

    [SerializeField] private Transform leftHandMarker;
    [SerializeField] private Transform rightHandMarker;
    [SerializeField] private Transform gunMarker;
    [SerializeField] private Transform swordMarker;
    [SerializeField] private Transform backMarker;

    private Dissolving dissolving;
    private PlayerGlow glow;
    private WeaponHold hold;
    private EntityAnimator entityAnimator;
    private TacticsMove tacticsMove;
    //Gives the sword back once the last clip has played out
    private Coroutine holdSword;

    private void Start()
    {
        tacticsMove = GetComponent<TacticsMove>();
        inventory = GetComponent<InventoryManager>();
        playerStats = GetComponent<PlayerStats>();
        playerTurn = GetComponent<PlayerTurn>();
        dissolving = GetComponent<Dissolving>();
        glow = GetComponent<PlayerGlow>();
        hold = GetComponent<WeaponHold>();
        entityAnimator = GetComponent<EntityAnimator>();
    }

    /// <summary>
    /// Shows the tiles the artifact would hit
    /// </summary>
    public void OnTileHovered(Tile hoveredTile)
    {
        if (hoveredTile != lethalTile) lethalTile = null;
        Tile.ResetTargetTiles();
        previewedTargets.Clear();
        aimedTile = hoveredTile != null && hoveredTile.Selection == Tile.SelectionType.ATTACK ? hoveredTile : null;
        if (aimedTile != null)
            foreach (Tile tile in currentArtifact.GetTargets(hoveredTile))
            {
                tile.IsTarget = true;
                TacticsMove entity = tile.GetEntity();
                if (currentArtifact.IsTargetable(entity)) previewedTargets.Add(entity.Stats);
            }
        TargetsPreviewed?.Invoke(currentArtifact, previewedTargets);
    }

    // The tile the selected artifact aims at, which the player turns to (EditionProfile.aimFacing)
    private Tile aimedTile;
    // Degrees per second of that turn
    private const float AimTurnSpeed = 540;

    private void Update()
    {
        if (!aiming || aimedTile == null || !Edition.Profile.aimFacing || ActionManager.IsBusy) return;
        // Not towards its own tile
        Facing.TurnTowards(transform, aimedTile.transform.position - transform.position, AimTurnSpeed * Time.deltaTime, 0.25f);
    }

    private void StopPreview()
    {
        aimedTile = null;
        previewedTargets.Clear();
        TargetsPreviewed?.Invoke(null, previewedTargets);
    }

    // A click on the tile where a cast would surely kill the player asked for a second one (EditionProfile.confirmations)
    private Tile lethalTile;

    /// <summary>
    /// The player clicked the tile where the cast would surely kill them, and a second click on it casts
    /// </summary>
    public bool AwaitingLethalConfirm => lethalTile != null && lethalTile == aimedTile;

    /// <summary>
    /// The player's click: casts on the tile, but a cast whose own damage surely kills the player asks for a second click
    /// on the same tile first, its self-damage preview saying so (EditionProfile.confirmations)
    /// </summary>
    public void OnTileClicked(Tile tile)
    {
        if (aiming && tile != lethalTile && Edition.Profile.confirmations && currentArtifact.CanTarget(tile) && SurelyKillsPlayer(currentArtifact))
        {
            lethalTile = tile;
            OnTileHovered(tile);
            return;
        }
        lethalTile = null;
        Attack(tile);
    }

    private bool SurelyKillsPlayer(Artifact artifact) => playerStats.CanDie && artifact.PreviewSelfDamage(playerStats).min >= playerStats.CurrentHealth;

    /// <summary>
    /// Pays the selected <c>Artifact</c> and casts it on the tile, or queues it if another cast plays.
    /// Goes back to moving once the last queued cast is done.
    /// </summary>
    /// <param name="tile">The tile the player clicked</param>
    public void Attack(Tile tile)
    {
        if (!aiming) return;
        if (!currentArtifact.CanTarget(tile))
        {
            if (tile != null) playerTurn.RefuseClick(tile);
            return;
        }
        aiming = false;
        currentArtifact.Pay(playerStats); //Spending energy refreshes the energy and skills UI
        playerStats.PreviewEnergyCost(0);
        Tile.ResetTiles();
        StopPreview();
        if (IsCasting)
        {
            //An area keeps its tile, a single target is followed if it moves
            TacticsMove target = currentArtifact.Data.isAreaOfEffect ? null : tile.GetEntity();
            queuedCasts.Add(new QueuedCast(currentArtifact, tile, target));
            QueueChanged?.Invoke();
            return;
        }
        IsCasting = true;
        Cast(currentArtifact, tile);
    }

    private void Cast(Artifact artifact, Tile tile)
    {
        // Recorded as it launches, a queued cast too: on the tile it ends up on
        CommandLog.Record(new GameCommand { type = CommandType.Cast, artifact = IndexOf(inventory.Data.Artifacts, artifact),
            cell = GameScene.Map.CurrentRoom.CellOf(tile) });
        if (holdSword != null)
        {
            StopCoroutine(holdSword);
            holdSword = null;
        }
        glow.Colorize(artifact.Data.playerColor);
        // Read once: it plays the attack's clock out
        float strikeDelay = artifact.Data.weapon != Weapon.None ? artifact.StrikeDelay : 0;
        if (artifact.Data.weapon != Weapon.None) glow.Charge(strikeDelay);
        dissolving.Draw(artifact.Data.weapon);
        if ((artifact.Data.weapon == Weapon.Gun || artifact.Data.weapon == Weapon.Both) && tile != CurrentTile)
            hold.Aim(tile, artifact.Data.gunInRightHand, strikeDelay);
        //A chained cast without the gun lowers the previous one's aim
        else hold.StopAim();
        artifact.Cast(playerStats, tile, HasQueuedCasts, chainedRecovery);
        ActionManager.WhenFree(OnCastEnd);
    }

    private bool HasQueuedCasts() => queuedCasts.Count > 0;

    /// <summary>
    /// Queues a move to the tile after the casts playing (the cast queue's edition): false if no cast plays or the tile can't
    /// be walked on. A new one replaces it, the same tile again drops it; the landing square marks it meanwhile
    /// </summary>
    public bool QueueMove(Tile tile)
    {
        if (!IsCasting || aiming || tile == null || tile.GetEntity() != null) return false;
        Tile previous = queuedMove;
        DropQueuedMove();
        if (previous != tile)
        {
            queuedMove = tile;
            tile.IsMovePreview = true;
        }
        return true;
    }

    private void DropQueuedMove()
    {
        if (queuedMove != null) queuedMove.IsMovePreview = false;
        queuedMove = null;
    }

    private static int IndexOf(System.Collections.Generic.IReadOnlyList<Artifact> artifacts, Artifact artifact)
    {
        for (int i = 0; i < artifacts.Count; i++)
            if (artifacts[i] == artifact) return i;
        return -1;
    }

    /// <summary>
    /// Launches the next queued cast still valid, refunding the others, else ends the chain
    /// </summary>
    private void OnCastEnd()
    {
        //The player can die from its own attack
        if (playerStats.CurrentHealth <= 0) return;
        TurnSystem turns = TurnSystem.Instance;
        //The last enemy may have died: the combat ends, the rest of the chain has nothing to do
        bool playing = turns.IsCombat && turns.IsPlayerTurn && turns.Turns.Count > 1;
        while (queuedCasts.Count > 0)
        {
            QueuedCast next = queuedCasts[0];
            queuedCasts.RemoveAt(0);
            QueueChanged?.Invoke();
            if (playing && CanStillCast(next))
            {
                Cast(next.Artifact, next.TargetedTile);
                return;
            }
            next.Artifact.Refund(playerStats);
            if (playing) ArtifactRefused?.Invoke(next.Artifact);
        }
        IsCasting = false;
        EndAttackVisuals();
        if (endTurnRequested)
        {
            endTurnRequested = false;
            DropQueuedMove();
            if (playing)
            {
                turns.EndPlayerTurn();
                return;
            }
        }
        //The artifact aimed during the chain keeps its aim, its range from where the player now stands
        if (aiming) CheckAndPreviewArtifact();
        else
        {
            playerStats.PreviewEnergyCost(0);
            playerTurn.Move();
            // The move queued meanwhile, if its tile is now in reach: as a click on it, recorded as one
            Tile move = queuedMove;
            DropQueuedMove();
            if (move != null && move.Selection == Tile.SelectionType.MOVEMENT && playing) playerTurn.playerMove.OnTileClicked(move);
            return;
        }
        DropQueuedMove();
    }

    /// <summary>
    /// A queued cast still has a target in range: the clicked entity alive, or the clicked tile
    /// </summary>
    private bool CanStillCast(QueuedCast cast)
    {
        //A destroyed entity compares equal to null, but not by reference
        if (!ReferenceEquals(cast.Target, null) && (cast.Target == null || cast.Target.Stats.IsDead)) return false;
        Tile tile = cast.TargetedTile;
        return tile != null && cast.Artifact.CanTarget(tile) && cast.Artifact.CanReach(CurrentTile, tile);
    }

    private void OnEnable() => GameEvents.BossPhaseChanged += OnBossPhaseChanged;

    private void OnDisable() => GameEvents.BossPhaseChanged -= OnBossPhaseChanged;

    // The casts queued against Drareg's first phase would land on a second one the player hasn't seen: they are given back,
    // as at the end of the turn; an end of turn asked for still comes
    private void OnBossPhaseChanged(int phase)
    {
        bool endTurn = endTurnRequested;
        CancelQueuedCasts();
        endTurnRequested = endTurn;
    }

    /// <summary>
    /// Drops the queued casts and gives back their costs
    /// </summary>
    public void CancelQueuedCasts()
    {
        endTurnRequested = false;
        DropQueuedMove();
        if (queuedCasts.Count == 0) return;
        for (int i = queuedCasts.Count - 1; i >= 0; i--)
            queuedCasts[i].Artifact.Refund(playerStats);
        queuedCasts.Clear();
        QueueChanged?.Invoke();
    }

    /// <summary>
    /// Ends the turn once the casts playing and queued are done
    /// </summary>
    /// <returns>Whether the end of the turn waits for them</returns>
    public bool DeferEndTurn()
    {
        if (!IsCasting) return false;
        endTurnRequested = true;
        return true;
    }

    /// <summary>
    /// Selects the artifact to attack with
    /// </summary>
    public void SetAttackingArtifact(int index)
    {
        var artifacts = inventory.GetPlayerArtifacts();
        if (index >= artifacts.Count)
        {
            playerTurn.Move();
            return;
        }
        currentArtifact = artifacts[index];
        // A second click confirms the artifact asked for, not another
        lethalTile = null;
        CheckAndPreviewArtifact();
    }

    private readonly System.Collections.Generic.List<Tile> outOfSight = new();

    /// <summary>
    /// Checks if the currentArtifact can still be cast, and previews its range and energy cost if it can. Else, goes back to moving.
    /// </summary>
    private void CheckAndPreviewArtifact()
    {
        if (!currentArtifact.CanUse(playerStats))
        {
            aiming = false;
            if (Edition.Profile.refusalFeedback) ArtifactRefused?.Invoke(currentArtifact);
            playerStats.PreviewEnergyCost(0);
            playerTurn.Move();
            return;
        }
        Tile.ResetTiles();
        aiming = true;

        TileSearch range = currentArtifact.Range;
        range.SearchFrom(CurrentTile);
        foreach (Tile tile in range.Tiles) tile.Selection = Tile.SelectionType.ATTACK;
        //The tiles an obstacle hides from the player, in grey: it sees why it can't aim there
        if (Edition.Profile.outOfSightTiles)
        {
            outOfSight.Clear();
            currentArtifact.GetOutOfSightTiles(CurrentTile, outOfSight);
            foreach (Tile tile in outOfSight) tile.IsOutOfSight = true;
        }
        //Also when the hovered tile is out of this artifact's range: the previous artifact's targets must go
        OnTileHovered(BoardPointer.HoveredTile);
        playerStats.PreviewEnergyCost(currentArtifact.Data.cost);
    }

    // The range is shown once an artifact is selected
    public void Enter() { }

    public void Exit()
    {
        aiming = false;
        Tile.ResetTiles();
        StopPreview();
    }

    /// <summary>
    /// Ends the visuals of the casts once the last one is over: no color nor aim, and the sword back in hand once the clip has
    /// played out (a bare-handed recovery keeps its hands empty), at once if a move cuts it
    /// </summary>
    private void EndAttackVisuals()
    {
        glow.Uncolorize();
        hold.StopAim();
        holdSword = StartCoroutine(HoldSwordAfterClip());
    }

    private IEnumerator HoldSwordAfterClip()
    {
        while (entityAnimator != null && entityAnimator.IsAttacking) yield return null;
        holdSword = null;
        dissolving.HoldSword();
    }

    /// <summary>
    /// The marker of the body a VFX starts from
    /// </summary>
    public Transform Anchor(VFXInfo.Target target) => target switch
    {
        VFXInfo.Target.GUN => gunMarker,
        VFXInfo.Target.SWORD => swordMarker,
        VFXInfo.Target.LEFTHAND => leftHandMarker,
        VFXInfo.Target.RIGHTHAND => rightHandMarker,
        _ => backMarker,
    };

    public PlayerStats Stats => playerStats;

    public Tile CurrentTile => tacticsMove.CurrentTile;
}
