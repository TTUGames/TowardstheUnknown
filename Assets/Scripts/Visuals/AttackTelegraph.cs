using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An enemy's attack shows the tiles it hits in red as it starts, until its strike and for at least
/// <see cref="EditionProfile.attackTelegraph"/> real seconds, so that the player reads where the blow falls before it lands
/// (the Golem's rock fall strikes at 1.3 s, Drareg's Cataclysm at 4 s). Its moves show with it: the line a dash crosses in red
/// (the Great Nanuko's Rush), and where a push or a pull leaves its target in the move preview's color (the shock waves, the
/// Kinetic Vortex), as <see cref="MoveTowardsAction.Path"/> will move them. Purely visual: the queue doesn't wait for it
/// </summary>
public class AttackTelegraph : MonoBehaviour
{
    private void OnEnable() => GameEvents.AttackStarted += OnAttackStarted;

    private void OnDisable() => GameEvents.AttackStarted -= OnAttackStarted;

    private void OnAttackStarted(EntityStats caster, IReadOnlyList<Tile> tiles, float impact, AbilityData ability)
    {
        float seconds = Edition.Profile.attackTelegraph;
        if (seconds <= 0 || caster is not EnemyStats) return;
        foreach (Tile tile in tiles)
            if (tile != null) tile.FlashThreat(seconds, impact);
        if (ability != null) ShowMoves(caster, tiles, ability, seconds, impact);
    }

    // The effects in order for each target, as the cast applies them: a dash moves the caster first, so that the push after it
    // starts from where it lands
    private static void ShowMoves(EntityStats caster, IReadOnlyList<Tile> tiles, AbilityData ability, float seconds, float impact)
    {
        Tile casterTile = caster.Tile;
        if (casterTile == null) return;
        foreach (Tile hit in tiles)
        {
            TacticsMove entity = hit != null ? hit.GetEntity() : null;
            if (entity == null || entity.Stats == caster) continue;
            foreach ((List<Tile> path, bool casterMoves) in MoveTowardsAction.Moves(ability, casterTile, hit))
            {
                // The line a dash crosses, its own tile left out; where a push leaves its target, if it moves
                if (casterMoves) for (int i = 1; i < path.Count; i++) path[i].FlashThreat(seconds, impact);
                else if (path.Count > 1) path[^1].FlashLanding(seconds, impact);
            }
        }
    }
}
