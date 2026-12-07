using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enemy's movement component
/// </summary>
public class EnemyMove : TacticsMove
{
    [SerializeField] private int canAttackBonus = 4;
    [SerializeField] private int canHideBonus = 2;

    /// <summary>
    /// The walking distance given to a tile with no path to the objective (an island of the board): worse than any tile with one
    /// </summary>
    private const int NoPathDistance = 1000;

    private Collider enemyCollider;

	public override void Init() {
		base.Init();
        enemyCollider = GetComponent<Collider>();
	}

    /// <summary>
    /// Defines the best tile reachable this turn and move to it
    /// </summary>
    /// <param name="target">The target the enemy wants to get closer to</param>
    /// <param name="attackRange">The main attack's range</param>
    /// <param name="distanceToTarget">The distance the enemy wants to stay from his target. Must be in the main attack's range</param>
    public void MoveTowardsTarget(Tile target, TileSearch attackRange, int distanceToTarget) {
        //The enemy's own body must not block the lines of sight computed from its future positions
        enemyCollider.enabled = false;

        Tile objectiveTile = SelectObjectiveTile(target, attackRange, distanceToTarget);

        FindSelectableTiles(0, stats.GetMovementDistance());
        TileSearch distanceToObjective = new CircleTileSearch(0, int.MaxValue, objectiveTile).Through(TileConstraints.Walkable);
        distanceToObjective.Search();
        attackRange.SearchFrom(target);

        Tile bestTile = null;
        int bestScore = int.MinValue;
        foreach (Tile reachableTile in selectableTiles.Tiles) {
            if (reachableTile == objectiveTile) {
                bestTile = objectiveTile;
                break;
			}
            int currentScore = -(distanceToObjective.Contains(reachableTile) ? distanceToObjective.GetDistance(reachableTile) : NoPathDistance);
            if (attackRange.Contains(reachableTile)) currentScore += canAttackBonus;
            else if (!TileConstraints.LineOfSight(target, reachableTile)) currentScore += canHideBonus;

            if (currentScore > bestScore) {
                bestScore = currentScore;
                bestTile = reachableTile;
			}
		}

        enemyCollider.enabled = true;
        //Nowhere to go, not even its own tile: it stays put
        if (bestTile == null) return;
        MoveToTile(bestTile);
    }

    /// <summary>
    /// Defines the best possible tile without taking the movement range into account: among the empty tiles of the range around the target
    /// at the wanted distance, the nearest to walk to (around the walls and rocks, not as the crow flies); the target's tile if none has a path
    /// </summary>
    private Tile SelectObjectiveTile(Tile target, TileSearch attackRange, int objectiveDistance) {
        CurrentTile.SetEntity(null);
        attackRange.SearchFrom(target);

        List<Tile> objectiveTiles = new List<Tile>();
        int bestDistanceMargin = int.MaxValue;

        foreach (Tile tile in attackRange.Tiles) {
            if (!TileConstraints.Empty(null, tile)) continue;
            int distanceMargin = Mathf.Abs(objectiveDistance - attackRange.GetDistance(tile));
            if (distanceMargin < bestDistanceMargin) {
                objectiveTiles.Clear();
                bestDistanceMargin = distanceMargin;
			}
            if (distanceMargin == bestDistanceMargin) {
                objectiveTiles.Add(tile);
			}
        }

        Tile objectiveTile = target;
        if (objectiveTiles.Count > 0) {
            TileSearch distanceToSource = new CircleTileSearch(0, int.MaxValue, currentTile).Through(TileConstraints.Walkable);
            distanceToSource.Search();

            int bestDistance = int.MaxValue;
            foreach (Tile tile in objectiveTiles) {
                if (!distanceToSource.Contains(tile)) continue;
                int distance = distanceToSource.GetDistance(tile);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    objectiveTile = tile;
                }
            }
        }

        CurrentTile.SetEntity(this);

        return objectiveTile;
    }
}
