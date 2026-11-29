using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The graphics quality: four details (the rift's air, the ambient occlusion, the shadows, the water's reflections) that the
/// player sets one by one or all at once by a preset (Low, Medium, High, the authored look); the details a preset sets
/// that don't match any preset read as Custom. They are applied to the pipelines of both editions, as the render scale is:
/// the 3D drawn at a share of the screen's resolution, then upscaled by STP (the UI stays sharp); at 100 % no upscaling
/// </summary>
public static class GraphicsQuality
{
    public const int Low = 0, Medium = 1, High = 2, Custom = 3;

    /// <summary>
    /// The UI keys of the presets and of Custom, by value
    /// </summary>
    public static readonly string[] PresetKeys = { "OptionsQualityLow", "OptionsQualityMedium", "OptionsQualityHigh", "OptionsQualityCustom" };

    // The details a preset sets, in the order of details: the air (0 off, 1 reduced, 2 as authored), the ambient occlusion,
    // the shadows (0 short and sharp, 1 as authored), the water's reflections. No preset turns the ambient occlusion on: it costs
    // 1.2 ms of GPU at 4K for a barely visible darkening of the contacts; the player can still turn it on
    private static readonly GameSetting[] details = { GameSetting.AirQuality, GameSetting.AmbientOcclusion, GameSetting.ShadowQuality, GameSetting.WaterReflections };
    /// <summary>
    /// The quality's settings, the preset first
    /// </summary>
    public static readonly GameSetting[] Settings = details.Prepend(GameSetting.Quality).ToArray();
    private static readonly int[][] presets = {
        new[] { 0, 0, 0, 0 },
        new[] { 1, 0, 0, 1 },
        new[] { 2, 0, 1, 1 },
    };

    // The reduced air's resolution, a share of the screen's on each side (the authored one is the feature's own)
    private const float ReducedAirScale = 0.3f;
    // The low shadows' air: its ray march skips the additional lights' shadows (RiftVolumetrics.shader)
    private static readonly UnityEngine.Rendering.GlobalKeyword AirWithoutShadows = UnityEngine.Rendering.GlobalKeyword.Create("TTU_AIR_NO_LIGHT_SHADOWS");
    // What the low shadows are capped to: the distance in meters, the additional lights' atlas, the cascades
    private const float LowShadowDistance = 20;
    private const int LowShadowAtlas = 1024;

    // The values the pipelines and their features had before the first change: the authored look the best level gives back
    private class Authored
    {
        public float shadowDistance;
        public int additionalAtlas;
        public int cascades;
        public float renderScale;
        public int upscalingFilter;
    }
    private static readonly Dictionary<UniversalRenderPipelineAsset, Authored> pipelines = new();
    private static readonly Dictionary<ScriptableRendererFeature, (bool active, float scale)> features = new();

    // Play mode starts without a domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pipelines.Clear();
        features.Clear();
        WaterReflection.Enabled = true;
    }

    /// <summary>
    /// The preset the saved details make, or <see cref="Custom"/>
    /// </summary>
    public static int Preset()
    {
        for (int preset = 0; preset < presets.Length; preset++)
        {
            bool matches = true;
            for (int i = 0; i < details.Length && matches; i++)
                matches = Mathf.RoundToInt(GameSettings.Get(details[i])) == presets[preset][i];
            if (matches) return preset;
        }
        return Custom;
    }

    /// <summary>
    /// Sets every detail to the preset's
    /// </summary>
    public static void SetPreset(int preset)
    {
        for (int i = 0; i < details.Length; i++)
            GameSettings.Set(details[i], presets[Mathf.Clamp(preset, Low, High)][i]);
    }

    /// <summary>
    /// Applies a detail or the render scale to the pipelines of both editions (the Classic's has no air nor occlusion: only
    /// its shadows and its scale follow)
    /// </summary>
    public static void Apply(GameSetting setting, float value)
    {
        if (setting == GameSetting.WaterReflections) WaterReflection.Enabled = value > 0;
        foreach (GameEdition edition in System.Enum.GetValues(typeof(GameEdition)))
        {
            if (GameAssets.Instance.EditionProfile(edition).renderPipeline is not UniversalRenderPipelineAsset pipeline) continue;
            Authored authored = Remember(pipeline);
            switch (setting)
            {
                case GameSetting.RenderScale:
                    pipeline.renderScale = Mathf.Clamp(value, 50, 100) / 100f;
#pragma warning disable CS0618 // the upscaler framework's names are not enabled in this project
                    pipeline.upscalingFilter = pipeline.renderScale < 1 ? UpscalingFilterSelection.STP : UpscalingFilterSelection.Auto;
#pragma warning restore CS0618
                    break;
                case GameSetting.AirQuality:
                    foreach (ScriptableRendererFeature feature in Features(pipeline))
                        if (feature is RiftVolumetricsFeature air)
                        {
                            air.SetActive(value > 0);
                            air.Scale = value >= High ? features[air].scale : ReducedAirScale;
                        }
                    break;
                case GameSetting.AmbientOcclusion:
                    foreach (ScriptableRendererFeature feature in Features(pipeline))
                        if (feature is ScreenSpaceAmbientOcclusion) feature.SetActive(value > 0);
                    break;
                case GameSetting.ShadowQuality:
                    bool high = value > 0;
                    SetShadows(pipeline, high ? authored.shadowDistance : Mathf.Min(authored.shadowDistance, LowShadowDistance), high ? authored.cascades : 1);
                    pipeline.additionalLightsShadowmapResolution = high ? authored.additionalAtlas : Mathf.Min(authored.additionalAtlas, LowShadowAtlas);
                    Shader.SetKeyword(AirWithoutShadows, !high);
                    break;
            }
        }
    }

    // The pipeline's authored values and its features', noted before the first change
    private static Authored Remember(UniversalRenderPipelineAsset pipeline)
    {
#if UNITY_EDITOR
        // The pipeline assets are project files: the changes last during Play mode only
        if (pipelines.Count == 0) UnityEditor.EditorApplication.playModeStateChanged += Restore;
#endif
        if (pipelines.TryGetValue(pipeline, out Authored authored)) return authored;
#pragma warning disable CS0618
        ShadowsVolumeOverride shadows = Shadows(pipeline);
        authored = new Authored { shadowDistance = shadows != null ? shadows.maxShadowDistance.value : 0, additionalAtlas = pipeline.additionalLightsShadowmapResolution,
            cascades = shadows != null ? shadows.cascadeCount.value : 1, renderScale = pipeline.renderScale, upscalingFilter = (int)pipeline.upscalingFilter };
#pragma warning restore CS0618
        pipelines[pipeline] = authored;
        foreach (ScriptableRendererFeature feature in Features(pipeline))
            features[feature] = (feature.isActive, feature is RiftVolumetricsFeature air ? air.Scale : 0);
        return authored;
    }

    // The pipeline's shadow distance and cascades: since Unity 7 an override of its own volume profile (URP ignores the
    // asset's properties), which the volume manager reads again once told of the change
    private static ShadowsVolumeOverride Shadows(UniversalRenderPipelineAsset pipeline) =>
        pipeline.volumeProfile != null && pipeline.volumeProfile.TryGet(out ShadowsVolumeOverride shadows) ? shadows : null;

    private static void SetShadows(UniversalRenderPipelineAsset pipeline, float distance, int cascades)
    {
        ShadowsVolumeOverride shadows = Shadows(pipeline);
        if (shadows == null) return;
        shadows.maxShadowDistance.value = distance;
        shadows.cascadeCount.value = cascades;
        VolumeManager.instance.OnVolumeProfileChanged(pipeline.volumeProfile);
    }

    private static IEnumerable<ScriptableRendererFeature> Features(UniversalRenderPipelineAsset pipeline)
    {
        var found = new List<ScriptableRendererFeature>();
        foreach (ScriptableRendererData data in pipeline.rendererDataList)
            if (data != null)
                foreach (ScriptableRendererFeature feature in data.rendererFeatures)
                    if (feature != null) found.Add(feature);
        return found;
    }

#if UNITY_EDITOR
    private static void Restore(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
        foreach (var (pipeline, authored) in pipelines)
        {
            SetShadows(pipeline, authored.shadowDistance, authored.cascades);
            pipeline.additionalLightsShadowmapResolution = authored.additionalAtlas;
            pipeline.renderScale = authored.renderScale;
#pragma warning disable CS0618
            pipeline.upscalingFilter = (UpscalingFilterSelection)authored.upscalingFilter;
#pragma warning restore CS0618
        }
        Shader.DisableKeyword(AirWithoutShadows);
        foreach (var (feature, authored) in features)
        {
            feature.SetActive(authored.active);
            if (feature is RiftVolumetricsFeature air) air.Scale = authored.scale;
        }
        pipelines.Clear();
        features.Clear();
        UnityEditor.EditorApplication.playModeStateChanged -= Restore;
    }
#endif
}
