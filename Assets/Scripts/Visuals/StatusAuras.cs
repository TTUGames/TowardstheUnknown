using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows on the entity's model what its stats hold beyond its health: the aura of each status it has
/// (<see cref="StatusEffectData.aura"/>) and the armor while it has some, which
/// <see cref="ArmorBreakFeedback"/> then shatters (plates of glass turning around the body). Follows <see cref="EntityStats.StatsChanged"/>: an aura plays
/// once when its status or the armor comes, without an idle; one still playing when it ends goes at once. The Anniversary's: turned off by an <see cref="EditionOnly"/> in the Classic,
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
    private int lastArmor;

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
        foreach (KeyValuePair<GameObject, GameObject> aura in shown)
            if (aura.Value != null) aura.Value.transform.rotation = aura.Key.transform.rotation;
    }

    // A status that comes plays its aura, and so does armor gained; the statuses it had are kept to tell the new ones
    private void Refresh()
    {
        wanted.Clear();
        if (!stats.IsDead)
            foreach (StatusEffect status in stats.StatusEffects)
                if (status.Data.aura != null) wanted.Add(status.Data.aura);
        foreach (GameObject prefab in wanted)
            if (!shown.ContainsKey(prefab)) shown[prefab] = Show(prefab);
        var ended = new List<GameObject>();
        foreach (GameObject prefab in shown.Keys)
            if (prefab != armorAura && !wanted.Contains(prefab)) ended.Add(prefab);
        foreach (GameObject prefab in ended)
        {
            FadeOut(shown[prefab]);
            shown.Remove(prefab);
        }

        if (armorAura == null) return;
        int armor = stats.IsDead ? 0 : stats.Armor;
        if (armor > lastArmor)
        {
            if (shown.TryGetValue(armorAura, out GameObject playing) && playing != null) Destroy(playing);
            shown[armorAura] = Show(armorAura);
        }
        else if (armor <= 0 && shown.Remove(armorAura, out GameObject broken)) FadeOut(broken);
        lastArmor = armor;
    }

    // At the entity's feet, of the same size on every entity (the models' roots are scaled)
    private GameObject Show(GameObject prefab)
    {
        GameObject aura = Instantiate(prefab, transform, false);
        Vector3 scale = transform.lossyScale;
        aura.transform.localScale = new Vector3(size / Mathf.Max(scale.x, 0.001f), size / Mathf.Max(scale.y, 0.001f), size / Mathf.Max(scale.z, 0.001f));
        // An aura played once (no looping system) goes when its last particles do; the status keeps its entry until it ends
        float life = 0;
        foreach (ParticleSystem system in aura.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = system.main;
            if (main.loop) return aura;
            life = Mathf.Max(life, main.duration + main.startLifetime.constantMax);
        }
        Destroy(aura, life);
        return aura;
    }

    private void Clear()
    {
        foreach (GameObject aura in shown.Values) FadeOut(aura);
        shown.Clear();
    }

    // Its particles live on for at most this long once it ends: an armor broken must not keep its plates
    private const float Linger = 0.35f;

    // Stops emitting; its particles go within Linger, then it is destroyed
    private static void FadeOut(GameObject aura)
    {
        if (aura == null) return;
        float lifetime = 0;
        var particles = new ParticleSystem.Particle[64];
        foreach (ParticleSystem system in aura.GetComponentsInChildren<ParticleSystem>())
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            int count = system.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                // Each one jumps to the end of its life, where it fades
                float left = Mathf.Min(particles[i].remainingLifetime, Linger);
                particles[i].remainingLifetime = left;
                lifetime = Mathf.Max(lifetime, left);
            }
            system.SetParticles(particles, count);
        }
        Destroy(aura, lifetime);
    }
}
