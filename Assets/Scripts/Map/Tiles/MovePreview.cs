using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// While the player aims an artifact that pushes, pulls or dashes, marks the tile each moved entity would stop on
/// (<see cref="Tile.IsMovePreview"/>, a dashed square), as <see cref="MoveTowardsAction.Path"/> moves them: a wall or an entity
/// in the way shows where it stops. A dashed arrow runs from where the entity stands to that square, along its path. The
/// effects in order: a dash moves the player first, so that the push after it starts from where it lands.
/// One for the game, on <c>Gameplay</c> (<see cref="EditionProfile.movePreview"/>)
/// </summary>
public class MovePreview : MonoBehaviour
{
    [SerializeField, Tooltip("The arrow's line and head: a dash tiled along the line (glowtile_move_arrow)")] private Material arrowMaterial;
    [SerializeField, Tooltip("The arrow's width, in meters")] private float arrowWidth = 0.13f;
    [SerializeField, Tooltip("The dashes per meter of line")] private float dashesPerMeter = 3.5f;
    [SerializeField, Tooltip("Where the arrow stops short of the landing tile's middle: the square's edge, in meters")] private float squareInset = 0.42f;
    [SerializeField, Tooltip("The arrow's head, each side's length, in meters")] private float headLength = 0.24f;
    [SerializeField, Tooltip("Over the tiles' surface, in meters")] private float height = 0.03f;

    private readonly List<Tile> marked = new();
    private readonly List<LineRenderer> lines = new();
    private int linesShown;
    private PlayerAttack attack;

    // The player's own Awake may come later: its component is read from the object
    private void OnEnable()
    {
        if (GameScene.Player != null && GameScene.Player.TryGetComponent(out attack)) attack.TargetsPreviewed += Show;
    }

    private void OnDisable()
    {
        if (attack != null) attack.TargetsPreviewed -= Show;
        Hide();
    }

    private void Show(Artifact artifact, IReadOnlyList<EntityStats> targets)
    {
        Hide();
        if (artifact == null || !Edition.Profile.movePreview || targets.Count == 0) return;
        Tile casterTile = attack.Stats.Tile;
        foreach (EntityStats target in targets)
        {
            Tile from = casterTile, targetTile = target.Tile;
            foreach (CombatEffect effect in artifact.Data.effects)
            {
                if (effect is not MoveEffect move || move.distance == 0) continue;
                bool casterMoves = move.moved == EffectTarget.Caster;
                List<Tile> path = MoveTowardsAction.Path(casterMoves ? from : targetTile, casterMoves ? targetTile : from, move.distance);
                Tile landing = path[path.Count - 1];
                if (casterMoves) from = landing;
                else targetTile = landing;
                if (Mark(landing)) Arrow(path);
            }
        }
    }

    private bool Mark(Tile tile)
    {
        if (tile == null || marked.Contains(tile)) return false;
        marked.Add(tile);
        tile.IsMovePreview = true;
        return true;
    }

    // From the first tile of the path (where the entity stands) to the landing square's edge, through each tile it crosses,
    // then a head: nothing when the entity stays where it is
    private void Arrow(List<Tile> path)
    {
        if (arrowMaterial == null || path.Count < 2) return;
        var points = new List<Vector3>();
        foreach (Tile tile in path) points.Add(tile.SurfacePoint + Vector3.up * height);
        Vector3 end = points[^1], before = points[^2];
        Vector3 direction = (end - before).normalized;
        points[^1] = end - direction * squareInset;

        LineRenderer line = NextLine();
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(dashesPerMeter, 1);
        line.positionCount = points.Count;
        line.SetPositions(points.ToArray());

        // The head, its point on the square's edge: one stroke, its texture held on a dash
        Vector3 tip = points[^1], side = Vector3.Cross(Vector3.up, direction);
        LineRenderer head = NextLine();
        head.textureMode = LineTextureMode.Tile;
        head.textureScale = new Vector2(0.01f, 1);
        head.positionCount = 3;
        head.SetPositions(new[] { tip - direction * headLength + side * headLength, tip, tip - direction * headLength - side * headLength });
    }

    private LineRenderer NextLine()
    {
        if (linesShown == lines.Count)
        {
            var line = new GameObject("MoveArrow").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = arrowMaterial;
            line.widthMultiplier = arrowWidth;
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90, 0, 0);
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.useWorldSpace = true;
            lines.Add(line);
        }
        LineRenderer shown = lines[linesShown++];
        shown.enabled = true;
        return shown;
    }

    private void Hide()
    {
        foreach (Tile tile in marked)
            if (tile != null) tile.IsMovePreview = false;
        marked.Clear();
        for (int i = 0; i < linesShown; i++)
            if (lines[i] != null) lines[i].enabled = false;
        linesShown = 0;
    }
}
