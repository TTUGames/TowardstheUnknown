using UnityEngine;

/// <summary>
/// Drareg's garden (the antechamber and the boss room) has no snow: there, the snowfall stops, glowing pollen floats instead
/// and the snow on the ground melts away (<c>_SnowSuppressed</c>, read by the snow of Snow Lit and Nature Lit). The snowfall
/// thins over the rooms nearing the antechamber (<see cref="PlaceGrading.RoomsToAntechamber"/>, as the grading warms) and a
/// few grains of pollen already float in the room before it. Elsewhere the snow falls again, already under way (simulated
/// ahead) rather than from an empty sky. Anniversary only: the Classic's snow falls everywhere, as the original's
/// </summary>
public class GardenWeather : MonoBehaviour
{
    private static readonly int SuppressedId = Shader.PropertyToID("_SnowSuppressed");

    [SerializeField, Tooltip("The snowfalls stopped in the garden")] private ParticleSystem[] snowfalls = System.Array.Empty<ParticleSystem>();
    [SerializeField, Tooltip("Floating in the garden instead, made under this object")] private GameObject pollenPrefab;
    [SerializeField, Min(1), Tooltip("Rooms from the antechamber over which the snowfall thins (PlaceGrading's gardenReach)")] private int thinReach = 3;
    [SerializeField, Range(0, 1), Tooltip("Share of the snowfall left in the room beside the antechamber")] private float nearestSnow = 0.35f;
    [SerializeField, Range(0, 1), Tooltip("Share of the garden's pollen floating in the room beside the antechamber")] private float nearPollen = 0.2f;
    [SerializeField, Min(0), Tooltip("Seconds of snowfall simulated when it starts again, so that it shows already falling")] private float prewarm = 6;

    private GameObject pollen;
    // The reduced particles setting's, on this object, which scales the snowfalls' emission
    private ParticleReduction reduction;
    private float pollenRate = -1;

    /// <summary>The current room is in the garden, without snow on the ground (false in the Classic, which turns this off)</summary>
    public bool Sheltered { get; private set; }

    private void Awake() => reduction = GetComponent<ParticleReduction>();

    private void OnEnable()
    {
        GameEvents.RoomEntered += OnRoomEntered;
        // Turned back on with the edition, whose EditionOnly played the snowfall again just before: stopped here in the garden
        Map map = GameScene.Map;
        if (map != null && map.CurrentRoom != null) OnRoomEntered(map.CurrentRoom, false);
    }

    private void OnDisable()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        Shader.SetGlobalFloat(SuppressedId, 0);
        Sheltered = false;
        // The Classic's snowfall falls whole
        SetSnowShare(1);
        if (pollen != null) pollen.SetActive(false);
    }

    private void OnRoomEntered(Room room, bool firstVisit)
    {
        bool garden = room.type.IsGarden();
        Sheltered = garden;
        Shader.SetGlobalFloat(SuppressedId, garden ? 1 : 0);
        int distance = garden ? 0 : PlaceGrading.RoomsToAntechamber();
        // 0 far from the garden, 1 beside it, eased as the grading
        float near = distance < 1 ? 0 : Mathf.Clamp01(1 - (float)(distance - 1) / thinReach);
        near *= near;
        SetSnowShare(Mathf.Lerp(1, nearestSnow, near));
        foreach (ParticleSystem snowfall in snowfalls)
        {
            if (snowfall == null) continue;
            if (garden) snowfall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (!snowfall.isPlaying || snowfall.particleCount == 0) Prewarm(snowfall);
        }
        bool pollenShown = garden || distance == 1;
        if (pollenShown && pollen == null && pollenPrefab != null) pollen = Instantiate(pollenPrefab, transform, false);
        if (pollen == null) return;
        pollen.SetActive(pollenShown);
        if (!pollen.TryGetComponent(out ParticleSystem pollenSystem)) return;
        if (pollenRate < 0) pollenRate = pollenSystem.emission.rateOverTimeMultiplier;
        ParticleSystem.EmissionModule emission = pollenSystem.emission;
        emission.rateOverTimeMultiplier = pollenRate * (garden ? 1 : nearPollen);
        //Its system may have been stopped while hidden (the Classic stops the weather's)
        if (pollenShown && !pollenSystem.isPlaying) pollenSystem.Play(true);
    }

    // Plays the snowfall from a sky already full: simulated ahead, then going on from there
    private void Prewarm(ParticleSystem snowfall)
    {
        snowfall.Simulate(prewarm, true, true);
        snowfall.Play(true);
    }

    private void SetSnowShare(float share)
    {
        if (reduction == null) return;
        foreach (ParticleSystem snowfall in snowfalls)
            if (snowfall != null) reduction.SetFactor(snowfall, share);
    }
}
