using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes the bestiary of every <see cref="CompendiumData"/> from its enemies' prefabs (<see cref="CompendiumData.enemySources"/>,
/// their GUIDs): their ID, portrait, health, armor and, by phase, movement and attacks with their damage, range and effects.
/// The menu then reads the compendium without loading the prefabs. It bakes again after any import of a prefab or an asset, and
/// before a build; the inspector edits the sources as prefabs
/// </summary>
public class CompendiumBaker : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Any(path => path.EndsWith(".prefab") || (path.EndsWith(".asset") && !path.EndsWith("Compendium.asset")))) BakeAll();
    }

    [MenuItem("Tools/Compendium/Bake")]
    public static void BakeAll()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:CompendiumData"))
        {
            var data = AssetDatabase.LoadAssetAtPath<CompendiumData>(AssetDatabase.GUIDToAssetPath(guid));
            if (data != null) Bake(data);
        }
    }

    public static void Bake(CompendiumData data)
    {
        var enemies = new List<CompendiumData.Enemy>();
        foreach (string source in data.enemySources)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(source));
            if (prefab != null && prefab.TryGetComponent(out EnemyStats stats)) enemies.Add(Enemy(prefab, stats));
        }
        // Written only when it changed: the write imports the asset again
        if (JsonUtility.ToJson(new Wrapper { enemies = enemies }) == JsonUtility.ToJson(new Wrapper { enemies = data.enemies })) return;
        data.enemies = enemies;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
    }

    private class Wrapper
    {
        public List<CompendiumData.Enemy> enemies;
    }

    private static CompendiumData.Enemy Enemy(GameObject prefab, EnemyStats stats)
    {
        var enemy = new CompendiumData.Enemy { id = stats.ID, portrait = stats.TimelineIcon, health = stats.MaxHealth, armor = stats.Armor };
        if (prefab.TryGetComponent(out DraregAI drareg))
        {
            var layouts = Field<List<EnemyPatternSet>>(drareg, "firstPhaseLayouts");
            enemy.phases.Add(Phase(0, stats.maxMovementPoints, layouts.SelectMany(layout => layout.patterns)));
            var second = Field<EnemyPatternSet>(drareg, "secondPhase").patterns
                .Append(Field<EnemyPatternData>(drareg, "ultimateSuccess")).Append(Field<EnemyPatternData>(drareg, "ultimateFail"));
            int threshold = prefab.TryGetComponent(out DraregStats draregStats) ? Field<int>(draregStats, "phaseTransitionThreshold") : 0;
            enemy.phases.Add(Phase(threshold, Field<int>(drareg, "secondPhaseMovementPoints"), second));
        }
        else if (prefab.TryGetComponent(out EnemyAI ai))
            enemy.phases.Add(Phase(0, stats.maxMovementPoints, ai.AllPatterns));
        return enemy;
    }

    private static T Field<T>(object owner, string name)
    {
        for (System.Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) return (T)field.GetValue(owner);
        }
        throw new System.MissingFieldException(owner.GetType().Name, name);
    }

    // The patterns once each, in their order
    private static CompendiumData.Phase Phase(int fromHealth, int movement, IEnumerable<EnemyPatternData> patterns)
    {
        var phase = new CompendiumData.Phase { fromHealth = fromHealth, movement = movement };
        foreach (EnemyPatternData pattern in patterns.Where(pattern => pattern != null).Distinct())
            phase.attacks.Add(Attack(pattern));
        return phase;
    }

    private static CompendiumData.Attack Attack(EnemyPatternData pattern)
    {
        var attack = new CompendiumData.Attack {
            name = pattern.name,
            minRange = pattern.range.min,
            maxRange = pattern.range.max,
            shape = pattern.range.shape,
            area = pattern.isAreaOfEffect,
        };
        foreach (CombatEffect effect in pattern.castEffects.Concat(pattern.effects).Where(effect => effect != null))
        {
            switch (effect)
            {
                case DamageEffect damage when damage.on != EffectTarget.Caster:
                    attack.minDamage += damage.minDamage;
                    attack.maxDamage += damage.maxDamage;
                    break;
                case MoveEffect move when move.distance != 0:
                    bool caster = move.moved == EffectTarget.Caster;
                    attack.effects.Add(new CompendiumData.Effect {
                        kind = caster ? CompendiumData.EffectKind.Dash : move.distance > 0 ? CompendiumData.EffectKind.Pull : CompendiumData.EffectKind.Push,
                        value = Mathf.Abs(move.distance), onCaster = caster });
                    break;
                case ArmorEffect armor:
                    attack.effects.Add(new CompendiumData.Effect { kind = CompendiumData.EffectKind.Armor, value = armor.armor, onCaster = armor.on == EffectTarget.Caster });
                    break;
                case HealEffect heal:
                    attack.effects.Add(new CompendiumData.Effect { kind = CompendiumData.EffectKind.Heal, value = heal.heal, onCaster = heal.on == EffectTarget.Caster });
                    break;
                case StatModifierEffect status when status.status != null:
                    attack.effects.Add(new CompendiumData.Effect { kind = CompendiumData.EffectKind.Status, status = status.status.name, turns = status.duration, onCaster = status.on == EffectTarget.Caster });
                    break;
            }
        }
        return attack;
    }
}

/// <summary>
/// The compendium's inspector: its enemies' prefabs as sources, baked on any change
/// </summary>
[CustomEditor(typeof(CompendiumData))]
public class CompendiumDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var data = (CompendiumData)target;
        // Before any change, so that undo gives the sources back
        Undo.RecordObject(data, "Compendium sources");
        EditorGUILayout.LabelField("Bestiary sources (prefabs, in order)", EditorStyles.boldLabel);
        bool changed = false;
        for (int i = 0; i < data.enemySources.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(data.enemySources[i]));
            var picked = (GameObject)EditorGUILayout.ObjectField(prefab, typeof(GameObject), false);
            if (picked != prefab && picked != null)
            {
                data.enemySources[i] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(picked));
                changed = true;
            }
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                data.enemySources.RemoveAt(i);
                changed = true;
                EditorGUILayout.EndHorizontal();
                break;
            }
            EditorGUILayout.EndHorizontal();
        }
        var added = (GameObject)EditorGUILayout.ObjectField("Add", null, typeof(GameObject), false);
        if (added != null)
        {
            data.enemySources.Add(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(added)));
            changed = true;
        }
        if (changed)
        {
            EditorUtility.SetDirty(data);
            CompendiumBaker.Bake(data);
        }
        if (GUILayout.Button("Bake")) CompendiumBaker.Bake(data);
        EditorGUILayout.Space();
        DrawDefaultInspector();
    }
}

/// <summary>
/// Bakes the compendiums before a player build: a prefab changed outside the editor's imports still shows as it is
/// </summary>
public class CompendiumBuildBake : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) => CompendiumBaker.BakeAll();
}
