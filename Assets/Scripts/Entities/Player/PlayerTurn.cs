using UnityEngine.InputSystem;

public class PlayerTurn : EntityTurn
{
    public PlayerMove playerMove { get; private set; }
    public PlayerAttack playerAttack { get; private set; }
    private InputAction[] skillActions;
    private System.Action<InputAction.CallbackContext>[] skillHandlers;

    /// <summary>
    /// Fired with the index of the artifact the player attacks with when the state changes, -1 when moving
    /// </summary>
    public event System.Action<int> SelectedArtifactChanged;

    /// <summary>
    /// Fired when a click on the board does nothing during the player's combat turn: a tile out of reach or out of range
    /// </summary>
    public event System.Action ClickRefused;

    private InventoryManager inventory;
    private PlayerStats playerStats;
    private IPlayerMode mode;

    /// <summary>
    /// Whether the player attacks with an artifact, rather than moving
    /// </summary>
    public bool IsAttacking => mode == (IPlayerMode)playerAttack;

    //Resolved on first use: the HUD reads them in its Awake, which may run before this one
    public InventoryManager Inventory => inventory != null ? inventory : inventory = GetComponent<InventoryManager>();
    public PlayerStats Stats => playerStats != null ? playerStats : playerStats = GetComponent<PlayerStats>();

    protected override void Init()
    {
        playerMove = GetComponent<PlayerMove>();
        playerAttack = GetComponent<PlayerAttack>();

        Controls.GameplayActions gameplay = GameInput.Controls.Gameplay;
        skillActions = new[] { gameplay.Skill1, gameplay.Skill2, gameplay.Skill3, gameplay.Skill4, gameplay.Skill5,
            gameplay.Skill6, gameplay.Skill7, gameplay.Skill8, gameplay.Skill9, gameplay.Skill0 };
        skillHandlers = new System.Action<InputAction.CallbackContext>[skillActions.Length];
        for (int i = 0; i < skillActions.Length; i++)
        {
            int artifactIndex = i;
            skillHandlers[i] = _ => OnSkillKey(artifactIndex);
        }
    }

    private void OnEnable()
    {
        for (int i = 0; i < skillActions.Length; i++)
            skillActions[i].performed += skillHandlers[i];
        GameInput.Controls.Gameplay.Cancel.performed += OnCancel;
        GameInput.Controls.Gameplay.PreviousSkill.performed += OnPreviousSkill;
        GameInput.Controls.Gameplay.NextSkill.performed += OnNextSkill;
        BoardPointer.TileHovered += OnTileHovered;
        BoardPointer.TileClicked += OnTileClicked;
        BoardPointer.UnselectableTileClicked += OnUnselectableTileClicked;
        GameEvents.RoomLeft += StopPlaying;
        Edition.Changed += OnEditionChanged;
    }

    private void OnDisable()
    {
        for (int i = 0; i < skillActions.Length; i++)
            skillActions[i].performed -= skillHandlers[i];
        GameInput.Controls.Gameplay.Cancel.performed -= OnCancel;
        GameInput.Controls.Gameplay.PreviousSkill.performed -= OnPreviousSkill;
        GameInput.Controls.Gameplay.NextSkill.performed -= OnNextSkill;
        BoardPointer.TileHovered -= OnTileHovered;
        BoardPointer.TileClicked -= OnTileClicked;
        BoardPointer.UnselectableTileClicked -= OnUnselectableTileClicked;
        GameEvents.RoomLeft -= StopPlaying;
        Edition.Changed -= OnEditionChanged;
    }

    // An edition without the cast queue drops the casts queued before the switch, and their markers
    private void OnEditionChanged(GameEdition edition)
    {
        if (!Edition.Profile.castQueue) playerAttack.CancelQueuedCasts();
    }

    private void OnTileHovered(Tile tile) => mode?.OnTileHovered(tile);

    private void OnTileClicked(Tile tile) => mode?.OnTileClicked(tile);

    // Out of the aimed artifact's range, any tile; while moving, an empty floor tile only: clicking an entity or a wall
    // out of reach isn't meant as a move. While casts play and nothing is aimed, an empty floor tile is a move queued after them
    private void OnUnselectableTileClicked(Tile tile)
    {
        if (CanQueue && CanAct && !GameScene.IsGameplayBlocked && tile.isWalkable && playerAttack.QueueMove(tile)) return;
        if (IsAttacking || (tile.isWalkable && tile.GetEntity() == null)) RefuseClick(tile);
    }

    /// <summary>
    /// Blinks the clicked tile and raises <see cref="ClickRefused"/>, during the player's combat turn only
    /// </summary>
    public void RefuseClick(Tile tile)
    {
        if (!Edition.Profile.refusalFeedback || mode == null || !CanAct) return;
        if (ActionManager.IsBusy && !CanQueue) return;
        tile.BlinkRefused();
        ClickRefused?.Invoke();
    }

    // A cast plays and the edition queues the next ones: the player can aim meanwhile
    private bool CanQueue => playerAttack.IsCasting && Edition.Profile.castQueue;

    // The player's combat turn, with no menu over the game
    private bool CanAct => turnSystem.IsCombat && turnSystem.IsPlayerTurn && !GameScene.IsGameplayBlocked;

    /// <summary>
    /// Leaves the current mode and enters the next one, none if null
    /// </summary>
    private void SetMode(IPlayerMode next)
    {
        mode?.Exit();
        mode = next;
        mode?.Enter();
    }

    /// <summary>
    /// The board ignores the player until its next turn
    /// </summary>
    private void StopPlaying()
    {
        playerAttack.CancelQueuedCasts();
        bool wasAttacking = IsAttacking;
        SetMode(null);
        //The skills bar and the hovered enemy's threat follow the end of the aim
        if (wasAttacking) SelectedArtifactChanged?.Invoke(-1);
    }

    /// <summary>
    /// Drops the queued casts and goes back to moving
    /// </summary>
    private void OnCancel(InputAction.CallbackContext context)
    {
        if (!CanAct) return;
        playerAttack.CancelQueuedCasts();
        Move();
    }

    /// <summary>
    /// Keyboard and mouse shortcuts only work during the player's turn in combat, with no menu open
    /// </summary>
    private void OnSkillKey(int artifact)
    {
        if (!CanAct) return;
        var artifacts = Inventory.GetPlayerArtifacts();
        bool hasArtifact = artifact < artifacts.Count;
        if (hasArtifact) SkillKeyPressed?.Invoke(artifact);
        // Like a click on its skill, the key of the artifact aimed with goes back to moving (a key without an artifact too)
        if (hasArtifact && IsAttacking && playerAttack.currentArtifact == artifacts[artifact]) Move();
        else Aim(artifact);
    }

    private void OnPreviousSkill(InputAction.CallbackContext context) => CycleSkill(-1);

    private void OnNextSkill(InputAction.CallbackContext context) => CycleSkill(1);

    /// <summary>
    /// Aims with the artifact before or after the one aimed with, around the skills bar; from moving, with the first or
    /// the last one (the gamepad's shoulders, which has no key per skill)
    /// </summary>
    private void CycleSkill(int step)
    {
        if (!CanAct) return;
        var artifacts = Inventory.GetPlayerArtifacts();
        if (artifacts.Count == 0) return;
        int current = -1;
        if (IsAttacking)
            for (int i = 0; i < artifacts.Count; i++)
                if (artifacts[i] == playerAttack.currentArtifact) current = i;
        int next = current < 0 ? (step > 0 ? 0 : artifacts.Count - 1) : (current + step + artifacts.Count) % artifacts.Count;
        SkillKeyPressed?.Invoke(next);
        Aim(next);
    }

    /// <summary>
    /// Fired when the key of a skill is pressed during the player's turn, before it selects or unselects the artifact
    /// </summary>
    public event System.Action<int> SkillKeyPressed;

    public override void OnTurnLaunch()
    {
        if (turnSystem.IsCombat) CommandLog.CountPlayerTurn();
        //Before the energy refill, which refreshes the skills bar
        if (turnSystem.IsCombat)
            foreach (Artifact artifact in Inventory.GetPlayerArtifacts())
                artifact.TurnStart();
        base.OnTurnLaunch();
        SetMode(playerMove);
    }

    public override void OnTurnStop()
    {
        StopPlaying();
        base.OnTurnStop();
    }

    // In combat the mode only changes during the player's turn, with the queue free or a cast the next ones queue behind
    private bool IsLocked => turnSystem.IsCombat && (!turnSystem.IsPlayerTurn || ActionManager.IsBusy && !CanQueue);

    /// <summary>
    /// Goes back to moving, the reachable tiles found again
    /// </summary>
    public void Move()
    {
        if (IsLocked) return;
        if (mode == (IPlayerMode)playerMove) playerMove.FindSelectableTiles();
        else SetMode(playerMove);
        SelectedArtifactChanged?.Invoke(-1);
    }

    /// <summary>
    /// Aims with the artifact at this index, in combat only
    /// </summary>
    public void Aim(int artifact)
    {
        if (!turnSystem.IsCombat || IsLocked) return;
        if (!IsAttacking) SetMode(playerAttack);
        playerAttack.SetAttackingArtifact(artifact);
        SelectedArtifactChanged?.Invoke(artifact);
    }

    /// <summary>
    /// On combat end, sets the player's state to move and updates the UI
    /// </summary>
    public override void OnCombatEnd()
    {
        //Before the energy refill, which refreshes the skills bar
        playerAttack.CancelQueuedCasts();
        foreach (Artifact artifact in Inventory.GetPlayerArtifacts())
            artifact.ResetConstraints();
        base.OnCombatEnd();
        Move();
    }
}
