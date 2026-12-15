using System.Collections;
using UnityEngine;

[System.Serializable]
public class VFXInfo
{
    public enum Target { GUN, SWORD, LEFTHAND, RIGHTHAND, SOURCETILE, TARGETTILE, BACK }

    [SerializeField] private GameObject prefab;
    [SerializeField] private Target target;
    [SerializeField] private float delay;
    [SerializeField] private Vector3 offset;
    [SerializeField] private float rotationOffset;
    [SerializeField, Tooltip("Where and when it plays in the edition that times the attacks (Anniversary)")] private VFXPlacement placement;

    public GameObject Prefab => prefab;

    public void Play(AttackAnimationAction action, GameObject source, Tile targetTile) {
        if (prefab == null) return;
        TacticsMove entity = source.GetComponent<TacticsMove>();
        //On the manager, which outlives the caster: a caster dying during the delay still gets its VFX on the tiles
        ActionManager.Run(PlayDelayed(action, entity, entity.CurrentTile, targetTile));
	}

    private IEnumerator PlayDelayed(AttackAnimationAction action, TacticsMove source, Tile castTile, Tile targetTile) {
        bool placed = placement is { enabled: true } && Edition.Profile.attackTiming;
        //The delay is set on the clip: the attack's timing moves it with the pose
        float time = action.Clock.EventTime(placed ? placement.delay : delay);
        if (time > 0) yield return new WaitForSeconds(time);

        //A destroyed caster compares equal to null: its body's markers are gone, its tile is where it cast from
        bool alive = source != null;
        //The edition's prefab may start from elsewhere than the ability says (VFXAnchor)
        VFXAnchor anchor = null;
        bool anchored = !placed && GameAssets.Instance.classicSkin.Resolve(prefab).TryGetComponent(out anchor);
        Target target = placed ? placement.target : anchored ? anchor.target : this.target;
        Vector3 offset = placed ? placement.offset : anchored ? anchor.offset : this.offset;
        if (!alive && target != Target.SOURCETILE && target != Target.TARGETTILE) yield break;
        Tile sourceTile = alive ? source.CurrentTile : castTile;
        //Faces the target, or the source's facing on its own tile
        Vector3 VFXRotation = sourceTile != targetTile
            ? Vector3.up * ((Facing.Yaw(targetTile.transform.position, sourceTile.transform.position) + rotationOffset) % 360)
            : (alive ? source.transform.rotation.eulerAngles : Vector3.zero) + Vector3.up * rotationOffset;

        Transform origin = alive ? Origin(target, source, targetTile) : target == Target.TARGETTILE ? targetTile.transform : castTile.transform;
        bool detached = placed && placement.detached;
        //A placement on a tile or in the world is set along the facing, whatever the side the attack comes from and the tile's own rotation
        bool faced = detached || placed && (target is Target.SOURCETILE or Target.TARGETTILE);
        Vector3 position = origin.position + Quaternion.Euler(VFXRotation - Vector3.up * rotationOffset) * offset;
        GameObject vfx = detached ? VFXPool.Get(prefab, position, Quaternion.Euler(VFXRotation)) : VFXPool.Get(prefab, origin);
        action.AddVFX(vfx);
        if (!vfx.TryGetComponent(out ConstantRotation constantRotation)) constantRotation = vfx.AddComponent<ConstantRotation>();
        constantRotation.SetRotation(VFXRotation);
        if (faced) vfx.transform.position = position;
        else vfx.transform.localPosition = offset;
    }

    /// <summary>
    /// The transform a VFX starts from: a marker of the player's body, or a tile
    /// </summary>
    public static Transform Origin(Target target, TacticsMove source, Tile targetTile) => target switch
    {
        Target.SOURCETILE => source.CurrentTile.transform,
        Target.TARGETTILE => targetTile.transform,
        //Only the player's body has markers: an enemy's VFX starts from its tile
        _ => source.TryGetComponent(out PlayerAttack player) ? player.Anchor(target) : source.CurrentTile.transform,
    };
}
