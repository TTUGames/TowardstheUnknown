using System.Collections.Generic;
using Laconiq.Input;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The pointer on the board, one for the game (on <c>Gameplay</c>): finds the tile and entity under it every frame, raises
/// their hover and the clicks on the tiles of the current room, and lets the UI point the board at an entity (the timeline).
/// With a gamepad (<see cref="InputMode.Pad"/>) the pointer is a cursor moved from tile to tile by <c>MoveCursor</c>:
/// it hovers and clicks as the mouse does, so that what listens doesn't know which one plays
/// </summary>
public class BoardPointer : MonoBehaviour
{
    /// <summary>
    /// Fired when the pointer moves to another tile of the current room, with null when it leaves the tiles
    /// </summary>
    public static event System.Action<Tile> TileHovered;

    /// <summary>
    /// Fired when a selectable tile of the current room is clicked
    /// </summary>
    public static event System.Action<Tile> TileClicked;

    /// <summary>
    /// Fired when a tile of the current room that is not selectable is clicked
    /// </summary>
    public static event System.Action<Tile> UnselectableTileClicked;

    /// <summary>
    /// Fired when the entity on the hovered tile changes (its tile, its model or its timeline item is hovered), with null
    /// when none, and when the same entity goes from being pointed at from the UI to being hovered on the board or back
    /// </summary>
    public static event System.Action<TacticsMove> EntityHovered;

    private static Tile hoveredTile;
    private static TacticsMove hoveredEntity;

    /// <summary>
    /// The tile of the current room under the pointer, null if none (a room left is disabled: its tiles no longer count)
    /// </summary>
    public static Tile HoveredTile => hoveredTile != null && hoveredTile.gameObject.activeInHierarchy ? hoveredTile : null;

    /// <summary>
    /// The entity on <see cref="HoveredTile"/>, null if none; with <see cref="EditionProfile.infoOnModelHover"/>, the entity
    /// whose model is under the pointer first
    /// </summary>
    public static TacticsMove HoveredEntity => hoveredTile != null && !hoveredTile.gameObject.activeInHierarchy ? null : hoveredEntity;

    //The entity pointed at from the UI (the timeline): the board acts as if the pointer were on its tile
    private static TacticsMove pointedEntity;
    //Whether HoveredEntity was pointed at from the UI
    private static bool hoveredFromUI;

    // The pointer hits the tiles and the entities' models: an entity's body or hover box (a trigger child sized to its
    // model) stands for its tile, so that the model hides the tiles behind it as it does on screen
    private static readonly RaycastHit[] pointerHits = new RaycastHit[16];
    private static int pointerMask;

    //The walkable tile the gamepad's cursor is on, the player's until it is moved and in each new room
    private static Tile padTile;
    private readonly StickRepeat padRepeat = new();
    //The artifact aimed with when the cursor was last placed: a new one sends the cursor to its range
    private Artifact padAimed;
    //How far the cursor looks for a walkable tile over a gap, in tiles
    private const int PadReach = 6;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        TileHovered = null;
        TileClicked = null;
        UnselectableTileClicked = null;
        EntityHovered = null;
        hoveredTile = null;
        hoveredEntity = null;
        pointedEntity = null;
        hoveredFromUI = false;
        pointerMask = 0;
        padTile = null;
        HeldByUI = false;
    }

    private void OnEnable() => GameInput.Controls.Gameplay.Select.performed += OnSelect;

    private void OnDisable() => GameInput.Controls.Gameplay.Select.performed -= OnSelect;

    /// <summary>
    /// Makes the board act as if the pointer were on the entity's tile, until <see cref="StopPointingAt"/>: hovering and
    /// clicking an entity in the UI works as on its tile
    /// </summary>
    public static void PointAt(TacticsMove entity) => pointedEntity = entity;

    /// <summary>
    /// The board is pointed at an entity from the UI rather than by the pointer: the UI shows the entity's info itself
    /// </summary>
    public static bool IsPointedFromUI => pointedEntity != null;

    /// <summary>
    /// The UI holds the gamepad (the HUD's focus): its cursor is on no tile until given back, unless the UI points the
    /// board at an entity (<see cref="PointAt"/>)
    /// </summary>
    public static bool HeldByUI { get; set; }

    public static void StopPointingAt(TacticsMove entity) {
        if (pointedEntity == entity) pointedEntity = null;
    }

    /// <summary>
    /// Updates the hovered tile and entity. Done every frame: the pointer or the entities move, and the hover highlight
    /// must be restored after the tiles are reset
    /// </summary>
    private void Update() {
        //The tile of a room left, disabled, is forgotten without an event, as when its room was disabled
        if (hoveredTile != null && !hoveredTile.gameObject.activeInHierarchy) {
            hoveredTile = null;
            hoveredEntity = null;
        }
        TacticsMove model = null;
        Tile hovered = pointedEntity != null ? (GameScene.IsGameplayBlocked ? null : pointedEntity.CurrentTile)
            : GameInput.Mode == InputMode.Pad ? FindPadTile() : FindHovered(out model);
        if (hovered != hoveredTile) {
            //Before the modes paint the tiles for the new one, which may use the old one
            if (hoveredTile != null) hoveredTile.IsTarget = false;
            hoveredTile = hovered;
            TileHovered?.Invoke(hovered);
        }
        //After the modes, which reset the target tiles when the hovered one changes: every paint keeps a target tile's
        if (hovered != null && hovered.isWalkable && !hovered.IsTarget) hovered.IsTarget = true;

        TacticsMove entity = hovered != null ? hovered.GetEntity() : null;
        //The original showed an entity's info on its model, whatever tile is picked behind it
        if (model != null && Edition.Profile.infoOnModelHover) entity = model;
        bool fromUI = IsPointedFromUI;
        if (entity == hoveredEntity && fromUI == hoveredFromUI) return;
        hoveredEntity = entity;
        hoveredFromUI = fromUI;
        EntityHovered?.Invoke(entity);
    }

    private void OnSelect(InputAction.CallbackContext context) {
        Tile tile = HoveredTile;
        if (tile == null) return;
        if (tile.Selection != Tile.SelectionType.NONE) TileClicked?.Invoke(tile);
        else UnselectableTileClicked?.Invoke(tile);
    }

    /// <summary>
    /// Returns the tile under the pointer: the nearest tile it points at, even through an entity's model, so that the
    /// tiles behind a tall model stay easy to pick; the tile of the entity whose model it points at only when no tile is
    /// behind it (not in the original, which picked the tiles only: <see cref="EditionProfile.modelPicking"/>). None over a
    /// UI Toolkit element, or while a menu covers the game, so that nothing reacts to the pointer behind it.
    /// One pick and one raycast give both
    /// </summary>
    /// <param name="model">The living entity whose model is under the pointer, nearer than any tile, whatever tile is
    /// picked: the original showed an enemy's info on its model (<see cref="EditionProfile.infoOnModelHover"/>)</param>
    private static Tile FindHovered(out TacticsMove model) {
        model = null;
        if (GameScene.IsGameplayBlocked || IsPointerOverUI()) return null;
        if (pointerMask == 0) pointerMask = LayerMask.GetMask("Terrain", "Player", "Enemy");
        Ray ray = Camera.main.ScreenPointToRay(GameInput.PointerPosition);
        int count = Physics.RaycastNonAlloc(ray, pointerHits, Mathf.Infinity, pointerMask, QueryTriggerInteraction.Collide);
        System.Array.Sort(pointerHits, 0, count, HitDistance.Instance);
        bool modelPicking = Edition.Profile.modelPicking;
        Tile entityTile = null;
        //A relic's orb picks its tile, as an entity's model does
        float relicDistance = Mathf.Infinity;
        Tile relicTile = modelPicking ? Collectable.FindPointed(ray, out relicDistance) : null;
        for (int i = 0; i < count; i++) {
            if (relicTile != null && pointerHits[i].distance > relicDistance) return entityTile ?? relicTile;
            Collider hit = pointerHits[i].collider;
            if (hit.TryGetComponent(out Tile tile)) return tile;
            TacticsMove entity = hit.GetComponentInParent<TacticsMove>();
            //A dying entity is no longer on its tile: it lets the pointer through to the tiles
            if (entity == null || entity.CurrentTile == null || entity.CurrentTile.GetEntity() != entity) continue;
            model ??= entity;
            if (modelPicking) entityTile ??= entity.CurrentTile;
        }
        return entityTile ?? relicTile;
    }

    /// <summary>
    /// Returns the tile under the gamepad's cursor, moved by <c>MoveCursor</c>; none while a menu covers the game, which
    /// the stick then navigates
    /// </summary>
    private Tile FindPadTile() {
        Room room = GameScene.Map != null ? GameScene.Map.CurrentRoom : null;
        PlayerTurn player = GameScene.Player;
        if (GameScene.IsGameplayBlocked || HeldByUI || room == null || player == null) return null;
        if (padTile == null || !padTile.gameObject.activeInHierarchy) padTile = player.playerMove.CurrentTile;
        if (padTile == null || !padTile.gameObject.activeInHierarchy) return null;
        // Aiming with another artifact: the cursor goes to the nearest entity in its range, if it isn't in the range already
        Artifact aimed = player.IsAttacking ? player.playerAttack.currentArtifact : null;
        if (aimed != padAimed) {
            padAimed = aimed;
            if (aimed != null && padTile.Selection != Tile.SelectionType.ATTACK) padTile = NearestTarget(room, padTile) ?? padTile;
        }
        Vector2Int step = ReadPadStep();
        if (step == Vector2Int.zero) return padTile;
        // While aiming, the cursor goes from tile to tile of the range, over what is out of it; out of the range's tiles that
        // way, it moves freely
        Tile next = aimed != null ? StepInRange(room, padTile, step) : null;
        padTile = next ?? StepFrom(room, padTile, step) ?? padTile;
        return padTile;
    }

    /// <summary>
    /// The step of the cursor this frame, in tiles along the world's x and z, none most frames: the stick's direction as
    /// the camera sees the board, snapped to the eight tiles around (on a board seen as a diamond, up is a diagonal
    /// tile), once when pushed then repeated while held
    /// </summary>
    private Vector2Int ReadPadStep() {
        Vector2 stick = GameInput.Controls.Gameplay.MoveCursor.ReadValue<Vector2>();
        if (!padRepeat.Step(stick)) return Vector2Int.zero;
        Transform view = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
        //A camera looking straight down has its top as the board's far side
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(view.up, Vector3.up);
        Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up);
        Vector3 direction = right.normalized * stick.x + forward.normalized * stick.y;
        float angle = Mathf.Round(Mathf.Atan2(direction.z, direction.x) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
        return new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle)), Mathf.RoundToInt(Mathf.Sin(angle)));
    }

    /// <summary>
    /// The first walkable tile of the room from a tile in a direction, over the gaps and the walls up to
    /// <see cref="PadReach"/> tiles; for a diagonal with nothing that way, the tile next to it along one of its two axes
    /// </summary>
    private static Tile StepFrom(Room room, Tile from, Vector2Int step) {
        for (int distance = 1; distance <= PadReach; distance++) {
            Tile tile = WalkableAt(room, from, step * distance);
            if (tile != null) return tile;
        }
        if (step.x == 0 || step.y == 0) return null;
        return WalkableAt(room, from, new Vector2Int(step.x, 0)) ?? WalkableAt(room, from, new Vector2Int(0, step.y));
    }

    // The tile of the aimed range holding an entity nearest to a tile, none without any
    private static Tile NearestTarget(Room room, Tile from) {
        Tile nearest = null;
        float best = Mathf.Infinity;
        foreach (Tile tile in room.Tiles) {
            if (tile.Selection != Tile.SelectionType.ATTACK || tile.GetEntity() == null || !tile.gameObject.activeInHierarchy) continue;
            float distance = (tile.transform.position - from.transform.position).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = tile;
        }
        return nearest;
    }

    // The tile of the aimed range nearest to a tile in a direction: one in line first, then the nearest aside
    private static Tile StepInRange(Room room, Tile from, Vector2Int step) {
        Vector3 along = new Vector3(step.x, 0f, step.y).normalized;
        Tile nearest = null;
        float best = Mathf.Infinity;
        foreach (Tile tile in room.Tiles) {
            if (tile == from || tile.Selection != Tile.SelectionType.ATTACK || !tile.gameObject.activeInHierarchy) continue;
            Vector3 delta = tile.transform.position - from.transform.position;
            delta.y = 0f;
            float distance = Vector3.Dot(delta, along);
            float aside = (delta - along * distance).magnitude;
            // Within the quarter turn around the direction
            if (distance < 0.5f || aside > distance + 0.1f) continue;
            float score = distance + aside * 2f;
            if (score >= best) continue;
            best = score;
            nearest = tile;
        }
        return nearest;
    }

    // The room's walkable tile at an offset of a tile, in tiles along the world's x and z, whatever its height
    private static Tile WalkableAt(Room room, Tile from, Vector2Int offset) {
        Vector3 position = from.transform.position + new Vector3(offset.x, 0f, offset.y);
        foreach (Tile tile in room.Tiles) {
            if (!tile.isWalkable || !tile.gameObject.activeInHierarchy) continue;
            Vector3 delta = tile.transform.position - position;
            if (Mathf.Abs(delta.x) < 0.3f && Mathf.Abs(delta.z) < 0.3f) return tile;
        }
        return null;
    }

    /// <summary>
    /// Checks if the pointer is over an element of the UI Toolkit screens, which then gets the click instead of the game
    /// </summary>
    private static bool IsPointerOverUI() =>
        GameScene.UI != null && GameScene.UI.Hud.IsPointerOver(GameInput.PointerPosition);

    private class HitDistance : IComparer<RaycastHit> {
        public static readonly HitDistance Instance = new();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
