using System;

/// <summary>
/// The hints of the first combat, each shown once ever (<see cref="HintCard"/>), above the skills bar: choosing the start
/// tile at the first deploy, moving and casting at the player's first turn, ending the turn once the energy is first spent,
/// leaving by an exit and opening the bag after the first victory.
/// The chest's is the inventory's (<see cref="InventoryScreen"/>)
/// </summary>
public class HudHints : IDisposable
{
    private const string DeployHint = "Deploy";
    private const string TurnHint = "Turn";
    private const string EndTurnHint = "EndTurn";
    private const string ExploreHint = "Explore";

    private readonly HintCard card;
    private readonly PlayerTurn player;

    /// <param name="card">The card of Hud.uxml, under the room wipe</param>
    public HudHints(HintCard card, PlayerTurn player)
    {
        this.card = card;
        this.player = player;
        GameEvents.DeployChoiceShown += OnDeployChoiceShown;
        GameEvents.CombatStarted += OnCombatStarted;
        GameEvents.CombatEnded += OnCombatEnded;
        GameEvents.RoomLeft += OnRoomLeft;
        TurnSystem.Instance.TurnChanged += OnTurnChanged;
        player.Stats.EnergyChanged += OnEnergyChanged;
        Edition.Changed += OnEditionChanged;
    }

    public void Dispose()
    {
        GameEvents.DeployChoiceShown -= OnDeployChoiceShown;
        GameEvents.CombatStarted -= OnCombatStarted;
        GameEvents.CombatEnded -= OnCombatEnded;
        GameEvents.RoomLeft -= OnRoomLeft;
        // The turn system may be destroyed first when the scene unloads
        if (TurnSystem.Instance != null) TurnSystem.Instance.TurnChanged -= OnTurnChanged;
        if (player != null) player.Stats.EnergyChanged -= OnEnergyChanged;
        Edition.Changed -= OnEditionChanged;
    }

    private void OnDeployChoiceShown(PlayerDeploy deploy) => card.TryShow(DeployHint, "HintDeploy", HintCard.Key(GameInput.Controls.Gameplay.EndTurn));

    private void OnCombatStarted() => card.Hide(DeployHint);

    // After the first victory: the exits open again, and the bag opens at any time, which the spawn's chest opening by itself
    // never taught
    private void OnCombatEnded()
    {
        card.Hide();
        card.TryShow(ExploreHint, "HintExplore", HintCard.Key(GameInput.Controls.Menus.ToggleInventory));
    }

    private void OnRoomLeft() => card.Hide();

    private void OnTurnChanged()
    {
        TurnSystem turnSystem = TurnSystem.Instance;
        if (!turnSystem.IsCombat) return;
        if (turnSystem.IsPlayerTurn)
        {
            var gameplay = GameInput.Controls.Gameplay;
            // A gamepad has no key per skill: its shoulders go around the bar, and its hint names its own buttons
            if (GameInput.Mode == InputMode.Pad)
                card.TryShow(TurnHint, "HintTurnPad", HintCard.Key(gameplay.Select), HintCard.Key(gameplay.PreviousSkill),
                    HintCard.Key(gameplay.NextSkill), HintCard.Key(gameplay.Cancel));
            else
                card.TryShow(TurnHint, "HintTurn", HintCard.Key(gameplay.Skill1), HintCard.Key(gameplay.Skill2));
            return;
        }
        // The player ended a turn: the end turn hint has nothing to teach
        card.Hide();
        HintCard.MarkSeen(EndTurnHint);
    }

    private void OnEnergyChanged()
    {
        TurnSystem turnSystem = TurnSystem.Instance;
        if (turnSystem == null || !turnSystem.IsCombat || !turnSystem.IsPlayerTurn || player.Stats.CurrentEnergy > 0) return;
        card.Hide(TurnHint);
        card.TryShow(EndTurnHint, "HintEndTurn", HintCard.Key(GameInput.Controls.Gameplay.EndTurn));
    }

    private void OnEditionChanged(GameEdition edition)
    {
        if (!Edition.Profile.hints) card.Hide();
    }
}
