using UnityEngine;

/// <summary>
/// Facing on the board: the yaw from a point to another, and a level turn towards a direction
/// </summary>
public static class Facing
{
    /// <summary>
    /// The yaw, in degrees around the world's up, of what stands at <paramref name="from"/> and faces <paramref name="to"/>
    /// </summary>
    public static float Yaw(Vector3 from, Vector3 to) => -Vector3.SignedAngle(to - from, Vector3.forward, Vector3.up);

    /// <summary>
    /// Turns the transform, level, towards the direction by at most <paramref name="degrees"/>. Returns the degrees left
    /// to face it: 0 when the flattened direction is shorter than the minimum, which leaves nothing to face
    /// </summary>
    public static float TurnTowards(Transform turned, Vector3 direction, float degrees, float minSqrLength = 1e-6f)
    {
        direction.y = 0;
        if (direction.sqrMagnitude < minSqrLength) return 0;
        Quaternion facing = Quaternion.LookRotation(direction);
        turned.rotation = Quaternion.RotateTowards(turned.rotation, facing, degrees);
        return Quaternion.Angle(turned.rotation, facing);
    }
}
