using System;
using UnityEngine;

/// <summary>
/// The particle systems the reduced particles setting thins (<see cref="GameSettings.ReducedParticles"/>): their emission,
/// rate and bursts, times their share, so that what passes in front of the board hides less of it; a share of 0 stops a
/// system emitting. Its particles already out end their lives. Another script may scale a system's emission too
/// (<see cref="SetFactor"/>: <see cref="GardenWeather"/> thins the snow near the garden), applied over the setting's share.
/// Also lightens the collisions of some (the snowfall's) below the high air quality
/// </summary>
public class ParticleReduction : MonoBehaviour
{
    [Serializable]
    private struct Thinned
    {
        public ParticleSystem system;
        [Range(0, 1), Tooltip("Share of its emission kept with the setting on")] public float share;
    }

    [SerializeField] private Thinned[] systems = Array.Empty<Thinned>();
    [SerializeField, Tooltip("Collide in medium quality under the high air quality (the Low and Medium presets), in high otherwise")] private ParticleSystem[] lighterCollisions = Array.Empty<ParticleSystem>();

    // The emissions as the prefab sets them
    private float[] rates;
    private ParticleSystem.Burst[][] bursts;
    // The factors set by SetFactor, 1 by default; made on first use, maybe before Awake
    private float[] factors;

    private void Awake()
    {
        rates = new float[systems.Length];
        bursts = new ParticleSystem.Burst[systems.Length][];
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i].system == null) continue;
            ParticleSystem.EmissionModule emission = systems[i].system.emission;
            rates[i] = emission.rateOverTimeMultiplier;
            bursts[i] = new ParticleSystem.Burst[emission.burstCount];
            emission.GetBursts(bursts[i]);
        }
    }

    private void OnEnable()
    {
        Apply();
        ApplyCollisions();
        GameSettings.Changed += OnSettingChanged;
    }

    private void OnDisable() => GameSettings.Changed -= OnSettingChanged;

    /// <summary>
    /// Scales the emission of one of the systems, over the setting's share
    /// </summary>
    public void SetFactor(ParticleSystem system, float factor)
    {
        factors ??= NewFactors();
        for (int i = 0; i < systems.Length; i++)
            if (systems[i].system == system) factors[i] = factor;
        if (rates != null && isActiveAndEnabled) Apply();
    }

    private float[] NewFactors()
    {
        var made = new float[systems.Length];
        for (int i = 0; i < made.Length; i++) made[i] = 1;
        return made;
    }

    private void OnSettingChanged(GameSetting setting)
    {
        if (setting == GameSetting.ReducedParticles) Apply();
        if (setting is GameSetting.AirQuality or GameSetting.Quality) ApplyCollisions();
    }

    private void ApplyCollisions()
    {
        ParticleSystemCollisionQuality quality = GameSettings.Get(GameSetting.AirQuality) >= GraphicsQuality.High
            ? ParticleSystemCollisionQuality.High : ParticleSystemCollisionQuality.Medium;
        foreach (ParticleSystem system in lighterCollisions)
        {
            if (system == null) continue;
            ParticleSystem.CollisionModule collision = system.collision;
            collision.quality = quality;
        }
    }

    private void Apply()
    {
        factors ??= NewFactors();
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i].system == null) continue;
            float share = (GameSettings.ReducedParticles ? systems[i].share : 1) * factors[i];
            ParticleSystem.EmissionModule emission = systems[i].system.emission;
            emission.rateOverTimeMultiplier = rates[i] * share;
            var scaled = (ParticleSystem.Burst[])bursts[i].Clone();
            for (int b = 0; b < scaled.Length; b++)
            {
                ParticleSystem.MinMaxCurve count = scaled[b].count;
                // constant and constantMax are the same value: scaled once, by its mode
                switch (count.mode)
                {
                    case ParticleSystemCurveMode.Constant:
                        count.constant *= share;
                        break;
                    case ParticleSystemCurveMode.TwoConstants:
                        count.constantMin *= share;
                        count.constantMax *= share;
                        break;
                    default:
                        count.curveMultiplier *= share;
                        break;
                }
                scaled[b].count = count;
            }
            emission.SetBursts(scaled);
        }
    }
}
