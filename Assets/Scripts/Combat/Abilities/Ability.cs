using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime instance of an <c>AbilityData</c>, holding its range and area searches
/// </summary>
public abstract class Ability
{
    protected readonly AbilityData data;
    private readonly TileSearch range;
    private readonly TileSearch area;
    // The range without its line of sight, for an attack needing one: what an obstacle hides
    private readonly TileSearch rangeInSightOrNot;

    protected Ability(AbilityData data)
    {
        this.data = data;
        range = data.range.Create();
        TileSearchConfig.Shape blind = data.range.shape switch {
            TileSearchConfig.Shape.CircleAttack => TileSearchConfig.Shape.Circle,
            TileSearchConfig.Shape.LineAttack => TileSearchConfig.Shape.Line,
            _ => data.range.shape,
        };
        if (blind != data.range.shape) rangeInSightOrNot = new TileSearchConfig(blind, data.range.min, data.range.max).Create();
        if (data.isAreaOfEffect) area = data.area.Create();
    }

    public TileSearch Range => range;

    /// <summary>
    /// The data asset the ability was made from
    /// </summary>
    public AbilityData Data => data;

    public bool IsTargetable(TacticsMove entity) => entity != null && entity.Stats.type == data.target;

    /// <summary>
    /// Adds to <paramref name="into"/> the tiles of the range from <paramref name="casterTile"/> that its line of sight can't
    /// reach: none for a range without one. Reads <see cref="Range"/> as last searched: search it from that tile first
    /// </summary>
    public void GetOutOfSightTiles(Tile casterTile, List<Tile> into)
    {
        if (rangeInSightOrNot == null) return;
        rangeInSightOrNot.SearchFrom(casterTile);
        foreach (Tile tile in rangeInSightOrNot.Tiles)
            if (!range.Contains(tile)) into.Add(tile);
    }

    /// <summary>
    /// Tells if a tile of the range is valid to be targeted
    /// </summary>
    public bool CanTarget(Tile tile) => data.isAreaOfEffect || IsTargetable(tile.GetEntity());

    /// <summary>
    /// Tells if the targeted tile is in range from the caster's tile
    /// </summary>
    public bool CanReach(Tile casterTile, Tile targetedTile)
    {
        range.SearchFrom(casterTile);
        return range.Contains(targetedTile);
    }

    private readonly List<Tile> targetsBuffer = new List<Tile>();

    /// <summary>
    /// Gets the tiles hit when targeting a tile: the area around it, or the tile itself if its entity is a valid target.
    /// The list is reused by the next call (each hovered tile while aiming): read it at once
    /// </summary>
    public List<Tile> GetTargets(Tile targetedTile)
    {
        List<Tile> targetedTiles = targetsBuffer;
        targetedTiles.Clear();
        if (targetedTile == null) return targetedTiles;
        if (data.isAreaOfEffect)
        {
            area.SearchFrom(targetedTile);
            targetedTiles.AddRange(area.Tiles);
            return targetedTiles;
        }
        if (CanTarget(targetedTile)) targetedTiles.Add(targetedTile);
        return targetedTiles;
    }

    /// <summary>
    /// The damage the ability would deal to the target, before its armor: the damage effects on the target, with the multipliers of both,
    /// counting the status effects applied before them in the list (Puddle lowers the defense, then hits)
    /// </summary>
    public (int min, int max) PreviewDamage(EntityStats caster, EntityStats target)
    {
        int min = 0, max = 0;
        float dealt = caster.DamageDealtMultiplier, received = target.DamageReceivedMultiplier;
        List<StatusEffectData> applied = null;
        foreach (CombatEffect effect in data.effects)
        {
            if (effect is StatModifierEffect modifier && modifier.status != null)
            {
                EntityStats on = modifier.on == EffectTarget.Caster ? caster : target;
                applied ??= new List<StatusEffectData>();
                // Applied twice, a status only extends: it counts once
                if (applied.Contains(modifier.status)) continue;
                applied.Add(modifier.status);
                float change = on.ModifierChangeIfApplied(modifier.status);
                if (modifier.status.stat == StatusEffectData.Stat.DamageDealt && on == caster) dealt += change;
                else if (modifier.status.stat == StatusEffectData.Stat.DamageReceived && on == target) received += change;
            }
            else if (effect is DamageEffect damage && damage.on == EffectTarget.Target)
            {
                min += EntityStats.Scale(damage.minDamage, dealt, received);
                max += EntityStats.Scale(damage.maxDamage, dealt, received);
            }
        }
        return (min, max);
    }

    /// <summary>
    /// The armor and health the caster would gain from the cast hitting <paramref name="targets"/> entities: its armor and
    /// heal effects on itself (the cast effects once, the others once per target), the heal before its missing health caps it
    /// </summary>
    public (int armor, int heal) PreviewGains(EntityStats caster, int targets)
    {
        int armor = 0, heal = 0;
        void Count(CombatEffect effect, int times)
        {
            if (effect is ArmorEffect armorEffect && armorEffect.on == EffectTarget.Caster) armor += armorEffect.armor * times;
            else if (effect is HealEffect healEffect && healEffect.on == EffectTarget.Caster) heal += healEffect.heal * times;
        }
        foreach (CombatEffect effect in data.castEffects) Count(effect, 1);
        foreach (CombatEffect effect in data.effects) Count(effect, targets);
        return (armor, heal);
    }

    /// <summary>
    /// The health the caster would lose to its own damage effects (ExplosiveSacrifice, HitBuff), with its multipliers and,
    /// unless they go through it, its armor taking them first
    /// </summary>
    public (int min, int max) PreviewSelfDamage(EntityStats caster)
    {
        int min = 0, max = 0, armor = caster.Armor;
        float multiplier = caster.DamageDealtMultiplier * caster.DamageReceivedMultiplier;
        foreach (CombatEffect effect in data.castEffects)
        {
            if (effect is not DamageEffect damage) continue;
            int low = EntityStats.Scale(damage.minDamage, multiplier), high = EntityStats.Scale(damage.maxDamage, multiplier);
            if (!damage.ignoreArmor)
            {
                low = Mathf.Max(0, low - armor);
                high = Mathf.Max(0, high - armor);
            }
            min += low;
            max += high;
        }
        return (min, max);
    }

    // The pivot under way of each caster, by a number no other pivot takes, so that an older pivot gives way to a newer cast;
    // the entry goes when it ends, or when a cast turns the caster at once
    private static readonly Dictionary<Transform, int> pivotTurns = new();
    private static int lastPivot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pivotTurns.Clear();
        lastPivot = 0;
    }

    private static bool IsLatestPivot(Transform caster, int turn) => pivotTurns.TryGetValue(caster, out int latest) && latest == turn;

    // Eases the caster's turn in and out over the seconds given, alongside the attack's start, unless a newer cast turns it
    private static System.Collections.IEnumerator Pivot(Transform caster, Quaternion facing, float seconds, int turn)
    {
        Quaternion from = caster.rotation;
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            if (caster == null)
            {
                RemoveDestroyed();
                yield break;
            }
            if (!IsLatestPivot(caster, turn)) yield break;
            caster.rotation = Quaternion.Slerp(from, facing, Mathf.SmoothStep(0, 1, time / seconds));
            yield return null;
        }
        if (caster == null) RemoveDestroyed();
        else if (IsLatestPivot(caster, turn))
        {
            caster.rotation = facing;
            pivotTurns.Remove(caster);
        }
    }

    // The casters destroyed during their pivot (an enemy dying)
    private static void RemoveDestroyed()
    {
        List<Transform> destroyed = null;
        foreach (Transform caster in pivotTurns.Keys)
            if (caster == null) (destroyed ??= new List<Transform>()).Add(caster);
        if (destroyed != null) foreach (Transform caster in destroyed) pivotTurns.Remove(caster);
    }

    /// <summary>
    /// Turns the caster towards the tile and queues the animation, VFX and sound, then applies the effects on the caster and on each target at the impact:
    /// the strike, or the arrival of the projectile
    /// </summary>
    /// <param name="chained">Whether another cast follows, which cuts the recovery after <paramref name="chainedRecovery"/> seconds</param>
    public void Cast(EntityStats caster, Tile targetedTile, System.Func<bool> chained = null, float chainedRecovery = 0)
    {
        //The targets are the ones on the tiles when cast, even if they move before the impact
        //The tiles hit, copied: GetTargets reuses its list
        List<Tile> tiles = new List<Tile>(GetTargets(targetedTile));
        List<EntityStats> targets = new List<EntityStats>();
        foreach (Tile tile in tiles)
        {
            TacticsMove target = tile.GetEntity();
            if (IsTargetable(target)) targets.Add(target.Stats);
        }

        Tile casterTile = caster.Tile;
        if (casterTile != targetedTile)
        {
            Quaternion facing = Quaternion.Euler(0, Facing.Yaw(casterTile.transform.position, targetedTile.transform.position), 0);
            //A short pivot over the start of the windup, which it doesn't delay (EditionProfile.attackPivot); the original snapped
            float pivot = Edition.Profile.attackPivot;
            //A newer cast takes the caster's turn over: the pivot under way stops
            if (pivot > 0 && Quaternion.Angle(caster.transform.rotation, facing) > 1)
            {
                int turn = ++lastPivot;
                pivotTurns[caster.transform] = turn;
                ActionManager.Run(Pivot(caster.transform, facing, pivot, turn));
            }
            else
            {
                pivotTurns.Remove(caster.transform);
                caster.transform.rotation = facing;
            }
        }

        AttackAnimationAction attack = new AttackAnimationAction(caster.gameObject, targetedTile, data, tiles);
        ActionManager.AddToBottom(attack);

        //The blows come from the caster, or from the middle of an area for a target off it: the hits' recoil, sparks and blood
        //follow (EntityStats.BlowOrigin)
        Vector3 casterPosition = caster.transform.position, areaCenter = targetedTile.transform.position;
        ActionManager.AddToBottom(() => {
            foreach (EntityStats target in targets)
                target.BlowOrigin = data.isAreaOfEffect && target.Tile != targetedTile ? areaCenter : casterPosition;
        });
        //Each effect on every target before the next: all the targets are hit together, then pushed (ShockWave)
        foreach (CombatEffect effect in data.effects)
            foreach (EntityStats target in targets) effect.Apply(caster, target);
        //Once, on the caster, after the targets: a buff it gains doesn't weigh on this cast's hits
        foreach (CombatEffect effect in data.castEffects) effect.Apply(caster, caster);
        ActionManager.AddToBottom(() => {
            foreach (EntityStats target in targets)
                if (target != null) target.BlowOrigin = null;
        });

        ActionManager.AddToBottom(new AttackRecoveryAction(attack, data.duration, chained, chainedRecovery));
    }
}

/// <summary>
/// An <c>Ability</c> exposing its data asset with its own type, read once from the base
/// </summary>
public abstract class Ability<TData> : Ability where TData : AbilityData
{
    protected Ability(TData data) : base(data) { }

    /// <summary>
    /// The data asset, with its own type
    /// </summary>
    public new TData Data => (TData)data;
}
