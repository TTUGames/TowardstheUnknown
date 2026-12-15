using System.Linq;
using Laconiq.Debugging;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The shortcuts of the editor and development builds (the Debug controls are never enabled in release builds): F12 saves a
/// screenshot in the Pictures folder of the persistent data path and, in a run, F5 starts a new one,
/// F4 gives the player a random artifact it doesn't have, at the first free place of its grid, F6 makes the player invincible
/// (never under 1 health), F7 reveals the whole minimap, F8 goes to Drareg's room out of combat. The same cheats are listed
/// in the debug menu of com.laconiq.debug (F1, <see cref="DebugMenu"/>), and its overlay (F9, <see cref="DebugOverlay"/>)
/// shows the frame rate and the worst frame, the errors logged, the version, the edition and the map's seed. Made at the
/// first scene and kept
/// </summary>
public class DevCheats : MonoBehaviour
{
    // F2 switches the edition
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure()
    {
        DebugTools.MenuKey = Key.F1;
        DebugTools.OverlayKey = Key.F9;
        DebugOverlay.Corner = OverlayCorner.TopLeft;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (!Debug.isDebugBuild) return;
        var go = new GameObject(nameof(DevCheats));
        DontDestroyOnLoad(go);
        go.AddComponent<DevCheats>();
    }

    private DebugWatch version, edition, seed;
    private DebugEntry[] entries;

    private void OnEnable()
    {
        Controls.DebugActions debug = GameInput.Controls.Debug;
        debug.GiveArtifact.performed += OnGiveArtifact;
        debug.Invincible.performed += OnInvincible;
        debug.RevealMap.performed += OnRevealMap;
        debug.GoToBoss.performed += OnGoToBoss;
        debug.RestartGame.performed += OnRestart;
        debug.Screenshot.performed += OnScreenshot;

        version = DebugOverlay.Watch("Version", () => Application.version);
        edition = DebugOverlay.Watch("Edition", () => Edition.Current);
        seed = DebugOverlay.Watch("Seed", () => GameScene.Map != null && GameScene.Map.Seed != 0 ? GameScene.Map.Seed.ToString() : "-");
        // Their keys are the Debug map's, rebindable in the input asset: the menu only lists them
        entries = new[]
        {
            DebugMenu.Add("Run/New run (F5)", Restart),
            DebugMenu.Add("Run/Give an artifact (F4)", GiveArtifact),
            DebugMenu.AddToggle("Run/Invincible (F6)", () => GameScene.Player != null && GameScene.Player.Stats.Immortal, _ => ToggleInvincible()),
            DebugMenu.Add("Combat/Hit the enemies for 999", HitEnemies),
            DebugMenu.Add("Map/Reveal the map (F7)", RevealMap),
            DebugMenu.Add("Map/Go to Drareg (F8)", GoToBoss),
            DebugMenu.Add("Tools/Screenshot (F12)", Screenshot),
        };
    }

    private void OnDisable()
    {
        Controls.DebugActions debug = GameInput.Controls.Debug;
        debug.GiveArtifact.performed -= OnGiveArtifact;
        debug.Invincible.performed -= OnInvincible;
        debug.RevealMap.performed -= OnRevealMap;
        debug.GoToBoss.performed -= OnGoToBoss;
        debug.RestartGame.performed -= OnRestart;
        debug.Screenshot.performed -= OnScreenshot;

        version.Dispose();
        edition.Dispose();
        seed.Dispose();
        foreach (DebugEntry entry in entries) entry.Dispose();
    }

    private void OnRestart(InputAction.CallbackContext context) => Restart();
    private void OnScreenshot(InputAction.CallbackContext context) => Screenshot();
    private void OnGiveArtifact(InputAction.CallbackContext context) => GiveArtifact();
    private void OnInvincible(InputAction.CallbackContext context) => ToggleInvincible();
    private void OnRevealMap(InputAction.CallbackContext context) => RevealMap();
    private void OnGoToBoss(InputAction.CallbackContext context) => GoToBoss();

    private static void Restart()
    {
        if (GameScene.Map != null) GameFlow.StartRun();
    }

    private static void Screenshot()
    {
        string folder = System.IO.Path.Combine(Application.persistentDataPath, "Pictures");
        System.IO.Directory.CreateDirectory(folder);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"screenshot_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png"));
    }

    private static void GiveArtifact()
    {
        if (GameScene.Map == null || GameScene.Player == null) return;
        InventoryManager inventory = GameScene.Player.Inventory;
        TetrisInventoryData grid = inventory.Data;
        ArtifactData[] candidates = inventory.Catalog.artifacts
            .Where(data => data != null && grid.Artifacts.All(owned => owned.Data != data))
            .OrderBy(_ => Random.value).ToArray();
        foreach (ArtifactData data in candidates)
            for (int rotation = 0; rotation < 360; rotation += 90)
            {
                var item = new TetrisInventoryItem { itemData = data.CreateArtifact(), rotation = rotation };
                if (!grid.FindSlotForItem(item, out Vector2Int slot)) continue;
                grid.AddItem(slot, item);
                Debug.Log($"Dev - Artifact given: {data.name}");
                return;
            }
        Debug.Log("Dev - No artifact fits in the grid");
    }

    private static void ToggleInvincible()
    {
        if (GameScene.Map == null) return;
        EntityStats stats = GameScene.Player.Stats;
        stats.Immortal = !stats.Immortal;
        Debug.Log("Dev - Invincible: " + stats.Immortal);
    }

    /// <summary>
    /// Ends a combat at once; Drareg's first phase stops at its threshold, so a first hit shows his second form
    /// </summary>
    private static void HitEnemies()
    {
        Map map = GameScene.Map;
        if (map == null || map.CurrentRoom == null || !TurnSystem.Instance.IsCombat) return;
        foreach (EnemyStats enemy in map.CurrentRoom.Enemies)
        {
            if (enemy == null) continue;
            EnemyStats target = enemy;
            ActionManager.AddToBottom(() => target.TakeDamage(GameScene.Player.Stats.DamageTo(target, 999)));
        }
        Debug.Log("Dev - Enemies hit for 999");
    }

    private static void RevealMap()
    {
        if (GameScene.Map == null) return;
        GameScene.UI.Minimap.RevealAll();
        Debug.Log("Dev - Map revealed");
    }

    private static void GoToBoss()
    {
        Map map = GameScene.Map;
        if (map == null || map.CurrentRoom == null || TurnSystem.Instance.IsCombat) return;
        if (!map.TryFindRoom(RoomType.BOSS, out Vector2Int boss)) return;
        Debug.Log($"Dev - Going to the boss room {boss}");
        map.JumpTo(boss);
    }
}
