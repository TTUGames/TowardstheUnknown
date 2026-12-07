using UnityEngine;

/// <summary>
/// Fills the <see cref="Discoveries"/> of the compendium from a random run (not the test maps): each enemy of a room entered
/// is met, each enemy dying is defeated once more, each artifact in the player's grid is held. Gameplay never calls it
/// </summary>
public class DiscoveryTracker : MonoBehaviour
{
    private InventoryManager inventory;

    private static bool Counts => GameScene.Map != null && GameScene.Map.IsRandomRun;

    private void OnEnable()
    {
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.EntityDied += OnEntityDied;
        GameEvents.CombatEnded += Prefs.Save;
        GameEvents.RunEnded += OnRunEnded;
    }

    private void OnDisable()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.EntityDied -= OnEntityDied;
        GameEvents.CombatEnded -= Prefs.Save;
        GameEvents.RunEnded -= OnRunEnded;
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
        foreach (EnemyStats enemy in room.GetComponentsInChildren<EnemyStats>())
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
