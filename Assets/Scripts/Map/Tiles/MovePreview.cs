using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// While the player aims an artifact that pushes, pulls or dashes, marks the tile each moved entity would stop on
/// (<see cref="Tile.IsMovePreview"/>, the hovered tile's overlay with a dashed edge), as <see cref="MoveTowardsAction.Path"/>
/// moves them: a wall or an entity in the way shows where it stops. A line runs from the entity to that tile, along its path,
/// as <see cref="PathLine"/> draws the player's walk, in its own color: a band where chevrons flow towards the landing. The
/// effects in order: a dash moves the player first, so that the push after it starts from where it lands.
/// One for the game, on <c>Gameplay</c> (<see cref="EditionProfile.movePreview"/>)
/// </summary>
public class MovePreview : MonoBehaviour
{
    private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    [SerializeField, Tooltip("The line: PathLine's chevron band in the move preview's color (glowtile_move_arrow)")] private Material arrowMaterial;
    [SerializeField, Tooltip("The line's width, in meters: PathLine's")] private float width = 0.28f;
    [SerializeField, Min(0.1f), Tooltip("Chevrons per meter: one every two widths keeps their shape")] private float chevronsPerMeter = 1.8f;
    [SerializeField, Tooltip("Chevrons per second flowing towards the landing tile")] private float flowSpeed = 1.2f;
    [SerializeField, Tooltip("The line starts this far from the entity's tile, out of its ring, in meters")] private float startGap = 0.3f;
    [SerializeField, Tooltip("The line stops this far from the landing tile's middle, inside its edge, in meters")] private float endGap = 0.3f;
    [SerializeField, Tooltip("Over the tiles' surface, in meters")] private float height = 0.03f;

    private readonly List<Tile> marked = new();
    private readonly List<LineRenderer> lines = new();
    private int linesShown;
    private MaterialPropertyBlock block;
    private float offset;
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

    // From out of the entity's ring to inside the landing tile's edge, through each tile it crosses: nothing when the
    // entity stays where it is
    private void Arrow(List<Tile> path)
    {
        if (arrowMaterial == null || path.Count < 2) return;
        var points = new List<Vector3>();
        foreach (Tile tile in path) points.Add(tile.SurfacePoint + Vector3.up * height);
        // A move of one tile keeps a stretch of line between its two gaps
        float room = Vector3.Distance(points[0], points[1]);
        points[0] = Vector3.MoveTowards(points[0], points[1], Mathf.Min(startGap, room * 0.3f));
        points[^1] = Vector3.MoveTowards(points[^1], points[^2], Mathf.Min(endGap, room * 0.3f));

        LineRenderer line = NextLine();
        line.positionCount = points.Count;
        line.SetPositions(points.ToArray());
    }

    // The chevrons flow towards the landing tiles, as PathLine's
    private void Update()
    {
        if (linesShown == 0) return;
        offset -= flowSpeed * Time.unscaledDeltaTime;
        offset -= Mathf.Floor(offset);
        block ??= new MaterialPropertyBlock();
        block.SetVector(BaseMapST, new Vector4(chevronsPerMeter, 1, offset, 0));
        for (int i = 0; i < linesShown; i++)
            if (lines[i] != null) lines[i].SetPropertyBlock(block);
    }

    private LineRenderer NextLine()
    {
        if (linesShown == lines.Count)
        {
            var line = new GameObject("MoveArrow").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = arrowMaterial;
            line.widthMultiplier = width;
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90, 0, 0);
            line.textureMode = LineTextureMode.Tile;
            line.numCornerVertices = 4;
            line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            line.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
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
