using System.Collections;
using UnityEngine;

/// <summary>
/// A VFX an ability shoots from its caster to the targeted tile: its arrival is the ability's impact, later the farther the target
/// </summary>
[System.Serializable]
public class ProjectileInfo
{
    [SerializeField, Tooltip("Flies from the origin to the target, none if empty. Its particles simulate in local space to follow it (world space trails stay behind) and outlive the flight")]
    private GameObject prefab;
    [SerializeField, Tooltip("Where it starts: a marker of the player's body, or the caster's tile (an enemy has no markers)")]
    private VFXInfo.Target origin = VFXInfo.Target.GUN;
    [SerializeField, Tooltip("Added to the origin's position, in world space: the height of an enemy's shot from its tile")]
    private Vector3 offset;
    [SerializeField, Min(0.1f), Tooltip("Units per second, a tile being 1 unit")]
    private float speed = 30;

    //A shot comes in this much above the middle of the body, where the hit VFX plays
    private const float ChestAboveHit = 0.15f;

    public GameObject Prefab => prefab;

    /// <summary>
    /// Flies the projectile from the caster to the body of the entity on the targeted tile, or to the tile's center at its
    /// starting height, and ends at its arrival. The attack releases it with its other VFX
    /// </summary>
    public IEnumerator Fly(AttackAnimationAction action, TacticsMove source, Tile targetTile)
    {
        Vector3 start = VFXInfo.Origin(origin, source, targetTile).position + offset;
        Vector3 path = Arrival(start, Body(targetTile), targetTile) - start;
        float distance = path.magnitude;
        //Its local -Z faces the target, as the VFX of VFXInfo
        Quaternion rotation = distance > 0 ? Quaternion.LookRotation(-path) : source.transform.rotation;
        GameObject projectile = VFXPool.Get(prefab, start, rotation);
        action.AddVFX(projectile);

        float travelled = 0;
        while (travelled < distance)
        {
            yield return null;
            travelled = Mathf.Min(distance, travelled + speed * Time.deltaTime);
            projectile.transform.position = start + path * (travelled / distance);
        }
        Land(projectile);
    }

    // It has hit: its head goes at once, its trail and what it left along its flight fade. The instance itself goes with the attack's VFX
    private static void Land(GameObject projectile)
    {
        var particles = new ParticleSystem.Particle[16];
        foreach (ParticleSystem system in projectile.GetComponentsInChildren<ParticleSystem>())
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (system.main.simulationSpace == ParticleSystemSimulationSpace.World) continue;
            ParticleSystem.TrailModule trails = system.trails;
            if (trails.enabled) trails.dieWithParticles = false;
            int count = system.GetParticles(particles);
            for (int i = 0; i < count; i++) particles[i].remainingLifetime = 0.01f;
            system.SetParticles(particles, count);
        }
    }

    /// <summary>
    /// The point of the target's body nearest to the start, or the tile's center at the start's height when nobody stands on it
    /// </summary>
    public static Vector3 Arrival(Vector3 start, Bounds? body, Tile targetTile)
    {
        if (body is Bounds found) return found.ClosestPoint(start);
        Vector3 center = targetTile.transform.position;
        center.y = start.y;
        return center;
    }

    /// <summary>
    /// The bounds of the body of the entity standing on the tile: what a shot at the tile hits (<see cref="WeaponHold"/> aims at it).
    /// Its solid colliders, raised to its chest: those of the beasts only cover their legs
    /// </summary>
    public static Bounds? Body(Tile targetTile)
    {
        TacticsMove entity = targetTile.GetEntity();
        if (entity == null) return null;

        Bounds? body = null;
        foreach (Collider collider in entity.GetComponentsInChildren<Collider>())
        {
            if (!collider.enabled || collider.isTrigger) continue;
            if (body is Bounds bounds)
            {
                bounds.Encapsulate(collider.bounds);
                body = bounds;
            }
            else body = collider.bounds;
        }
        if (body is Bounds colliders && entity.TryGetComponent(out EntityFeedback feedback))
        {
            colliders.Encapsulate(entity.transform.position + Vector3.up * (feedback.HitHeight + ChestAboveHit));
            body = colliders;
        }
        return body;
    }
}
