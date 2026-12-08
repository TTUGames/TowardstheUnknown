using System.Collections;
using UnityEngine;

public class TileOverlay : MonoBehaviour
{
    [SerializeField] Material attackMaterial;
    [SerializeField] Material movementMaterial;
    [SerializeField] Material targetMaterial;
    [SerializeField] Material deployMaterial;
    [SerializeField, Tooltip("The tiles a hovered enemy can hit this turn")] Material threatMaterial;
    [SerializeField, Tooltip("The tiles in an aimed artifact's range that its line of sight can't reach")] Material blockedMaterial;
    [SerializeField, Tooltip("Where an aimed push, pull or dash would leave an entity: a dashed square, apart from the deploy's gold and the relics' (the Classic shows the deploy material, ClassicSkin)")] Material landingMaterial;
    [SerializeField, Tooltip("The blink of a refused click: neutral, apart from the threat's red (the Classic blinks the threat material, ClassicSkin)")] Material refusedMaterial;

    private MeshRenderer meshRenderer;
    // The Anniversary material painted: a switch paints it again in the edition shown (EditionMaterials doesn't know the paint)
    private Material painted;

	private void Awake() {
		meshRenderer = GetComponentInChildren<MeshRenderer>();
		meshRenderer.enabled = false;
	}

	// The overlay's materials in the edition shown: they are set at each paint, after the room's materials were swapped
	private void Paint(Material material) {
		painted = material;
		EditionSkin skin = GameAssets.Instance.classicSkin;
		meshRenderer.sharedMaterial = skin != null ? skin.Current(material) : material;
	}

	// A room left misses the switches: it catches up when it comes back
	private void OnEnable() {
		OnEditionChanged(Edition.Current);
		Edition.Changed += OnEditionChanged;
	}

	private void OnEditionChanged(GameEdition edition) {
		if (painted != null) Paint(painted);
	}

	public void SetSelectable(Tile.SelectionType selectionType) {
		if (selectionType == Tile.SelectionType.NONE || (selectionType != Tile.SelectionType.DEPLOY && !TurnSystem.Instance.IsCombat)) {
			meshRenderer.enabled = false;
			return;
		}
		meshRenderer.enabled = true;
		Paint(selectionType switch {
			Tile.SelectionType.ATTACK => attackMaterial,
			Tile.SelectionType.MOVEMENT => movementMaterial,
			_ => deployMaterial,
		});
	}

	/// <summary>
	/// What a tile shows over its selection: the entities an aimed artifact hits, where an aimed push or dash would leave an
	/// entity (MovePreview, the landing square), what a hovered enemy can hit, where the boss's ultimate misses (Refuge, the
	/// deploy material: where to stand), the aimed range an obstacle hides
	/// </summary>
	public enum Mark { Target, MovePreview, Threat, OutOfSight, Refuge }

	public void Show(Mark mark) {
		meshRenderer.enabled = true;
		Paint(mark switch {
			Mark.Target => targetMaterial,
			Mark.MovePreview => landingMaterial != null ? landingMaterial : deployMaterial,
			Mark.Refuge => deployMaterial,
			Mark.Threat => threatMaterial,
			_ => blockedMaterial,
		});
	}

	// Shown, hidden, shown, in real seconds, then the tile paints itself again
	private static readonly float[] blinkSteps = { 0.08f, 0.06f, 0.14f };
	private Coroutine blinking;

	/// <summary>
	/// While it blinks, the tile's paint waits: the blink paints the tile again when it ends
	/// </summary>
	public bool IsBlinking => blinking != null;

	// A room left stops the coroutines: the tile must paint again when it comes back
	private void OnDisable() {
		blinking = null;
		Edition.Changed -= OnEditionChanged;
	}

	/// <summary>
	/// Blinks the refused material twice, a neutral grey: a click on the tile was refused
	/// </summary>
	public void BlinkRefused(Tile tile) {
		if (blinking != null) StopCoroutine(blinking);
		blinking = StartCoroutine(Blink(tile));
	}

	/// <summary>
	/// Shows the threat material (or another mark's) for <paramref name="seconds"/> real seconds and until <paramref name="untilGameSeconds"/>
	/// game seconds have passed (the strike: a hit stop or a slow motion holds it), then the tile paints itself again: an
	/// enemy's attack is aimed at it, or will leave an entity there
	/// </summary>
	public void Flash(Tile tile, float seconds, float untilGameSeconds = 0, Mark mark = Mark.Threat) {
		if (blinking != null) StopCoroutine(blinking);
		blinking = StartCoroutine(Hold(tile, seconds, untilGameSeconds, mark));
	}

	private IEnumerator Hold(Tile tile, float seconds, float untilGameSeconds, Mark mark) {
		Show(mark);
		float realEnd = Time.unscaledTime + seconds, gameEnd = Time.time + untilGameSeconds;
		while (Time.unscaledTime < realEnd || Time.time < gameEnd) yield return null;
		blinking = null;
		tile.Paint();
	}

	private IEnumerator Blink(Tile tile) => Blink(tile, blinkSteps);

	private IEnumerator Blink(Tile tile, float[] steps) {
		for (int i = 0; i < steps.Length; i++) {
			meshRenderer.enabled = i % 2 == 0;
			Paint(refusedMaterial != null ? refusedMaterial : threatMaterial);
			yield return new WaitForSecondsRealtime(steps[i]);
		}
		blinking = null;
		tile.Paint();
	}
}
