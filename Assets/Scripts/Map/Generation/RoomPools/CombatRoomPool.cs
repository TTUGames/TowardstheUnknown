using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The combat rooms and their enemy layouts by difficulty, drawn without repeat from the Map stream. A room already drawn in
/// the run, at another difficulty, is drawn again only when every room of the difficulty was
/// </summary>

public class CombatRoomPool
{
	private Dictionary<int, List<(Room room, int layoutIndex)>> unusedRoomLayoutsByDifficulty; //Difficulty -> (room, layoutIndex)
	private Dictionary<int, List<(Room room, int layoutIndex)>> usedRooms;
	// The rooms drawn so far in the run, whatever their layout's difficulty
	private readonly HashSet<Room> drawn = new();
    public CombatRoomPool(IEnumerable<Room> rooms) {
		usedRooms = new Dictionary<int, List<(Room room, int layoutIndex)>>();
		unusedRoomLayoutsByDifficulty = new Dictionary<int, List<(Room room, int layoutIndex)>>();
		foreach(Room room in rooms) {
			List<RoomLayout.EnemyLayout> layouts = room.Layout.enemyLayouts;
			for (int layoutIndex = 0; layoutIndex < layouts.Count; ++layoutIndex) {
				int layoutDifficulty = layouts[layoutIndex].difficulty;
				if (!unusedRoomLayoutsByDifficulty.ContainsKey(layoutDifficulty)) {
					unusedRoomLayoutsByDifficulty.Add(layoutDifficulty, new List<(Room room, int layoutIndex)>());
					usedRooms.Add(layoutDifficulty, new List<(Room room, int layoutIndex)>());
				}

				unusedRoomLayoutsByDifficulty[layoutDifficulty].Add((room, layoutIndex));
			}
		}
	}

	public RoomInfo GetRoom(int difficulty) {
		if (!unusedRoomLayoutsByDifficulty.TryGetValue(difficulty, out List<(Room room, int layoutIndex)> possibleRooms))
			throw new System.Exception($"No combat room has an enemy layout of difficulty {difficulty}");
		if (possibleRooms.Count == 0) {
			unusedRoomLayoutsByDifficulty[difficulty] = usedRooms[difficulty];
			usedRooms[difficulty] = new List<(Room room, int layoutIndex)>();
			possibleRooms = unusedRoomLayoutsByDifficulty[difficulty];
		}

		// The rooms not seen yet in the run first
		List<(Room room, int layoutIndex)> unseen = possibleRooms.Where(candidate => !drawn.Contains(candidate.room)).ToList();
		(Room room, int layoutIndex) picked = GameRandom.Map.Pick(unseen.Count > 0 ? unseen : possibleRooms);
		drawn.Add(picked.room);

		possibleRooms.Remove(picked);
		usedRooms[difficulty].Add(picked);

		return new RoomInfo(picked.room, picked.layoutIndex);
	}
}
