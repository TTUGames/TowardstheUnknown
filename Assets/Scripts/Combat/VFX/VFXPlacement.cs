using System;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Where and when a VFX of an ability plays in the edition that times the attacks (<c>attackTiming</c> of its profile, the Anniversary), in place of
/// the target, offset and delay of its <see cref="VFXInfo"/>, which stay the Classic's. On the ability rather than on the prefab
/// (<see cref="VFXAnchor"/>): a player's attack and an enemy's pattern share a prefab, not a body nor a clip
/// </summary>
[Serializable]
public class VFXPlacement
{
    public bool enabled;
    [ShowIf("enabled")] public VFXInfo.Target target = VFXInfo.Target.TARGETTILE;
    [ShowIf("enabled"), Tooltip("From the marker or the tile, in meters; a tile's origin is 0.5 m under its surface. From a tile, or detached, along the facing: z away from the target")]
    public Vector3 offset = new Vector3(0, 0.5f, 0);
    [ShowIf("enabled"), Min(0), SuffixLabel("s"), Tooltip("When it starts, in seconds of the clip at the ability's speed, as the VFX's delay")]
    public float delay;
    [ShowIf("enabled"), Tooltip("Stays in the world where it starts, at its own scale: a muzzle flash doesn't follow the gun's recoil nor take the weapon's scale")]
    public bool detached;
}
