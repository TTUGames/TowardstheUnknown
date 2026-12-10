using UnityEngine;
using Laconiq.Core;

/// <summary>
/// Fills the <see cref="Discoveries"/> of the compendium from a random run (not the test maps): each enemy of a room entered
/// is met, each enemy dying is defeated once more, each artifact of a chest opened is seen, each artifact in the player's grid
/// is held. Gameplay never calls it
/// </summary>
public class DiscoveryTracker : MonoBehaviour
{
    private InventoryManager inventory;

    private static bool Counts => GameScene.Map != null && GameScene.Map.IsRandomRun;

    // A new run's first discoveries, listed by the results, start empty; a run continued keeps those of its session
    private void Awake()
    {
        if (RunSave.Resumed == null) Discoveries.StartRun();
    }

    private void OnEnable()
    {
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.EntityDied += OnEntityDied;
        // Written as the room is left, behind the wipe, rather than during the victory's slow motion
        GameEvents.RoomLeft += Prefs.Save;
        GameEvents.RunEnded += OnRunEnded;
        GameEvents.ChestOpened += OnChestOpened;
    }

    private void OnDisable()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.EntityDied -= OnEntityDied;
        GameEvents.RoomLeft -= Prefs.Save;
        GameEvents.RunEnded -= OnRunEnded;
        GameEvents.ChestOpened -= OnChestOpened;
    }

    // The artifacts of a chest are seen, even those left in it
    private void OnChestOpened(System.Collections.Generic.IReadOnlyList<Artifact> artifacts)
    {
        if (!Counts) return;
        foreach (Artifact artifact in artifacts) Discoveries.GlimpseArtifact(artifact.ID);
    }

    // Once the player's inventory has its grid (the starting artifacts, or a suspended run's)
    private void Start()
    {
        inventory = GameScene.Player.Inventory;
        inventory.ArtifactsChanged += OnArtifactsChanged;
        OnArtifactsChanged();
    }

    private void OnDestroy()
    {
        if (inventory != null) inventory.ArtifactsChanged -= OnArtifactsChanged;
    }

    private void OnRoomEntered(Room room, bool firstVisit)
    {
        if (!Counts) return;
        bool found = false;
        foreach (EnemyStats enemy in room.Enemies)
            found |= Discoveries.DiscoverEnemy(enemy.ID);
        if (found) Prefs.Save();
    }

    private void OnEntityDied(EntityStats entity)
    {
        if (Counts && entity is EnemyStats) Discoveries.AddDefeat(entity.ID);
    }

    private void OnRunEnded(bool isVictory) => Prefs.Save();

    private void OnArtifactsChanged()
    {
        if (!Counts) return;
        bool found = false;
        foreach (Artifact artifact in inventory.GetPlayerArtifacts())
            found |= Discoveries.DiscoverArtifact(artifact.ID);
        if (found) Prefs.Save();
    }
}
