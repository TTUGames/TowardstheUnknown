using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the main menu's compendium lists: the enemies of the bestiary, in its order (their prefabs give their stats and
/// attacks), and every artifact (the catalog)
/// </summary>
[CreateAssetMenu(fileName = "Compendium", menuName = "TTU/Compendium")]
public class CompendiumData : ScriptableObject
{
    [Tooltip("The enemies' prefabs, in the bestiary's order")] public List<EnemyStats> enemies = new();
    [Tooltip("Every artifact, grouped by rarity in the compendium")] public ArtifactCatalog artifacts;
}
