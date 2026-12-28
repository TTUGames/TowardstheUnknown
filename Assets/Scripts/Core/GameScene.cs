using UnityEngine;

/// <summary>
/// Access to the unique objects of the game scene, for the objects that cannot reference them from a serialized field:
/// those spawned at runtime (rooms, enemies, HUD items) and the actions.
/// Each object is looked up once per scene, then cached.
/// </summary>
public static class GameScene
{
    private static PlayerTurn player;
    private static ChangeUI ui;
    private static Map map;
    private static RunStats run;

    /// <summary>
    /// The player, null once dead
    /// </summary>
    public static PlayerTurn Player => player != null ? player : player = Object.FindAnyObjectByType<PlayerTurn>();

    /// <summary>
    /// The game UI, giving access to its menus, HUD and fade
    /// </summary>
    public static ChangeUI UI => ui != null ? ui : ui = Object.FindAnyObjectByType<ChangeUI>();

    /// <summary>
    /// The map, the variant of <c>LevelDesign/Map.prefab</c> of the scene
    /// </summary>
    public static Map Map => map != null ? map : map = Object.FindAnyObjectByType<Map>();

    /// <summary>
    /// The room the player is in, null before the first
    /// </summary>
    public static Room CurrentRoom => Map != null ? Map.CurrentRoom : null;

    /// <summary>
    /// The progress of the run: kills, visited rooms and score
    /// </summary>
    public static RunStats Run => run != null ? run : run = Object.FindAnyObjectByType<RunStats>();

    /// <summary>
    /// A menu covers the game (pause, inventory, results): the board ignores the pointer and the player's shortcuts
    /// </summary>
    public static bool IsGameplayBlocked => UI != null && UI.IsMenuOpen;
}
