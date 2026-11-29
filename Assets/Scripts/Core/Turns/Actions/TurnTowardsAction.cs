using UnityEngine;

/// <summary>
/// Turns an entity, level, towards a point at a speed in degrees per second, until it faces it
/// </summary>
public class TurnTowardsAction : GameAction
{
    private readonly Transform turned;
    private readonly Vector3 point;
    private readonly float speed;

    public TurnTowardsAction(Transform turned, Vector3 point, float speed)
    {
        this.turned = turned;
        this.point = point;
        this.speed = speed;
    }

    public override void Apply()
    {
        // Done once it faces the point, or with nothing to face: the entity is gone, or stands on the point
        isDone = turned == null || Facing.TurnTowards(turned, point - turned.position, speed * Time.deltaTime, 1e-4f) < 0.5f;
    }
}
