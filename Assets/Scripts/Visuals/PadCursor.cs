using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// The gamepad's cursor on the board (on <c>Gameplay</c>): four corners around the tile under <see cref="BoardPointer"/>,
/// shown while a gamepad plays (<see cref="InputMode.Pad"/>), gliding from tile to tile and breathing. The mouse needs
/// none: its pointer is the cursor. In both editions: without it a gamepad can't point at a tile
/// </summary>
public class PadCursor : MonoBehaviour
{
    [SerializeField, Required, Tooltip("Unlit, over the selection overlays and the entity rings")] private Material material;
    [SerializeField, SuffixLabel("m"), Tooltip("Above the top of the tiles, over the selection overlays and the path line")] private float height = 0.04f;
    [SerializeField, SuffixLabel("m"), Tooltip("Of each corner's two arms")] private float armLength = 0.26f;
    [SerializeField, SuffixLabel("m")] private float armWidth = 0.055f;
    [SerializeField, SuffixLabel("m"), Tooltip("From the tile's edge to the corners")] private float inset = 0.05f;
    [SerializeField, SuffixLabel("s"), Tooltip("To glide to the next tile, in real time")] private float glideDuration = 0.07f;
    [SerializeField, Range(0, 0.3f), Tooltip("The breath, a share of the cursor's size; still with the reduced animations")] private float pulse = 0.06f;
    [SerializeField, Min(0.1f), SuffixLabel("Hz")] private float pulseSpeed = 1.2f;

    private Transform cursor;
    private Vector3 target;
    private Vector3 velocity;

    private void Awake()
    {
        //Built in world space, outside the Gameplay hierarchy
        var cursorObject = new GameObject("Pad Cursor", typeof(MeshFilter), typeof(MeshRenderer));
        cursor = cursorObject.transform;
        cursorObject.GetComponent<MeshFilter>().sharedMesh = Corners();
        var cursorRenderer = cursorObject.GetComponent<MeshRenderer>();
        cursorRenderer.sharedMaterial = material;
        cursorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cursorRenderer.receiveShadows = false;
        cursorRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        cursorRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        cursorObject.SetActive(false);
    }

    private void OnEnable()
    {
        BoardPointer.TileHovered += OnTileHovered;
        GameInput.ModeChanged += OnModeChanged;
    }

    private void OnDisable()
    {
        BoardPointer.TileHovered -= OnTileHovered;
        GameInput.ModeChanged -= OnModeChanged;
        if (cursor != null) cursor.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (cursor == null) return;
        Destroy(cursor.GetComponent<MeshFilter>().sharedMesh);
        Destroy(cursor.gameObject);
    }

    private void OnModeChanged(InputMode mode) => Show(BoardPointer.HoveredTile);

    private void OnTileHovered(Tile tile) => Show(tile);

    // On the tile under the gamepad's cursor: placed at once when it appears, gliding from the tile it was on otherwise
    private void Show(Tile tile)
    {
        bool shown = tile != null && GameInput.Mode == InputMode.Pad;
        if (shown)
        {
            target = Room.TileTop(tile) + Vector3.up * height;
            if (!cursor.gameObject.activeSelf)
            {
                cursor.position = target;
                velocity = Vector3.zero;
            }
        }
        cursor.gameObject.SetActive(shown);
    }

    // In real time: the cursor moves through a hit stop and a slow motion
    private void LateUpdate()
    {
        if (!cursor.gameObject.activeSelf) return;
        cursor.position = Vector3.SmoothDamp(cursor.position, target, ref velocity, glideDuration, Mathf.Infinity, Time.unscaledDeltaTime);
        float breath = GameSettings.ReducedMotion ? 0f : Mathf.Sin(Time.unscaledTime * pulseSpeed * 2f * Mathf.PI) * pulse * 0.5f;
        cursor.localScale = Vector3.one * (1f - pulse * 0.5f + breath);
    }

    // The four corners of a tile of one meter, lying flat and facing up: two arms each
    private Mesh Corners()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        float edge = 0.5f - inset;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                AddQuad(vertices, triangles, x * edge, z * edge, x * (edge - armLength), z * (edge - armWidth));
                AddQuad(vertices, triangles, x * edge, z * (edge - armWidth), x * (edge - armWidth), z * (edge - armLength));
            }
        var mesh = new Mesh { name = "Pad Cursor Corners" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // A rectangle between two opposite corners, both faces drawn: its winding doesn't depend on the corners' order
    private static void AddQuad(List<Vector3> vertices, List<int> triangles, float x0, float z0, float x1, float z1)
    {
        int first = vertices.Count;
        vertices.Add(new Vector3(x0, 0, z0));
        vertices.Add(new Vector3(x0, 0, z1));
        vertices.Add(new Vector3(x1, 0, z1));
        vertices.Add(new Vector3(x1, 0, z0));
        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3, first, first + 2, first + 1, first, first + 3, first + 2 });
    }
}
