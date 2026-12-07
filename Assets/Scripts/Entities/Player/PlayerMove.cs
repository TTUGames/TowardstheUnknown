using System.Collections.Generic;

/// <summary>
/// The move mode of the player: shows the reachable tiles and moves to the clicked one
/// </summary>
public class PlayerMove : TacticsMove, IPlayerMode
{
    private PlayerStats playerStats;
    private readonly List<Tile> previewedPath = new();
    private bool isPlaying; //the move mode is the player's current mode

    /// <summary>
    /// Set by the map while it changes room (<see cref="Map.MoveToAdjacentRoom"/>, <see cref="Map.JumpTo"/>), until the player is
    /// deployed there: no reachable tiles meanwhile, and no second room change
    /// </summary>
    public bool IsMapTransitioning { get; set; }

    /// <summary>
    /// Fired when the path shown to the hovered tile changes, from the player's tile to it; empty when none is shown
    /// </summary>
    public event System.Action<IReadOnlyList<Tile>> PathPreviewed;

    /// <summary>
    /// Fired when a click starts a move or redirects the one under way
    /// </summary>
    public event System.Action MoveConfirmed;

	public override void Init() {
		base.Init();
        playerStats = GetComponent<PlayerStats>();
	}

	/// <summary>
	/// Moves the player towards the clicked tile. Out of combat, clicking while moving redirects the movement.
	/// </summary>
	public void OnTileClicked(Tile tile)
    {
        if (turnSystem.IsCombat) {
            //A move clicked while casts play goes after them, with the cast queue (EditionProfile.castQueue); otherwise it
            //waits for them: the tile blinks, in an edition with the refusal feedback
            if (ActionManager.IsBusy) {
                if (Edition.Profile.castQueue && TryGetComponent(out PlayerAttack attack) && attack.QueueMove(tile)) return;
                if (TryGetComponent(out PlayerTurn turn)) turn.RefuseClick(tile);
                return;
            }
            StopPathPreview();
            CommandLog.Record(new GameCommand { type = CommandType.Move, cell = GameScene.Map.CurrentRoom.CellOf(tile) });
            MoveToTile(tile);
            MoveConfirmed?.Invoke();
        }
        else if (IsMoving) {
            Tile nextTile = NextTile;
            if (nextTile == null) return;
            //The same search as the reachable tiles, from the tile being reached
            TileSearch ts = TileSearch.Movement(int.MaxValue, nextTile);
            ts.Search();
            //A tile it can't reach leaves the movement as it goes
            if (tile != nextTile && !ts.Contains(tile)) return;
            InterruptMovement();
            if (nextTile == tile) return;
            Stack<Tile> newPath = ts.GetPath(tile);
            newPath.Push(nextTile);
            ActionManager.Clear();
            MoveToTile(tile, newPath);
            MoveConfirmed?.Invoke();
        }
        else {
            MoveToTile(tile);
            MoveConfirmed?.Invoke();
        }
        Tile.ResetTiles();
        if (!turnSystem.IsCombat) FindSelectableTiles();
    }

    /// <summary>
    /// In combat, shows the path to the hovered tile and its energy cost in the energy bar
    /// </summary>
    public void OnTileHovered(Tile tile) {
        if (!turnSystem.IsCombat) return;
        bool reachable = tile != null && selectableTiles.Contains(tile);
        playerStats.PreviewEnergyCost(reachable ? selectableTiles.GetDistance(tile) : 0);
        if (IsMoving) return;
        Tile.ResetTargetTiles();
        previewedPath.Clear();
        if (reachable && tile != CurrentTile)
        {
            previewedPath.Add(CurrentTile);
            foreach (Tile step in selectableTiles.GetPath(tile))
            {
                if (Edition.Profile.pathPreview) step.IsTarget = true;
                previewedPath.Add(step);
            }
        }
        PathPreviewed?.Invoke(previewedPath);
    }

    private void StopPathPreview()
    {
        if (previewedPath.Count == 0) return;
        previewedPath.Clear();
        PathPreviewed?.Invoke(previewedPath);
    }

    public void Enter()
    {
        Tile.ResetTiles();
        isPlaying = true;
        FindSelectableTiles();
        OnTileHovered(BoardPointer.HoveredTile);
    }

    public void Exit()
    {
        StopPathPreview();
        Tile.ResetTiles();
        isPlaying = false;
    }

    // Out of combat the player walks anywhere
	public void FindSelectableTiles() {
        if (IsMapTransitioning) return;
        FindSelectableTiles(1, turnSystem.IsCombat ? stats.GetMovementDistance() : int.MaxValue);
        foreach (Tile tile in selectableTiles.Tiles) tile.Selection = Tile.SelectionType.MOVEMENT;
    }

	protected override void ClearSelectableTiles() {
        foreach (Tile tile in selectableTiles.Tiles)
            tile.ClearSelection();
        base.ClearSelectableTiles();
	}

    /// <summary>
    /// Checks if the player is on an active transition tile
    /// </summary>
	private void CheckForMapTransition() {
        if (!turnSystem.IsCombat && CurrentTile.TryGetComponent(out TransitionTile transitionTile)) {
            transitionTile.Leave();
            GameScene.Map.MoveToAdjacentRoom(transitionTile.direction);
        }
    }

    protected override void OnMovementEnd() {
        base.OnMovementEnd();
        if (!isPlaying) return;
        FindSelectableTiles();
        CheckForMapTransition();
	}
}
