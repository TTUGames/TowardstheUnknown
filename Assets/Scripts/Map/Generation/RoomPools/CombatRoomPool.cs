using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The combat rooms and their enemy layouts, drawn by difficulty from the Map stream, a room once at most in the run
/// (<see cref="RandomMapGeneration"/> checks that each difficulty has enough rooms)
/// </summary>
public class CombatRoomPool
{
	// The order is part of the generation: changing it changes the map of a seed
	private readonly List<(Room room, int layoutIndex, int difficulty)> layouts;

	public CombatRoomPool(IEnumerable<Room> rooms) {
		layouts = rooms.SelectMany(room => room.Layout.enemyLayouts.Select((layout, index) => (room, index, layout.difficulty))).ToList();
	}

	public RoomInfo GetRoom(int difficulty) {
		var picked = GameRandom.Map.Pick(layouts.Where(layout => layout.difficulty == difficulty).ToList());
		layouts.RemoveAll(layout => layout.room == picked.room);
		return new RoomInfo(picked.room, picked.layoutIndex);
	}
}
