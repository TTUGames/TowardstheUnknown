using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Laconiq.Settings;

/// <summary>
/// The details of the graphics quality (com.laconiq.settings' <see cref="GraphicsQuality"/>): the rift's air, the ambient
/// occlusion, the shadows, the water's reflections, that the player sets one by one or all at once by a preset (Low, Medium,
/// High, the authored look). They are applied to the pipelines of both editions (the Classic's has no air nor occlusion:
/// only its shadows follow), as the render scale is: the 3D drawn at a share of the screen's resolution, then upscaled by
/// STP (the UI stays sharp); at 100 % no upscaling
/// </summary>
public static class GraphicsDetails
{
    // The steps of the air: off, reduced, as authored
    private const int AirReduced = 1, AirFull = 2;
    // The reduced air's resolution, a share of the screen's on each side (the authored one is the feature's own)
    private const float ReducedAirScale = 0.3f;
    // The low shadows' air: its ray march skips the additional lights' shadows (RiftVolumetrics.shader)
    private static readonly GlobalKeyword AirWithoutShadows = GlobalKeyword.Create("TTU_AIR_NO_LIGHT_SHADOWS");
    // What the low shadows are capped to: the distance in meters, the additional lights' atlas, the cascades
    private const float LowShadowDistance = 20;
    private const int LowShadowAtlas = 1024;

    /// <summary>
    /// The air of the rift: 0 off, 1 reduced, 2 as authored
    /// </summary>
    public static readonly ChoiceSetting Air = GraphicsQuality.Detail(
        new ChoiceSetting("graphics.air", AirFull, 3, GraphicsQuality.Group).MigrateFrom("AirQuality"), ApplyAir, 0, AirReduced, AirFull);

    /// <summary>
    /// The ambient occlusion. No preset turns it on: it costs 1.2 ms of GPU at 4K for a barely visible darkening of the
    /// contacts; the player still can
    /// </summary>
    public static readonly BoolSetting AmbientOcclusion = GraphicsQuality.FeatureDetail(
        new BoolSetting("graphics.ambient-occlusion", false, GraphicsQuality.Group).MigrateFrom("AmbientOcclusion"), "ScreenSpaceAmbientOcclusion", false);

    /// <summary>
    /// The shadows: 0 short and sharp, 1 as authored
    /// </summary>
    public static readonly ChoiceSetting Shadows = GraphicsQuality.Detail(
        new ChoiceSetting("graphics.shadows", 1, 2, GraphicsQuality.Group).MigrateFrom("ShadowQuality"), ApplyShadows, 0, 0, 1);

    /// <summary>
    /// The water's reflections (<see cref="WaterReflection"/>)
    /// </summary>
    public static readonly BoolSetting WaterReflections = GraphicsQuality.Detail(
        new BoolSetting("graphics.water-reflections", true, GraphicsQuality.Group).MigrateFrom("WaterReflections"),
        on => WaterReflection.Enabled = on, false, true, true);

    /// <summary>
    /// The air is as authored, at its full resolution
    /// </summary>
    public static bool IsAirFull => Air.Value >= AirFull;

    // The values the pipelines had before the first change, what the package doesn't note itself: the authored look the
    // best level gives back
    private class Authored
    {
        public float shadowDistance;
        public int cascades;
        public int additionalAtlas;
        public UpscalingFilterSelection upscalingFilter;
        public readonly Dictionary<RiftVolumetricsFeature, float> airs = new();
    }
    private static readonly Dictionary<UniversalRenderPipelineAsset, Authored> pipelines = new();

    /// <summary>
    /// Declares the details and what the presets are called (<see cref="GameSettings"/>, at each Play mode)
    /// </summary>
    public static void Configure()
    {
        // Play mode starts without a domain reload
        pipelines.Clear();
        WaterReflection.Enabled = true;
        GraphicsQuality.PresetNames.Clear();
        GraphicsQuality.PresetNames.AddRange(new[] { "@OptionsQualityLow", "@OptionsQualityMedium", "@OptionsQualityHigh" });
        GraphicsQuality.CustomLabel = "@OptionsQualityCustom";
        GraphicsQuality.RenderScale.MigrateFrom("RenderScale", 100);
    }

    // The package sets the render scale, not the filter. After its reset, which forgets the listeners
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void FollowRenderScale()
    {
        GraphicsQuality.RenderScale.Changed += ApplyUpscaling;
        ApplyUpscaling();
    }

    private static void ApplyUpscaling()
    {
        foreach (UniversalRenderPipelineAsset pipeline in Pipelines())
        {
            Remember(pipeline);
#pragma warning disable CS0618 // the upscaler framework's names are not enabled in this project
            pipeline.upscalingFilter = GraphicsQuality.RenderScale.Value < 1 ? UpscalingFilterSelection.STP : UpscalingFilterSelection.Auto;
#pragma warning restore CS0618
        }
    }

    private static void ApplyAir(int quality)
    {
        foreach (UniversalRenderPipelineAsset pipeline in Pipelines())
            foreach (var (air, scale) in Remember(pipeline).airs)
            {
                air.SetActive(quality > 0);
                air.Scale = quality >= AirFull ? scale : ReducedAirScale;
            }
    }

    private static void ApplyShadows(int quality)
    {
        bool high = quality > 0;
        foreach (UniversalRenderPipelineAsset pipeline in Pipelines())
        {
            Authored authored = Remember(pipeline);
            SetShadows(pipeline, high ? authored.shadowDistance : Mathf.Min(authored.shadowDistance, LowShadowDistance), high ? authored.cascades : 1);
            pipeline.additionalLightsShadowmapResolution = high ? authored.additionalAtlas : Mathf.Min(authored.additionalAtlas, LowShadowAtlas);
        }
        Shader.SetKeyword(AirWithoutShadows, !high);
    }

    private static IEnumerable<UniversalRenderPipelineAsset> Pipelines()
    {
        foreach (GameEdition edition in System.Enum.GetValues(typeof(GameEdition)))
            if (GameAssets.Instance.EditionProfile(edition).renderPipeline is UniversalRenderPipelineAsset pipeline) yield return pipeline;
    }

    // The pipeline's authored values and its air's, noted before the first change
    private static Authored Remember(UniversalRenderPipelineAsset pipeline)
    {
#if UNITY_EDITOR
        // The pipeline assets are project files: the changes last during Play mode only
        if (pipelines.Count == 0)
        {
            UnityEditor.EditorApplication.playModeStateChanged -= Restore;
            UnityEditor.EditorApplication.playModeStateChanged += Restore;
        }
#endif
        if (pipelines.TryGetValue(pipeline, out Authored authored)) return authored;
        ShadowsVolumeOverride shadows = ShadowsOf(pipeline);
#pragma warning disable CS0618
        authored = new Authored {
            shadowDistance = shadows != null ? shadows.maxShadowDistance.value : 0,
            cascades = shadows != null ? shadows.cascadeCount.value : 1,
            additionalAtlas = pipeline.additionalLightsShadowmapResolution,
            upscalingFilter = pipeline.upscalingFilter,
        };
#pragma warning restore CS0618
        foreach (ScriptableRendererData data in pipeline.rendererDataList)
            if (data != null)
                foreach (ScriptableRendererFeature feature in data.rendererFeatures)
                    if (feature is RiftVolumetricsFeature air) authored.airs[air] = air.Scale;
        return pipelines[pipeline] = authored;
    }

    // The pipeline's shadow distance and cascades: since Unity 7 an override of its own volume profile (URP ignores the
    // asset's properties), which the volume manager reads again once told of the change
    private static ShadowsVolumeOverride ShadowsOf(UniversalRenderPipelineAsset pipeline) =>
        pipeline.volumeProfile != null && pipeline.volumeProfile.TryGet(out ShadowsVolumeOverride shadows) ? shadows : null;

    private static void SetShadows(UniversalRenderPipelineAsset pipeline, float distance, int cascades)
    {
        ShadowsVolumeOverride shadows = ShadowsOf(pipeline);
        if (shadows == null) return;
        shadows.maxShadowDistance.value = distance;
        shadows.cascadeCount.value = cascades;
        VolumeManager.instance.OnVolumeProfileChanged(pipeline.volumeProfile);
    }

#if UNITY_EDITOR
    // The render scale and the features' on and off are given back by the package
    private static void Restore(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
        foreach (var (pipeline, authored) in pipelines)
        {
            SetShadows(pipeline, authored.shadowDistance, authored.cascades);
            pipeline.additionalLightsShadowmapResolution = authored.additionalAtlas;
#pragma warning disable CS0618
            pipeline.upscalingFilter = authored.upscalingFilter;
#pragma warning restore CS0618
            foreach (var (air, scale) in authored.airs) air.Scale = scale;
        }
        Shader.DisableKeyword(AirWithoutShadows);
        pipelines.Clear();
        UnityEditor.EditorApplication.playModeStateChanged -= Restore;
    }
#endif
}
