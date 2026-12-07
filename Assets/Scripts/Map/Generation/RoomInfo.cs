using UnityEngine;

/// <summary>
/// Stores info about a room composing a map
/// </summary>
public class RoomInfo
{
	private Room roomPrefab;
	//Kept deactivated once left, and shown again as it was when the player comes back
	private Room loadedRoom;
	//Made ahead, inactive under the map, while the player is next door: its first load only activates it
	private Room preloaded;
	//Being made ahead, over a few frames
	private AsyncInstantiateOperation<Room> preloading;

	private bool alreadyVisited;
	// The relics a suspended run left in the room, laid again when it first loads
	private System.Collections.Generic.List<RunSave.Relic> savedRelics;
	private int layoutIndex;

	/// <summary>
	/// The seed of the room's tiles' models and turns, from its position in the run (<see cref="GameRandom.Derive"/>): the
	/// same room looks the same whenever it loads
	/// </summary>
	public int TileSeed { get; set; }

	/// <param name="roomPrefab">The prefab that will be used when loading this room</param>
	/// <param name="layoutIndex">The room's layout that will be used when loading this room</param>
    public RoomInfo(Room roomPrefab, int layoutIndex) {
		this.roomPrefab = roomPrefab;
		this.layoutIndex = layoutIndex;
		alreadyVisited = false;
	}

	/// <summary>
	/// Loads the corresponding room with its chosen layout (enemies or treasure) if it's the first time the room is visited,
	/// removing the exits leading nowhere and adding <paramref name="exitVFX"/> on the others.
	/// A room visited before is reactivated as the player left it
	/// </summary>
	public Room LoadRoom(System.Func<Direction, bool> hasExit, GameObject exitVFX) {
		if (loadedRoom != null) {
			loadedRoom.gameObject.SetActive(true);
			loadedRoom.enabled = true;
		}
		else {
			// Entered before its preload is done: it finishes now
			if (preloading != null) {
				preloading.WaitForCompletion();
				preloaded = preloading.Result[0];
				preloading = null;
			}
			if (preloaded != null) {
				loadedRoom = preloaded;
				preloaded = null;
				loadedRoom.transform.SetParent(null, false);
			}
			else loadedRoom = Object.Instantiate(roomPrefab);
			loadedRoom.DressTiles(TileSeed);
			EditionMaterials.Apply(loadedRoom.gameObject);
			loadedRoom.SetExits(hasExit, exitVFX);
			if (savedRelics != null) loadedRoom.RestoreRelics(savedRelics);
			savedRelics = null;
		}
		loadedRoom.Init(this);
		alreadyVisited = true;
		return loadedRoom;
	}

	/// <summary>
	/// Makes the room ahead of its first visit, under <paramref name="holder"/>, an inactive object: its objects wake when it
	/// loads. Instantiated asynchronously, its objects integrated a few milliseconds a frame, rather than in one frame of 3
	/// to 10 ms. Nothing if it is already made
	/// </summary>
	public System.Collections.IEnumerator Preload(Transform holder) {
		if (loadedRoom != null || preloaded != null || preloading != null) yield break;
		AsyncInstantiateOperation<Room> operation = Object.InstantiateAsync(roomPrefab, holder);
		preloading = operation;
		yield return operation;
		// Loaded meanwhile: LoadRoom took it
		if (preloading != operation) yield break;
		preloaded = operation.Result[0];
		preloading = null;
	}

	/// <summary>
	/// The name of the room's prefab (CombatRoom08)
	/// </summary>
	public string PrefabName => roomPrefab.name;

	public RoomType GetRoomType() {
		return roomPrefab.type;
	}

	/// <summary>
	/// A relic lies in the room: one not picked up yet once loaded, or the chest of a treasure room or of the antechamber
	/// before the first visit
	/// </summary>
	public bool HasLoot => loadedRoom != null ? loadedRoom.HasLoot
		: alreadyVisited ? savedRelics != null : roomPrefab.type is RoomType.TREASURE or RoomType.ANTECHAMBER;

	/// <summary>
	/// A room of a suspended run visited before it was saved: it loads as left, without its layout (its enemies dead), with
	/// the relics left lying in it
	/// </summary>
	public void MarkVisited(System.Collections.Generic.List<RunSave.Relic> relics) {
		alreadyVisited = true;
		if (relics.Count > 0) savedRelics = relics;
	}

	/// <summary>
	/// The relics lying in the room for a suspended run: those of the room loaded, or those a suspended run left in it
	/// before it loads again
	/// </summary>
	public System.Collections.Generic.IEnumerable<RunSave.Relic> Relics(Vector2Int position) =>
		loadedRoom != null ? loadedRoom.LyingRelics(position) : savedRelics ?? new System.Collections.Generic.List<RunSave.Relic>();

	public bool IsAlreadyVisited() {
		return alreadyVisited;
	}

	public int GetLayoutIndex() {
		return alreadyVisited ? -1 : layoutIndex;
	}
}
