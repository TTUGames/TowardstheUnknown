using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows on the entity's model what its stats hold beyond its health: the aura of each status it has
/// (<see cref="StatusEffectData.aura"/>) and the armor while it has some, which
/// <see cref="ArmorBreakFeedback"/> then shatters (shards of its glass circling the body). Follows <see cref="EntityStats.StatsChanged"/>; an aura that ends stops
/// emitting and goes once its particles are gone. The Anniversary's: turned off by an <see cref="EditionOnly"/> in the Classic,
/// whose statuses read in the tooltips only
/// </summary>
[DisallowMultipleComponent]
public class StatusAuras : MonoBehaviour
{
    [SerializeField, Tooltip("Around the entity while it has armor: shards of the glass ArmorBreakFeedback shatters")] private GameObject armorAura;
    [SerializeField, Min(0.1f), Tooltip("The auras' size in the world, whatever the entity's scale: 1 for an entity of a tile")] private float size = 1;

    private EntityStats stats;
    // The auras shown, by their prefab
    private readonly Dictionary<GameObject, GameObject> shown = new();
    private readonly HashSet<GameObject> wanted = new();

    private void Awake() => stats = GetComponent<EntityStats>();

    private void OnEnable()
    {
        stats.StatsChanged += Refresh;
        stats.Died += Clear;
        Refresh();
    }

    private void OnDisable()
    {
        stats.StatsChanged -= Refresh;
        stats.Died -= Clear;
        // Turned off (the Classic) or the room left: at once
        foreach (GameObject aura in shown.Values)
            if (aura != null) Destroy(aura);
        shown.Clear();
    }

    // The auras keep their heading while the entity turns: a turn on the spot would spin them at once
    private void LateUpdate()
    {
        foreach (GameObject aura in shown.Values)
            if (aura != null) aura.transform.rotation = Quaternion.identity;
    }

    private void Refresh()
    {
        wanted.Clear();
        if (!stats.IsDead)
        {
            foreach (StatusEffect status in stats.StatusEffects)
                if (status.Data.aura != null) wanted.Add(status.Data.aura);
            if (stats.Armor > 0 && armorAura != null) wanted.Add(armorAura);
        }
        foreach (GameObject prefab in wanted)
            if (!shown.ContainsKey(prefab)) shown[prefab] = Show(prefab);
        var ended = new List<GameObject>();
        foreach (GameObject prefab in shown.Keys)
            if (!wanted.Contains(prefab)) ended.Add(prefab);
        foreach (GameObject prefab in ended)
        {
            FadeOut(shown[prefab]);
            shown.Remove(prefab);
        }
    }

    // At the entity's feet, of the same size on every entity (the models' roots are scaled)
    private GameObject Show(GameObject prefab)
    {
        GameObject aura = Instantiate(prefab, transform, false);
        Vector3 scale = transform.lossyScale;
        aura.transform.localScale = new Vector3(size / Mathf.Max(scale.x, 0.001f), size / Mathf.Max(scale.y, 0.001f), size / Mathf.Max(scale.z, 0.001f));
        return aura;
    }

    private void Clear()
    {
        foreach (GameObject aura in shown.Values) FadeOut(aura);
        shown.Clear();
    }

    // Stops emitting; destroyed once its last particles are gone
    private static void FadeOut(GameObject aura)
    {
        if (aura == null) return;
        float lifetime = 0;
        foreach (ParticleSystem system in aura.GetComponentsInChildren<ParticleSystem>())
        {
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            lifetime = Mathf.Max(lifetime, system.main.startLifetime.constantMax);
        }
        Destroy(aura, lifetime);
    }
}
