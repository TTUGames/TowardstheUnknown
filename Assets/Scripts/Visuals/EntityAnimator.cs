using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Drives an entity's animator, an override of <c>Entity.controller</c> giving its locomotion, hit and death clips.
/// Its four layers play over each other: the locomotion, the attacks, the attacks again on the upper body only (<c>UpperBody.mask</c>),
/// then the reactions to hits and death. An attack plays the same slot in both attack layers: the whole body one at the weight of its
/// legs, the upper body one at full weight, so that a humanoid's legs blend between the stance and the attack while its upper body plays it.
/// The attack and reaction layers weigh nothing while they play nothing (an empty state would override a humanoid's pose): their weight blends in and out.
/// The attacks bring their own clips, played in two alternating slots so that an attack blends into the next one, even the same.
/// The layers, states and parameters named here are the contract of <c>Entity.controller</c>.
/// Every clip goes through the <see cref="EditionSkin"/>: an Anniversary clip paired with the original's plays the original in the Classic.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EntityAnimator : MonoBehaviour
{
    private const int ActionLayer = 1;
    private const int UpperActionLayer = 2;
    private const int ReactionLayer = 3;
    private const int LayerCount = 4;
    private static readonly int Idle = Animator.StringToHash("Idle");
    private static readonly int Walking = Animator.StringToHash("Walking");
    private static readonly int Running = Animator.StringToHash("Running");
    private static readonly int WalkSpeed = Animator.StringToHash("WalkSpeed");
    private static readonly int RunSpeed = Animator.StringToHash("RunSpeed");
    private static readonly int[] AttackStates = { Animator.StringToHash("AttackA"), Animator.StringToHash("AttackB") };
    // The normalized time of the attack states (Motion Time), set at each frame by the attack's clock
    private static readonly int[] AttackTimes = { Animator.StringToHash("AttackTimeA"), Animator.StringToHash("AttackTimeB") };
    private static readonly int HitNone = Animator.StringToHash("HitNone");
    private static readonly int HitSmall = Animator.StringToHash("HitSmall");
    private static readonly int HitRegular = Animator.StringToHash("HitRegular");
    private static readonly int HitCritical = Animator.StringToHash("HitCritical");
    private static readonly int Death = Animator.StringToHash("Death");

    [SerializeField, Required, Tooltip("The placeholder clips of the AttackA and AttackB states of Entity.controller, replaced by each attack's clips")]
    private AnimationClip[] attackSlots = new AnimationClip[2];
    [SerializeField, Tooltip("The placeholder clip of Entity.controller's Death state, replaced by a variant of the entity's death (EntityData.deathVariants)")]
    private AnimationClip deathSlot;
    [SerializeField, Tooltip("The placeholder clips of Entity.controller's HitNone, HitSmall, HitRegular and HitCritical states, replaced by the hit from the blow's side (EntityData.directionalHits)")]
    private AnimationClip[] hitSlots = new AnimationClip[4];

    [BoxGroup("Locomotion"), SerializeField, MinValue(0.05f), Tooltip("Speed of the walk clip")] private float walkSpeed = 1;
    [BoxGroup("Locomotion"), SerializeField, MinValue(0.05f), Tooltip("Speed of the run clip")] private float runSpeed = 1;

    [BoxGroup("Attacks"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend from the locomotion into an attack")] private float attackFade = 0.12f;
    [BoxGroup("Attacks"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend from an attack into the next one, when they are chained")] private float chainedAttackFade = 0.05f;
    [BoxGroup("Attacks"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend from an attack into its follow-up clip, ending with the first clip")] private float followUpFade = 0.25f;
    [BoxGroup("Attacks"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend back to the locomotion, ending with the attack's clip")] private float attackFadeOut = 0.25f;

    [BoxGroup("Reactions"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend into a hit")] private float hitFade = 0.08f;
    [BoxGroup("Reactions"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend back from a hit, ending with its clip")] private float hitFadeOut = 0.25f;

    // The edition's blends, when its profile sets them (the original cut into the attacks and blended into the hits in 0.25 s)
    private float AttackFade => Edition.Profile.attackBlendIn >= 0 ? Edition.Profile.attackBlendIn : attackFade;
    private float HitFade => Edition.Profile.hitBlendIn >= 0 ? Edition.Profile.hitBlendIn : hitFade;
    [BoxGroup("Reactions"), SerializeField, MinValue(0), SuffixLabel("s"), Tooltip("Blend into the death")] private float deathFade = 0.25f;
    [BoxGroup("Reactions"), SerializeField, Range(0, 1), Tooltip("From this hit weight (ImpactFeedback.HitWeight), the hit plays the regular clip rather than the small one")] private float regularHitWeight = 0.6f;
    [BoxGroup("Reactions"), SerializeField, Range(0, 1), Tooltip("From this hit weight, a heavy hit, the hit plays the critical clip")] private float criticalHitWeight = 1f;
    [BoxGroup("Reactions"), SerializeField, Range(0, 1), Tooltip("With the edition's weightedHits, an entity whose hits share one clip plays it at this weight on the lightest hit taking health, up to 1 on a heavy one")] private float lightHitLayerWeight = 0.45f;
    [BoxGroup("Reactions"), SerializeField, Range(0, 1), Tooltip("The same, for a blow the armor takes whole")] private float blockedHitLayerWeight = 0.25f;

    private Animator animator;
    private AnimatorOverrideController overrides;
    // The entity's clips over those of Entity.controller, as its override gives them: the Anniversary's, the edition resolves them
    private readonly List<KeyValuePair<AnimationClip, AnimationClip>> entityClips = new();
    // The slot of the last attack, the next one takes the other
    private int slot;
    private Coroutine attack;
    // The attack's action ended: the rest of its clip is its recovery
    private bool recovering;
    // Weight of the whole body attack layer while an attack plays: how much its legs follow the clip
    private float legsWeight = 1;
    private Coroutine reaction;
    private bool dead;
    private readonly Coroutine[] weightFades = new Coroutine[LayerCount];

    // The entity the model belongs to, above it
    private EntityStats stats;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        stats = GetComponentInParent<EntityStats>();
        if (attackSlots.Length != 2 || attackSlots[0] == null || attackSlots[1] == null)
            Debug.LogError($"{name}: the attack slots of its EntityAnimator are not set, its attacks will not play", this);
        //An instance per entity, whose attacks replace the clips of the slots. It wraps the base controller without the entity's overrides: copy them
        var entityOverrides = animator.runtimeAnimatorController as AnimatorOverrideController;
        overrides = new AnimatorOverrideController(animator.runtimeAnimatorController);
        (entityOverrides != null ? entityOverrides : overrides).GetOverrides(entityClips);
        animator.runtimeAnimatorController = overrides;
        ApplyClips();
        ApplySpeeds();
        // Entities spawned together don't breathe in step (EditionProfile.idleOffset)
        if (Edition.Profile.idleOffset) animator.Play(Idle, 0, Random.value);
    }

    // The clips and the walk clip's speed follow the edition
    private void OnEnable() => Edition.Changed += OnEditionChanged;

    private void OnDisable() => Edition.Changed -= OnEditionChanged;

    private void OnEditionChanged(GameEdition edition)
    {
        if (animator == null) return;
        ApplyClips();
        ApplySpeeds();
    }

    /// <summary>
    /// Gives the states the edition's clips: the entity's, or the base controller's where it overrides none
    /// </summary>
    private void ApplyClips()
    {
        EditionSkin skin = GameAssets.Instance.classicSkin;
        var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(entityClips.Count);
        foreach (KeyValuePair<AnimationClip, AnimationClip> pair in entityClips)
        {
            // The attack slots hold the attack playing
            if (System.Array.IndexOf(attackSlots, pair.Key) >= 0) continue;
            //A state can't play nothing: a clip without a Classic one gives back the base controller's
            AnimationClip clip = skin.Current(pair.Value != null ? pair.Value : pair.Key);
            clips.Add(new KeyValuePair<AnimationClip, AnimationClip>(pair.Key, clip == pair.Key ? null : clip));
        }
        overrides.ApplyOverrides(clips);
        //The hit slots are back to the entity's clips: read them again at the next hit
        ownHits = null;
    }

    private void ApplySpeeds()
    {
        float walk = walkSpeed, run = runSpeed;
        if (Edition.Profile.calibratedStrides && stats != null && stats.Data != null)
        {
            if (stats.Data.strideWalkSpeed > 0) walk = stats.Data.strideWalkSpeed;
            if (stats.Data.strideRunSpeed > 0) run = stats.Data.strideRunSpeed;
        }
        animator.SetFloat(WalkSpeed, walk * Edition.Profile.walkClipSpeed * pace);
        animator.SetFloat(RunSpeed, run * pace);
    }

    // The walk's and the run's clips slowed with the move's speed, as it starts and stops (TacticsMove's ramp)
    private float pace = 1;

    /// <summary>
    /// Plays the walk and run clips at this share of their speed, so that the steps follow a move speeding up or slowing
    /// down; 1 for their own speed
    /// </summary>
    public void SetLocomotionPace(float share)
    {
        if (Mathf.Approximately(share, pace)) return;
        pace = share;
        ApplySpeeds();
    }

    /// <summary>
    /// Changes the model's avatar, keeping the parameters the rebind resets
    /// </summary>
    public void SetAvatar(Avatar avatar)
    {
        animator.avatar = avatar;
        ApplySpeeds();
    }

    /// <summary>
    /// Walks, runs, or stands if neither
    /// </summary>
    public void SetLocomotion(bool walking, bool running)
    {
        animator.SetBool(Walking, walking);
        animator.SetBool(Running, running);
        //What is left of an attack's clip once its action ended is its recovery, played out standing still: a move cuts it
        if ((walking || running) && recovering) StopAttack(attackFadeOut);
    }

    private void StopAttack(float fade)
    {
        if (attack == null) return;
        StopCoroutine(attack);
        attack = null;
        FadeAttackLayers(false, fade);
    }

    /// <summary>
    /// Whether an attack's clip plays, its recovery included, until it has blended out or a move cut it
    /// </summary>
    public bool IsAttacking => attack != null;

    /// <summary>
    /// Cuts the attack playing at once, blending back to the locomotion: a dash running to its target
    /// </summary>
    public void CutAttack() => StopAttack(chainedAttackFade);

    /// <summary>
    /// The attack's action is over: a move now cuts the rest of its clip
    /// </summary>
    public void EndAttack()
    {
        recovering = true;
    }

    /// <summary>
    /// Plays an attack's clip over the locomotion, then its follow-up if any, and blends back to the locomotion as the last clip ends.
    /// The clock sets the clips' time at each frame (the attack's timing), linear if none
    /// </summary>
    /// <param name="legs">How much the legs follow the clip, from the stance's (0) to the clip's (1); a generic rig, or an edition without the blend, plays the whole body</param>
    /// <param name="blendScale">Lengthens the blends in and out of the clip: a gentler gesture (an idle variation)</param>
    public void PlayAttack(AnimationClip clip, float speed = 1, AnimationClip followUp = null, AttackClock clock = null, float legs = 1, float followUpSpeed = 1, float blendScale = 1)
    {
        EditionSkin skin = GameAssets.Instance.classicSkin;
        //An attack the Classic plays without a clip has none there
        clip = skin.Current(clip);
        if (clip == null || dead) return;
        if (attack != null) StopCoroutine(attack);
        recovering = false;
        legsWeight = animator.isHuman && Edition.Profile.attackLegs ? Mathf.Clamp01(legs) : 1;
        attack = StartCoroutine(Attack(clip, Mathf.Max(0.05f, speed), skin.Current(followUp), clock ?? AttackClock.Linear, Mathf.Max(0.05f, followUpSpeed), Mathf.Max(0, blendScale)));
    }

    private IEnumerator Attack(AnimationClip clip, float speed, AnimationClip followUp, AttackClock clock, float followUpSpeed, float blendScale)
    {
        //An attack still playing or blending out is cut by the next one: a short blend keeps the chain snappy
        bool chained = animator.GetLayerWeight(ActionLayer) > 0 || animator.GetLayerWeight(UpperActionLayer) > 0;
        int first = PlayInSlot(clip, chained ? chainedAttackFade : 0);
        if (!chained) FadeAttackLayers(true, AttackFade * blendScale);
        float fadeOut = attackFadeOut * blendScale;
        //In seconds of the clips at the attack's speed, the clock's positions; the follow-up at its own speed too
        float clipEnd = clip.length / speed;
        float followUpStart = followUp != null ? Mathf.Max(0, clipEnd - followUpFade) : float.MaxValue;
        float end = followUp != null ? followUpStart + followUp.length / (speed * followUpSpeed) : clipEnd;
        float endTime = clock.TimeAt(end);
        int second = -1;
        bool fadingOut = false;
        for (float time = 0; time < endTime; time += Time.deltaTime)
        {
            float position = clock.Position(time);
            SetClipTime(first, clip, position * speed);
            if (position >= followUpStart)
            {
                if (second < 0) second = PlayInSlot(followUp, followUpFade);
                SetClipTime(second, followUp, (position - followUpStart) * speed * followUpSpeed);
            }
            if (!fadingOut && time >= endTime - fadeOut)
            {
                fadingOut = true;
                FadeAttackLayers(false, fadeOut);
            }
            yield return null;
        }
        if (!fadingOut) FadeAttackLayers(false, 0);
        attack = null;
    }

    /// <returns>The slot playing the clip</returns>
    private int PlayInSlot(AnimationClip clip, float fade)
    {
        //The other slot: the one playing blends out while this one blends in
        slot = 1 - slot;
        overrides[attackSlots[slot]] = clip;
        animator.SetFloat(AttackTimes[slot], 0);
        //The layers holding the chain at their weights, their fade goes on while this attack plays
        if (weightFades[ActionLayer] != null && fade > 0) FadeAttackLayers(true, fade);
        foreach (int layer in AttackLayers)
        {
            if (fade > 0) animator.CrossFadeInFixedTime(AttackStates[slot], fade, layer, 0);
            else animator.Play(AttackStates[slot], layer, 0);
        }
        return slot;
    }

    private static readonly int[] AttackLayers = { ActionLayer, UpperActionLayer };

    /// <summary>
    /// Blends the attack layers in (the whole body at the legs' weight, the upper body at full weight while the legs don't follow
    /// the clip fully) or out
    /// </summary>
    private void FadeAttackLayers(bool playing, float duration)
    {
        FadeLayer(ActionLayer, playing ? legsWeight : 0, duration);
        FadeLayer(UpperActionLayer, playing && legsWeight < 1 ? 1 : 0, duration);
    }

    /// <summary>
    /// Shows the slot's clip at the time, in seconds of the clip
    /// </summary>
    private void SetClipTime(int clipSlot, AnimationClip clip, float time)
    {
        animator.SetFloat(AttackTimes[clipSlot], Mathf.Clamp01(time / clip.length));
    }

    /// <summary>
    /// Plays the hit matching the health lost, none when the armor took it all, over the locomotion and the attacks
    /// </summary>
    /// <param name="toAttacker">From the entity towards whoever struck, in the world; zero without one</param>
    public void PlayHit(int healthLost, Vector3 toAttacker = default)
    {
        if (dead) return;
        float weight = ImpactFeedback.HitWeight(stats, healthLost);
        int level = healthLost <= 0 ? 0 : weight < regularHitWeight ? 1 : weight < criticalHitWeight ? 2 : 3;
        int state = level switch { 0 => HitNone, 1 => HitSmall, 2 => HitRegular, _ => HitCritical };
        DirectHit(level, toAttacker);
        //From no reaction, the weight blends in; a crossfade into the state playing would not restart it
        if (animator.GetLayerWeight(ReactionLayer) == 0 || animator.GetCurrentAnimatorStateInfo(ReactionLayer).shortNameHash == state)
            animator.Play(state, ReactionLayer, 0);
        else animator.CrossFadeInFixedTime(state, HitFade, ReactionLayer, 0);
        FadeLayer(ReactionLayer, ReactionWeight(level, weight), HitFade);
        if (reaction != null) StopCoroutine(reaction);
        reaction = StartCoroutine(EndHit());
    }

    // The override controller's own hit clips, before a side's replaced them
    private AnimationClip[] ownHits;
    // By side, whether the next hit from there plays its alternate clip (EntityData.alternateHits)
    private readonly bool[] alternateNext = new bool[4];

    /// <summary>
    /// The reaction layer's weight for a hit: whole, or with the edition's weighted hits and a single clip for every weight
    /// (the wolves, the bears, the Golem), from a start to the whole flinch with the hit's weight, a blow the armor took lighter still
    /// </summary>
    private float ReactionWeight(int level, float weight)
    {
        if (!Edition.Profile.weightedHits || !SharesHitClip()) return 1;
        return level == 0 ? blockedHitLayerWeight : Mathf.Lerp(lightHitLayerWeight, 1, weight);
    }

    // The override gives the four hit states one clip: the weights don't differ but by the layer's
    private bool? sharedHitClip;
    private bool SharesHitClip()
    {
        if (sharedHitClip.HasValue) return sharedHitClip.Value;
        AnimationClip first = null;
        bool shared = true;
        foreach (KeyValuePair<AnimationClip, AnimationClip> pair in entityClips)
        {
            if (System.Array.IndexOf(hitSlots, pair.Key) < 0) continue;
            if (first == null) first = pair.Value;
            else if (pair.Value != first) shared = false;
        }
        sharedHitClip = shared && first != null;
        return sharedHitClip.Value;
    }

    // Gives the hit state the clip of the side the blow comes from: front, back, left or right of the entity; its own clip without a side, for a blow the armor took or in an edition without them
    private void DirectHit(int level, Vector3 toAttacker)
    {
        if (hitSlots.Length != 4 || hitSlots[level] == null) return;
        if (stats == null || stats.Data == null || stats.Data.directionalHits.Length != 4) return;
        ownHits ??= System.Array.ConvertAll(hitSlots, slot => slot != null ? overrides[slot] : null);
        AnimationClip clip = null;
        if (Edition.Profile.directionalHits && level > 0 && toAttacker.sqrMagnitude > 1e-6f)
        {
            Vector3 local = stats.transform.InverseTransformDirection(toAttacker);
            int side = Mathf.Abs(local.z) >= Mathf.Abs(local.x) ? (local.z >= 0 ? 0 : 1) : (local.x < 0 ? 2 : 3);
            clip = stats.Data.directionalHits[side];
            // Every other hit from the side plays its alternate, if it has one
            AnimationClip[] alternates = stats.Data.alternateHits;
            if (alternates != null && alternates.Length == 4 && alternates[side] != null)
            {
                if (alternateNext[side]) clip = alternates[side];
                alternateNext[side] = !alternateNext[side];
            }
        }
        if (clip == null) clip = ownHits[level];
        if (overrides[hitSlots[level]] != clip) overrides[hitSlots[level]] = clip;
    }

    private IEnumerator EndHit()
    {
        //The length of the entity's hit clip is known once the animator entered its state
        yield return null;
        AnimatorStateInfo hit = animator.IsInTransition(ReactionLayer) ? animator.GetNextAnimatorStateInfo(ReactionLayer) : animator.GetCurrentAnimatorStateInfo(ReactionLayer);
        yield return new WaitForSeconds(Mathf.Max(0, hit.length - Time.deltaTime - hitFadeOut));
        FadeLayer(ReactionLayer, 0, hitFadeOut);
        reaction = null;
    }

    /// <summary>
    /// Plays the death over everything, for good
    /// </summary>
    public void PlayDeath()
    {
        DrawDeath();
        dead = true;
        StopAllCoroutines();
        attack = null;
        System.Array.Clear(weightFades, 0, LayerCount);
        if (animator.GetLayerWeight(ReactionLayer) == 0) animator.Play(Death, ReactionLayer, 0);
        else animator.CrossFadeInFixedTime(Death, deathFade, ReactionLayer, 0);
        FadeLayer(ReactionLayer, 1, deathFade);
    }

    // The override controller's own death, drawn with the variants
    private AnimationClip ownDeath;

    // One of the entity's deaths at random, its own included, so that four deaths in a room don't all look alike
    private void DrawDeath()
    {
        if (!Edition.Profile.variedDeaths || deathSlot == null || stats == null || stats.Data == null) return;
        AnimationClip[] variants = stats.Data.deathVariants;
        if (ownDeath == null) ownDeath = overrides[deathSlot];
        int pick = Random.Range(0, variants.Length + 1);
        overrides[deathSlot] = pick < variants.Length && variants[pick] != null ? variants[pick] : ownDeath;
    }

    /// <summary>
    /// Length in seconds of the death playing, at its state's speed; 0 before the animator entered it
    /// </summary>
    public float DeathLength
    {
        get
        {
            if (!dead) return 0;
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(ReactionLayer);
            if (next.shortNameHash == Death) return next.length;
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(ReactionLayer);
            return current.shortNameHash == Death ? current.length : 0;
        }
    }

    /// <summary>
    /// Blends a layer's weight to the target over the duration, in scaled time like the animator
    /// </summary>
    private void FadeLayer(int layer, float target, float duration)
    {
        if (weightFades[layer] != null) StopCoroutine(weightFades[layer]);
        weightFades[layer] = StartCoroutine(Fade(layer, target, duration));
    }

    private IEnumerator Fade(int layer, float target, float duration)
    {
        float start = animator.GetLayerWeight(layer);
        for (float time = 0; time < duration; time += Time.deltaTime)
        {
            animator.SetLayerWeight(layer, Mathf.Lerp(start, target, time / duration));
            yield return null;
        }
        animator.SetLayerWeight(layer, target);
        weightFades[layer] = null;
    }
}
