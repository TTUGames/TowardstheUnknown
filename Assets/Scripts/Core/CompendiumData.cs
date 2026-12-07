using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the journal's compendium lists: the bestiary, in its order, and every artifact (the catalog). The bestiary is baked
/// from the enemies' prefabs (<see cref="enemySources"/>) by CompendiumBaker in the editor, so that the menu reads their
/// stats and attacks without loading the prefabs, their models, VFX and sounds
/// </summary>
[CreateAssetMenu(fileName = "Compendium", menuName = "TTU/Compendium")]
public class CompendiumData : ScriptableObject
{
    [Serializable]
    public class Enemy
    {
        // The EntityData ID: the key of its name, its description and its discoveries
        public string id;
        public Sprite portrait;
        public int health;
        public int armor;
        // Its phases: one, or Drareg's two
        public List<Phase> phases = new();
    }

    [Serializable]
    public class Phase
    {
        [Tooltip("The health it starts at, 0 for the first phase")] public int fromHealth;
        public int movement;
        public List<Attack> attacks = new();
    }

    [Serializable]
    public class Attack
    {
        // The pattern asset's name, a key of the Entities table
        public string name;
        public int minDamage, maxDamage;
        public int minRange, maxRange;
        public TileSearchConfig.Shape shape;
        public bool area;
        public List<Effect> effects = new();
    }

    public enum EffectKind { Push, Pull, Dash, Armor, Heal, Status }

    [Serializable]
    public class Effect
    {
        public EffectKind kind;
        // The tiles moved, the armor or the health given
        public int value;
        // A status' asset name (AttackDown...): the UI key Status<name> names it
        public string status;
        public int turns;
        // The caster is affected (its own armor, a buff), not the target
        public bool onCaster;
    }

    [Tooltip("The bestiary, in its order, baked from the prefabs below (CompendiumBaker): edit the sources, not this list")]
    public List<Enemy> enemies = new();
    [HideInInspector, Tooltip("The GUIDs of the enemies' prefabs the bestiary is baked from: an editor-only source, never loaded")]
    public List<string> enemySources = new();
    [Tooltip("Every artifact, grouped by rarity in the compendium")] public ArtifactCatalog artifacts;
}
