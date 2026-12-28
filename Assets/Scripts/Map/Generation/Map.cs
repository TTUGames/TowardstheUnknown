using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Map : MonoBehaviour
{
    [SerializeField, Tooltip("Shown on the exits of a cleared room (paired with the Classic's in ClassicSkin)")] private GameObject exitVFX;

    private List<List<RoomInfo>> rooms = new List<List<RoomInfo>>();
    private PlayerMove player;

    private Room currentRoom = null;
    private Vector2Int currentRoomPosition = Vector2Int.zero;
    // The side the first room is entered from: none at a run's start, the saved one for a suspended run
    private Direction startDirection = Direction.NULL;
    // The open exit under the pointer, whose portal and destination on the minimap are highlighted
    private TransitionTile hoveredExit;

    /// <summary>
    /// The room the player is in, null while changing rooms
    /// </summary>
    public Room CurrentRoom => currentRoom;

    /// <summary>
    /// The rooms of the map by position, null where there is none
    /// </summary>
    public IReadOnlyList<IReadOnlyList<RoomInfo>> Rooms => rooms;

    /// <summary>
    /// The position of the room the player is in, or going to while changing rooms
    /// </summary>
    public Vector2Int CurrentRoomPosition => currentRoomPosition;

    /// <summary>
    /// The rooms of the map with their position, by x then y
    /// </summary>
    public IEnumerable<(Vector2Int position, RoomInfo room)> AllRooms => All(rooms);

    /// <summary>
    /// The rooms of a map's grid with their position, by x then y
    /// </summary>
    public static IEnumerable<(Vector2Int position, RoomInfo room)> All(IReadOnlyList<IReadOnlyList<RoomInfo>> rooms) {
        for (int x = 0; x < rooms.Count; x++)
            for (int y = 0; y < rooms[x].Count; y++)
                if (rooms[x][y] != null) yield return (new Vector2Int(x, y), rooms[x][y]);
    }

    /// <summary>
    /// The first room of a type, by x then y
    /// </summary>
    public bool TryFindRoom(RoomType type, out Vector2Int position) {
        foreach ((Vector2Int at, RoomInfo room) in AllRooms)
            if (room.GetRoomType() == type) {
                position = at;
                return true;
            }
        position = default;
        return false;
    }

    /// <summary>
    /// A randomly generated run, the real game, rather than a test map (sandbox, gallery, showcase)
    /// </summary>
    public bool IsRandomRun { get; private set; }

    /// <summary>
    /// The run's seed (<see cref="GameRandom"/>), a test map's too
    /// </summary>
    public int Seed => GameRandom.Seed;

    /// <summary>
    /// The run counts for the best score, the leaderboard and the Steam stats and achievements: a random run on a drawn seed.
    /// A seed chosen at launch could be replayed until its best score
    /// </summary>
    public bool IsRanked => IsRandomRun && !GameRandom.Chosen;

	private void Awake() {
        player = GameScene.Player.GetComponent<PlayerMove>();

        MapGeneration generation = GetComponent<MapGeneration>();
        IsRandomRun = generation is RandomMapGeneration;
        RunSave.Data resumed = IsRandomRun ? RunSave.Resumed : null;
        // The run's randomness starts before anything draws from it: a suspended run's seed, the inspector's, or a new one
        if (resumed != null) GameRandom.Begin(resumed.seed, resumed.chosenSeed);
        else {
            int fixedSeed = generation is RandomMapGeneration random ? random.FixedSeed : 0;
            GameRandom.Begin(fixedSeed, fixedSeed != 0);
        }
        Debug.Log("Run seed " + GameRandom.Seed + (GameRandom.Chosen ? " (chosen)" : ""));
        rooms = generation.Generate();
        foreach ((Vector2Int position, RoomInfo room) in AllRooms) room.TileSeed = GameRandom.Derive(position.x, position.y);
        currentRoomPosition = generation.GetSpawnPosition();
        if (resumed != null) Resume(resumed);
        CommandLog.Begin(IsRandomRun, resumed);
    }

	void Start()
    {
        StartCoroutine(EnterRoom(startDirection));
    }

    /// <summary>
    /// A suspended run: its visited rooms as left, the player entering the saved room from its side
    /// </summary>
    private void Resume(RunSave.Data save) {
        // The draws go on as they would have: the save was written before the room it enters loaded
        GameRandom.Restore(save.randomStreams);
        foreach (Vector2Int visited in save.visitedRooms)
            if (RoomExists(visited)) rooms[visited.x][visited.y].MarkVisited(save.relics.Where(relic => relic.room == visited).ToList());
        if (!RoomExists(save.room)) return;
        currentRoomPosition = save.room;
        startDirection = save.enteredFrom;
    }

    /// <summary>
    /// Saves the run as the player enters the current room from <paramref name="fromDirection"/>, before it loads
    /// (<see cref="RunSave"/>): continuing it enters this room again
    /// </summary>
    private void SaveRun(Direction fromDirection) {
        var save = new RunSave.Data {
            seed = Seed,
            chosenSeed = GameRandom.Chosen,
            room = currentRoomPosition,
            enteredFrom = fromDirection,
            health = GameScene.Player.Stats.CurrentHealth,
            randomStreams = GameRandom.Save(),
        };
        foreach ((Vector2Int position, RoomInfo room) in AllRooms)
            if (room.IsAlreadyVisited()) {
                save.visitedRooms.Add(position);
                save.relics.AddRange(room.Relics(position));
            }
        save.items = CommandLog.Snapshot();
        GameScene.Run.Save(save);
        save.commandCount = CommandLog.Count;
        RunSave.Write(save);
        CommandLog.Write();
    }

    // Inactive: the rooms made ahead under it sleep until they load
    private Transform preloadHolder;

    /// <summary>
    /// Makes the unvisited rooms next to the current one ahead, one after the other, each over a few frames
    /// (<see cref="RoomInfo.Preload"/>), so that walking into them costs only their waking: a room's instantiation is the
    /// bulk of its loading
    /// </summary>
    private IEnumerator PreloadNeighbors() {
        if (preloadHolder == null) {
            preloadHolder = new GameObject("Preloaded rooms").transform;
            preloadHolder.SetParent(transform, false);
            preloadHolder.gameObject.SetActive(false);
        }
        Vector2Int from = currentRoomPosition;
        foreach (Direction direction in DirectionConverter.All) {
            yield return null;
            //The player left meanwhile
            if (currentRoomPosition != from) yield break;
            Vector2Int next = from + DirectionConverter.DirToVect(direction);
            if (RoomExists(next)) yield return rooms[next.x][next.y].Preload(preloadHolder);
        }
    }

    private void OnEnable() {
        GameEvents.RunEnded += OnRunEnded;
        BoardPointer.TileHovered += OnTileHovered;
        BoardPointer.TileClicked += OnTileClicked;
        GameEvents.CombatStarted += ClearHoveredExit;
    }

    private void OnDisable() {
        GameEvents.RunEnded -= OnRunEnded;
        BoardPointer.TileHovered -= OnTileHovered;
        BoardPointer.TileClicked -= OnTileClicked;
        GameEvents.CombatStarted -= ClearHoveredExit;
    }

    private void OnTileHovered(Tile tile) {
        TransitionTile exit = tile != null ? tile.GetComponent<TransitionTile>() : null;
        SetHoveredExit(exit != null && exit.IsOpen ? exit : null);
    }

    // An open exit clicked: the player sets off for it
    private void OnTileClicked(Tile tile) {
        if (tile.TryGetComponent(out TransitionTile exit) && exit.IsOpen) exit.Click();
    }

    private void ClearHoveredExit() => SetHoveredExit(null);

    // A run won or lost can't be continued
    private void OnRunEnded(bool isVictory) {
        CommandLog.End();
        if (IsRandomRun) RunSave.Delete();
    }

    private void SetHoveredExit(TransitionTile exit) {
        if (exit == hoveredExit) return;
        if (hoveredExit != null) hoveredExit.SetHovered(false);
        hoveredExit = exit;
        if (exit != null) exit.SetHovered(true);
        GameEvents.TargetExit(exit != null ? currentRoomPosition + DirectionConverter.DirToVect(exit.direction) : null);
    }

    /// <summary>
    /// Loads the room at the current position, deploys the player coming from <paramref name="fromDirection"/> and checks for combat
    /// </summary>
    /// <param name="fromDirection">The direction from which the player entered the room</param>
    private IEnumerator EnterRoom(Direction fromDirection) {
        Vector2Int pos = currentRoomPosition;
        // Between two rooms: not at the run's start, nor in a test map
        if (IsRandomRun && fromDirection != Direction.NULL) SaveRun(fromDirection);
        currentRoom = rooms[pos.x][pos.y].LoadRoom(direction => RoomExists(pos + DirectionConverter.DirToVect(direction)), exitVFX);
        foreach (TransitionTile exit in currentRoom.Exits) {
            Vector2Int next = pos + DirectionConverter.DirToVect(exit.direction);
            exit.SetDestination(Destination(rooms[next.x][next.y]));
        }

        PlayerDeploy deploy = currentRoom.GetComponent<PlayerDeploy>();
        yield return deploy.DeployPlayer(player.transform, fromDirection);
        // The scene's first room is ready before the HUD, which listens to the room's and the combat's events
        while (!GameScene.UI.Hud.IsBuilt) yield return null;
        // The player's step in from the exit plays as the room is revealed, and ends before the player can act
        Coroutine step = deploy.EntryStep != null ? StartCoroutine(deploy.EntryStep) : null;
        if (fromDirection != Direction.NULL) yield return GameScene.UI.Fade.Reveal(unscaledTime: false);
        if (step != null) yield return step;

        player.IsMapTransitioning = false;
        TurnSystem.Instance.CheckForCombatStart();
        StartCoroutine(PreloadNeighbors());
    }

    /// <summary>
    /// What an exit leading to <paramref name="room"/> shows, as the minimap: the garden's way, a relic lies there, visited, or unknown
    /// </summary>
    private static ExitDestination Destination(RoomInfo room) {
        if (room.GetRoomType() is RoomType.ANTECHAMBER or RoomType.BOSS) return ExitDestination.GARDEN;
        if (room.HasLoot) return ExitDestination.TREASURE;
        return room.IsAlreadyVisited() ? ExitDestination.VISITED : ExitDestination.COMBAT;
    }

    /// <summary>
    /// Checks if the room at <paramref name="pos"/> exists
    /// </summary>
    private bool RoomExists(Vector2Int pos) {
        return pos.x >= 0 && pos.y >= 0 && rooms.Count > pos.x && rooms[pos.x].Count > pos.y && rooms[pos.x][pos.y] != null;
	}

    /// <summary>
    /// Moves the player to the adjacent room in the given direction
    /// </summary>
    public void MoveToAdjacentRoom(Direction direction) {
        // One transition at a time, whoever asks (the player's walk, a replayed exit, a probe): a second one would enter a
        // room twice, its late combat check relaunching the player's turn
        if (player.IsMapTransitioning) return;
        player.IsMapTransitioning = true;
        CommandLog.Record(new GameCommand { type = CommandType.Exit, direction = direction });
        StartCoroutine(MoveMapOnSide(direction));
    }

    /// <summary>
    /// Goes straight to a room, entering it from a neighbor it has an exit to (a debug shortcut, DevCheats)
    /// </summary>
    public void JumpTo(Vector2Int room) {
        if (!RoomExists(room) || currentRoom == null || player.IsMapTransitioning) return;
        player.IsMapTransitioning = true;
        CommandLog.Record(new GameCommand { type = CommandType.JumpTo, target = room });
        Direction way = Direction.EAST;
        foreach (Direction direction in DirectionConverter.All) {
            if (!RoomExists(room - DirectionConverter.DirToVect(direction))) continue;
            way = direction;
            break;
        }
        currentRoomPosition = room - DirectionConverter.DirToVect(way);
        StartCoroutine(MoveMapOnSide(way));
    }

    /// <summary>
    /// Deactivates the current room, kept for a next visit, and loads the one on the chosen side.
    /// </summary>
    private IEnumerator MoveMapOnSide(Direction direction) {
        SetHoveredExit(null);
        currentRoom.enabled = false;
        GameEvents.LeaveRoom();

        yield return GameScene.UI.Fade.Cover(unscaledTime: false);

        currentRoom.gameObject.SetActive(false);

        currentRoomPosition += DirectionConverter.DirToVect(direction);
        yield return EnterRoom(DirectionConverter.GetOppositeDirection(direction));
    }
}
