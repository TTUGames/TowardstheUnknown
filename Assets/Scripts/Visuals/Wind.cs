using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Laconiq.Settings;

/// <summary>
/// The wind of the vegetation (Nature Lit, and Snow Lit with its wind on; see Rendering/Wind.hlsl): a breeze blowing the way the
/// snowfall drifts and, now and then, a gust whose front crosses the room, bending the plants as it passes, carrying its
/// effect (streaks and lifted snow) and pushing the snowflakes through its WindZone. Also passes to the shaders the entities of the room, which bend the grass and
/// the small plants around their feet, and the waves sent by the heavy hits (weighed by <see cref="ImpactFeedback"/>).
/// <see cref="At"/> gives the same push to what the code moves (the player's coat, <see cref="GarmentSprings"/>).
/// Each place blows its own way (<see cref="Room.place"/>): the cliffs windier with more frequent gusts, the cave calmer,
/// Drareg's garden almost still. With the ReducedMotion setting, the gusts still bend the plants but carry no streaks
/// </summary>
public class Wind : MonoBehaviour
{
    private static readonly int DirectionId = Shader.PropertyToID("_WindDirection");
    private static readonly int GustId = Shader.PropertyToID("_WindGust");
    private static readonly int FlutterId = Shader.PropertyToID("_WindFlutterParams");
    private static readonly int PushersId = Shader.PropertyToID("_WindPushers");
    private static readonly int PusherCountId = Shader.PropertyToID("_WindPusherCount");
    // Keep in step with the arrays of Wind.hlsl
    private const int MaxPushers = 16;

    [BoxGroup("Breeze"), SerializeField, Tooltip("The way the wind blows, in degrees around the up axis from +X (the snowfall drifts toward +X)")] private float heading = -10;
    [BoxGroup("Breeze"), SerializeField, Range(0, 2), Tooltip("Scales every plant's bend and flutter: 0 is still")] private float strength = 1;
    [BoxGroup("Breeze"), SerializeField, Tooltip("The speed of the slow sway, in radians per second")] private float swaySpeed = 1.3f;
    [BoxGroup("Breeze"), SerializeField, Tooltip("The speed of the tips' flutter, in radians per second")] private float flutterSpeed = 9;

    [BoxGroup("Gusts"), SerializeField, Min(0), Tooltip("How much a gust adds to the lean: the breeze alone leans the plants by 0.3 of their bend")] private float gustStrength = 1.8f;
    [BoxGroup("Gusts"), SerializeField, MinMaxSlider(1, 40, true), SuffixLabel("s"), Tooltip("Between the end of a gust and the next")] private Vector2 gustInterval = new Vector2(11, 27);
    [BoxGroup("Gusts"), SerializeField, MinMaxSlider(0.2f, 2, true), Tooltip("Each gust is this much stronger or weaker, at random")] private Vector2 gustVariation = new Vector2(0.6f, 1.25f);
    [BoxGroup("Gusts"), SerializeField, Min(0.1f), SuffixLabel("m/s"), Tooltip("The speed of the front across the room")] private float gustSpeed = 6;
    [BoxGroup("Gusts"), SerializeField, Min(0.5f), SuffixLabel("m"), Tooltip("The width of the front")] private float gustWidth = 6;
    [BoxGroup("Gusts"), SerializeField, Tooltip("Carried by the front: its particles show the gust; a WindZone on it pushes the snowflakes")] private ParticleSystem gustEffectPrefab;
    [BoxGroup("Gusts"), SerializeField, Min(0), Tooltip("The WindZone's main strength at the heart of a gust")] private float gustWindZone = 1.2f;

    [BoxGroup("Places"), SerializeField, Min(0), Tooltip("Scales the breeze and the gusts at the bottom of the rift")] private float caveStrength = 0.8f;
    [BoxGroup("Places"), SerializeField, Min(0), Tooltip("Over the void")] private float cliffStrength = 1.35f;
    [BoxGroup("Places"), SerializeField, Min(0), Tooltip("Drareg's garden: the antechamber and the boss room")] private float gardenStrength = 0.35f;
    [BoxGroup("Places"), SerializeField, Min(0.1f), Tooltip("Scales the time between two gusts at the bottom of the rift")] private float caveGustInterval = 1.3f;
    [BoxGroup("Places"), SerializeField, Min(0.1f)] private float cliffGustInterval = 0.6f;
    [BoxGroup("Places"), SerializeField, Min(0.1f)] private float gardenGustInterval = 3f;
    [BoxGroup("Places"), SerializeField, Min(0.01f), SuffixLabel("s"), Tooltip("Time the wind takes to settle to a new place's")] private float placeBlend = 2f;

    [BoxGroup("Entities"), SerializeField, Min(0), SuffixLabel("m"), Tooltip("The radius around an entity's feet in which the plants bend away")] private float entityRadius = 0.7f;

    [BoxGroup("Hit waves"), SerializeField, Range(0, 1), Tooltip("A hit at least this heavy (ImpactFeedback's hit weight, 0 to 1) sends a wave")] private float waveMinWeight = 0.2f;
    [BoxGroup("Hit waves"), SerializeField, Min(0), Tooltip("Of the lightest wave, times the plant's bend (or push)")] private float lightWave = 1.5f;
    [BoxGroup("Hit waves"), SerializeField, Min(0), Tooltip("Of the heaviest wave, and of a kill's")] private float heavyWave = 4;
    [BoxGroup("Hit waves"), SerializeField, Min(0.1f), SuffixLabel("m/s")] private float waveSpeed = 7;
    [BoxGroup("Hit waves"), SerializeField, Min(0.1f), SuffixLabel("s")] private float waveDuration = 1.2f;
    [BoxGroup("Hit waves"), SerializeField, Min(0.1f), SuffixLabel("m"), Tooltip("The width of the ring")] private float waveWidth = 1.2f;

    // The breeze (its direction times its strength) and the gust as passed to the shaders, for At; zero without a Wind
    private static Vector3 breeze;
    private static Vector4 gust = new(0, -100000, 1, 0);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        breeze = Vector3.zero;
        gust = new Vector4(0, -100000, 1, 0);
    }

    /// <summary>
    /// The wind's push at a point, across the ground, as the plants lean there (Wind.hlsl): the breeze, much stronger while a
    /// gust front passes, with the slow sway. Zero while no Wind blows (the Classic edition turns it off)
    /// </summary>
    public static Vector3 At(Vector3 position)
    {
        float strength = breeze.magnitude;
        if (strength <= 0) return Vector3.zero;
        Vector3 direction = breeze / strength;
        float along = position.x * direction.x + position.z * direction.z - gust.y;
        float front = Mathf.Exp(-along * along / Mathf.Max(gust.z * gust.z, 0.01f));
        // The shaders' clock
        float time = Time.timeSinceLevelLoad;
        float sway = Mathf.Sin(time * gust.w) * 0.6f + Mathf.Sin(time * gust.w * 2.3f) * 0.25f;
        return direction * (strength * (0.3f + front * gust.x + sway * 0.35f));
    }

    private readonly Vector4[] pushers = new Vector4[MaxPushers];
    // WIND_MAX_WAVES in Wind.hlsl
    private readonly ShaderRingBuffer waves = new(4, "_WindWaveCount", "_WindWaves", "_WindWaveParams");
    // The room's extent along the wind, where the gust fronts start and end
    private Vector3 roomCenter;
    private float roomHalfLength = 10;
    private float gustFront = float.MaxValue;
    private float nextGust;
    private bool gustBlowing;
    private float gustScale = 1;
    private ParticleSystem gustEffect;
    private WindZone gustZone;
    // The place's scale of the wind, eased towards its target, and of the time between two gusts
    private float placeStrength = 1, placeTarget = 1, placeInterval = 1;

    private Vector3 Direction
    {
        get
        {
            float angle = heading * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }
    }

    private void Start()
    {
        nextGust = Time.time + Random.Range(gustInterval.x, gustInterval.y) * 0.5f;
        if (gustEffectPrefab == null) return;
        gustEffect = Instantiate(gustEffectPrefab, transform);
        gustEffect.gameObject.SetActive(enabled);
        gustZone = gustEffect.GetComponent<WindZone>();
        if (gustZone != null) gustZone.windMain = 0;
    }

    private void OnEnable()
    {
        if (gustEffect != null) gustEffect.gameObject.SetActive(true);
        GameEvents.RoomEntered += OnRoomEntered;
        ImpactFeedback.HitWeighed += OnHitWeighed;
        GameEvents.EntityDied += OnEntityDied;
        waves.Clear();
        // Turned back on in a room (the Classic turns it off): its place and its middle
        if (GameScene.CurrentRoom != null) OnRoomEntered(GameScene.CurrentRoom, false);
    }

    private void OnDisable()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        ImpactFeedback.HitWeighed -= OnHitWeighed;
        GameEvents.EntityDied -= OnEntityDied;
        Shader.SetGlobalVector(DirectionId, Vector4.zero);
        Shader.SetGlobalInt(PusherCountId, 0);
        breeze = Vector3.zero;
        waves.Clear();
        // Turned off (the Classic edition): its gusts stop blowing
        if (gustEffect != null) gustEffect.gameObject.SetActive(false);
    }

    private void OnRoomEntered(Room room, bool firstVisit)
    {
        if (room.Tiles.Length == 0) return;
        Bounds bounds = room.TileBounds;
        roomCenter = bounds.center;
        // Wide of the board: the front starts and ends out of the view
        roomHalfLength = Mathf.Abs(bounds.extents.x * Direction.x) + Mathf.Abs(bounds.extents.z * Direction.z) + 12;
        bool garden = room.type.IsGarden();
        placeTarget = garden ? gardenStrength : room.place == RoomPlace.CLIFF ? cliffStrength : caveStrength;
        placeInterval = garden ? gardenGustInterval : room.place == RoomPlace.CLIFF ? cliffGustInterval : caveGustInterval;
    }

    private void Update()
    {
        Vector3 direction = Direction;
        placeStrength = Mathf.MoveTowards(placeStrength, placeTarget, Time.deltaTime / placeBlend);
        float blowing = strength * placeStrength;
        Shader.SetGlobalVector(DirectionId, new Vector4(direction.x, 0, direction.z, blowing));
        breeze = direction * blowing;
        UpdateGust(direction);
        Shader.SetGlobalVector(FlutterId, new Vector4(flutterSpeed, 0, 0, 0));
        PassEntities();
    }

    // In scaled time, as the shaders' clock: a gust stops with the hit stops
    private void UpdateGust(Vector3 direction)
    {
        float start = Vector3.Dot(roomCenter, direction) - roomHalfLength;
        if (!gustBlowing && Time.time >= nextGust)
        {
            gustBlowing = true;
            gustFront = start;
            gustScale = Random.Range(gustVariation.x, gustVariation.y) * placeStrength;
            if (gustEffect != null && !ComfortSettings.ReducedMotion) gustEffect.Play(true);
        }
        if (gustBlowing)
        {
            gustFront += gustSpeed * Time.deltaTime;
            if (gustFront > start + 2 * roomHalfLength)
            {
                gustBlowing = false;
                gustFront = float.MaxValue;
                nextGust = Time.time + Random.Range(gustInterval.x, gustInterval.y) * placeInterval;
                if (gustEffect != null) gustEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
        gust = new Vector4(gustStrength * gustScale, gustBlowing ? gustFront : -100000, gustWidth, swaySpeed);
        Shader.SetGlobalVector(GustId, gust);
        if (gustEffect == null) return;
        if (gustBlowing)
        {
            // The effect rides the front, across the room, facing the wind
            Vector3 center = roomCenter + direction * (gustFront - Vector3.Dot(roomCenter, direction));
            gustEffect.transform.SetPositionAndRotation(new Vector3(center.x, roomCenter.y, center.z), Quaternion.LookRotation(direction, Vector3.up));
        }
        if (gustZone != null)
        {
            float ramp = gustBlowing ? Mathf.Clamp01(1 - Mathf.Abs(gustFront - Vector3.Dot(roomCenter, direction)) / roomHalfLength) : 0;
            gustZone.windMain = gustWindZone * gustScale * ramp;
        }
    }

    private void PassEntities()
    {
        int count = 0;
        TurnSystem turnSystem = TurnSystem.Instance;
        if (turnSystem != null)
        {
            IReadOnlyList<EntityTurn> turns = turnSystem.Turns;
            for (int i = 0; i < turns.Count; i++)
            {
                EntityTurn turn = turns[i];
                if (count == MaxPushers) break;
                if (turn == null || !turn.isActiveAndEnabled) continue;
                Vector3 feet = turn.transform.position;
                pushers[count++] = new Vector4(feet.x, feet.y, feet.z, entityRadius);
            }
        }
        Shader.SetGlobalVectorArray(PushersId, pushers);
        Shader.SetGlobalInt(PusherCountId, count);
    }

    private void OnHitWeighed(EntityStats entity, float weight)
    {
        if (weight < waveMinWeight) return;
        SendWave(entity.transform.position, Mathf.Lerp(lightWave, heavyWave, Mathf.InverseLerp(waveMinWeight, 1, weight)));
    }

    private void OnEntityDied(EntityStats entity) => SendWave(entity.transform.position, heavyWave);

    /// <summary>
    /// Sends a ring from a point that lays the plants down as it passes, the strength in multiples of their bend.
    /// The shaders' clock is the time since the scene loaded, scaled: the ring stops during a hit stop, as the wind does
    /// </summary>
    private void SendWave(Vector3 center, float waveStrength)
    {
        waves.Add(new Vector4(center.x, center.y, center.z, Time.timeSinceLevelLoad), new Vector4(waveStrength, waveSpeed, waveDuration, waveWidth));
        waves.Pass();
    }
}
