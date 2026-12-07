using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

/// <summary>
/// Compiles the shader variants an edition shows before they are needed (<see cref="EditionProfile.shaderVariants"/>):
/// the decor's, the entities' and the post-processing's, which otherwise compile the first time they are seen and stall the
/// first room and the first frames after a switch. The splash warms the current edition's, the switch warms the new one's
/// behind its wipe (<see cref="Edition.SwitchTo"/>) and the main menu the other one's while it waits (<see cref="EditionPrewarm"/>),
/// each within a time budget per frame, so that a fast machine is done sooner and a slow one doesn't stutter; each
/// collection once per launch. The collections are recorded in the editor (the <c>unity-playtest</c> skill's
/// <c>record_shaders.sh</c>). On Direct3D 11, the Windows build's API, this creates the shaders fully; on Metal and Vulkan it
/// is a part of the work (their pipeline states compile on first use)
/// </summary>
public static class ShaderWarmup
{
    private static readonly HashSet<ShaderVariantCollection> warmed = new();
    private static readonly Stopwatch clock = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => warmed.Clear();

    /// <summary>Warms more variants of the edition's collection for up to <paramref name="milliseconds"/>: true once all are</summary>
    public static bool Step(float milliseconds) => Step(Edition.Profile, milliseconds);

    /// <summary>Warms more variants of <paramref name="profile"/>'s collection, an edition about to be shown, for up to
    /// <paramref name="milliseconds"/> (one variant at least): true once all are</summary>
    public static bool Step(EditionProfile profile, float milliseconds)
    {
        ShaderVariantCollection variants = profile.shaderVariants;
        if (variants == null || warmed.Contains(variants)) return true;
        clock.Restart();
        do
        {
            if (!variants.WarmUpProgressively(1)) continue;
            warmed.Add(variants);
            return true;
        }
        while (clock.Elapsed.TotalMilliseconds < milliseconds);
        return false;
    }

    /// <summary>The share of <paramref name="profile"/>'s variants warmed, from 0 to 1</summary>
    public static float Progress(EditionProfile profile)
    {
        ShaderVariantCollection variants = profile.shaderVariants;
        if (variants == null || warmed.Contains(variants) || variants.variantCount == 0) return 1;
        return (float)variants.warmedUpVariantCount / variants.variantCount;
    }

    /// <summary>Warms the rest of the edition's collection at once</summary>
    public static void Warm()
    {
        ShaderVariantCollection variants = Edition.Profile.shaderVariants;
        if (variants == null || !warmed.Add(variants)) return;
        variants.WarmUp();
    }
}
