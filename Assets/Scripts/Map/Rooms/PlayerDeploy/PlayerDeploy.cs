using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Places the player in its room: with enemies, the player chooses among the layout's deploy cells; without, beside the
/// exit it comes from, or on the first deploy cell when the room has no exit on that side (the start of a run, the boss
/// room entered empty in the room gallery). Entering beside an exit, with <see cref="EditionProfile.entryStep"/> (not the
/// Classic, which places it at once), the player shows on the exit's tile and walks its step in as the room is revealed
/// (<see cref="EntryStep"/>), its tile already the one beside the exit
/// </summary>
[RequireComponent(typeof(Room))]
public class PlayerDeploy : MonoBehaviour
{
    private const float PlayerSpawnHeight = 0.5f;

    private bool isDone;
    private Room room;
    // Set while the player chooses its tile
    private Transform player;

    /// <summary>
    /// The player's step in from the exit, for <see cref="Map"/> to play during the reveal; null when there is none
    /// </summary>
    public IEnumerator EntryStep { get; private set; }

    private void Awake() {
        room = GetComponent<Room>();
    }

    /// <summary>
    /// The board is in play, in a deploy phase or a combat: what its grid, the rings and the looks of the entities read when
    /// turned back on during either (the edition switched), <see cref="GameEvents.DeployStarted"/> having passed
    /// </summary>
    public static bool BoardInPlay => (TurnSystem.Instance != null && TurnSystem.Instance.IsCombat) || InDeployPhase;

    /// <summary>
    /// Whether the player chooses a deploy tile in the current room
    /// </summary>
    public static bool InDeployPhase => GameScene.CurrentRoom != null
        && GameScene.CurrentRoom.TryGetComponent(out PlayerDeploy deploy) && deploy.player != null && !deploy.isDone;

    // The tiles of the layout's deploy cells
    private List<Tile> DeployTiles => room.Layout == null ? new List<Tile>() : room.Layout.deployCells.ConvertAll(cell =>
        room.TileAt(cell) ?? throw new System.Exception(room.name + " has no tile on its deploy cell " + cell));

    public IEnumerator DeployPlayer(Transform player, Direction fromDirection) {
        List<Tile> tiles = DeployTiles;
        EntryStep = null;
        if (GetComponentInChildren<EnemyStats>() == null) {
            TransitionTile entrance = null;
            foreach (TransitionTile exit in room.Exits)
                if (exit.direction == fromDirection) entrance = exit;
            if (entrance != null) {
                Vector2Int offset = DirectionConverter.DirToVect(DirectionConverter.GetOppositeDirection(fromDirection));
                Vector3 inside = entrance.transform.position + new Vector3(offset.x, PlayerSpawnHeight, offset.y);
                MovePlayerTo(player, inside);
                if (Edition.Profile.entryStep) {
                    // Only the model starts back on the exit: the tile is already the one inside
                    player.position = entrance.transform.position + Vector3.up * PlayerSpawnHeight;
                    EntryStep = StepIn(player, inside);
                }
            }
            else if (tiles.Count > 0) MovePlayerTo(player, tiles[0]);
            else throw new System.Exception(room.name + " has neither an exit on the side the player comes from nor a deploy cell");
            // The room's objects start before the combat check
            yield return null;
            yield break;
        }

        if (tiles.Count == 0) throw new System.Exception(room.name + " has enemies but no deploy cell");
        this.player = player;
        player.localEulerAngles = new Vector3(0, -90, 0);
        foreach (Tile deployTile in tiles)
            deployTile.Selection = Tile.SelectionType.DEPLOY;

        MovePlayerTo(player, NearestTo(tiles, fromDirection));
        FaceEnemies();
        BoardPointer.TileClicked += Choose;
        GameEvents.StartDeploy();

        // The scene's first room is ready before the HUD, whose panel comes a frame later
        while (!GameScene.UI.Hud.IsBuilt) yield return null;
        yield return GameScene.UI.Fade.Reveal(unscaledTime: false);
        GameEvents.ShowDeployChoice(this);

        yield return new WaitUntil(() => isDone);
    }

    // The deploy tile nearest the exit the player comes through, the first one at equal distance or without that exit (the
    // first room): the player starts on the side they entered, in both editions
    private Tile NearestTo(List<Tile> tiles, Direction fromDirection) {
        TransitionTile entrance = null;
        foreach (TransitionTile exit in room.Exits)
            if (exit.direction == fromDirection) entrance = exit;
        if (entrance == null) return tiles[0];
        Tile nearest = tiles[0];
        float best = float.MaxValue;
        foreach (Tile tile in tiles) {
            float distance = (tile.transform.position - entrance.transform.position).sqrMagnitude;
            if (distance < best - 0.01f) {
                best = distance;
                nearest = tile;
            }
        }
        return nearest;
    }

    // Walks the model from the exit's tile to its own, at its walking speed, in scaled time
    private static IEnumerator StepIn(Transform player, Vector3 inside) {
        Vector3 start = player.position;
        EntityAnimator animator = player.GetComponent<EntityAnimator>();
        float speed = player.TryGetComponent(out TacticsMove move) ? move.WalkSpeed : 2;
        float duration = Vector3.Distance(start, inside) / Mathf.Max(speed, 0.1f);
        if (animator != null) animator.SetLocomotion(true, false);
        for (float time = 0; time < duration; time += Time.deltaTime) {
            player.position = Vector3.Lerp(start, inside, time / duration);
            yield return null;
        }
        player.position = inside;
        if (animator != null) animator.SetLocomotion(false, false);
    }

    private static void MovePlayerTo(Transform player, Tile tile) =>
        MovePlayerTo(player, tile.transform.position + Vector3.up * PlayerSpawnHeight);

    private static void MovePlayerTo(Transform player, Vector3 position) {
        player.position = position;
        player.GetComponent<TacticsMove>().SetCurrentTileFromRaycast();
    }

    /// <summary>
    /// In the deploy phase, a deploy tile clicked (or replayed, <see cref="PlayerCommands"/>) moves the character on it
    /// </summary>
    public void Choose(Tile tile) {
        if (tile == null || !DeployTiles.Contains(tile)) return;
        Vector3 from = player.position;
        MovePlayerTo(player, tile);
        FaceEnemies();
        if ((player.position - from).sqrMagnitude > 0.01f) GameEvents.Redeploy(player.GetComponent<EntityStats>(), from);
    }

    /// <summary>
    /// Turns the player towards the middle of the room's enemies (EditionProfile.deployFacing); otherwise it keeps facing west, as the original
    /// </summary>
    private void FaceEnemies() {
        if (!Edition.Profile.deployFacing) return;
        EnemyStats[] enemies = GetComponentsInChildren<EnemyStats>();
        if (enemies.Length == 0) return;
        Vector3 middle = Vector3.zero;
        foreach (EnemyStats enemy in enemies) middle += enemy.transform.position;
        Room.Face(player, middle / enemies.Length);
    }

    /// <summary>
    /// Ends the deploy phase and stops listening to the clicks
    /// </summary>
    public void EndDeployPhase() {
        if (!isDone && player != null && player.TryGetComponent(out TacticsMove move))
            CommandLog.Record(new GameCommand { type = CommandType.Deploy, cell = room.CellOf(move.CurrentTile) });
        isDone = true;
        BoardPointer.TileClicked -= Choose;
    }

    // A room left during the deploy phase must not keep listening
    private void OnDisable() => BoardPointer.TileClicked -= Choose;
}
