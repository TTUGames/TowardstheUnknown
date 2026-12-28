using System;
using Laconiq.Build;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// What a build of com.laconiq.build's <see cref="BuildCommand"/> does first: the check of the shader variants the editions
/// warm, then the Addressables content of its platform (the
/// ClassicSkin group), which the player build does not build (<c>BuildAddressablesWithPlayerBuild</c> is off). The CI
/// (<c>.github/workflows/steam-anniversary.yml</c>) runs <c>-executeMethod Laconiq.Build.BuildCommand.Windows</c>, then
/// <c>.Mac</c>, one target per launch
/// </summary>
public static class BuildSteps
{
    [InitializeOnLoadMethod]
    private static void Register()
    {
        BuildCommand.BeforeBuild.Remove(CheckWarmedVariants);
        BuildCommand.BeforeBuild.Add(CheckWarmedVariants);
        BuildCommand.BeforeBuild.Remove(BuildAddressables);
        BuildCommand.BeforeBuild.Add(BuildAddressables);
    }

    // A Unity release or a shader change may rename keywords: the collections then warm variants that no longer exist, and the
    // game compiles the real ones as it plays, without a word. Creating a variant throws when its shader doesn't have it
    private static bool CheckWarmedVariants(BuildTarget target)
    {
        int count = 0, missing = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:ShaderVariantCollection", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            using var collection = new SerializedObject(AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(path));
            SerializedProperty shaders = collection.FindProperty("m_Shaders");
            for (int i = 0; i < shaders.arraySize; i++)
            {
                SerializedProperty entry = shaders.GetArrayElementAtIndex(i);
                var shader = entry.FindPropertyRelative("first").objectReferenceValue as Shader;
                SerializedProperty variants = entry.FindPropertyRelative("second.variants");
                for (int j = 0; j < variants.arraySize; j++)
                {
                    SerializedProperty variant = variants.GetArrayElementAtIndex(j);
                    string keywords = variant.FindPropertyRelative("keywords").stringValue;
                    var pass = (PassType)variant.FindPropertyRelative("passType").intValue;
                    count++;
                    if (shader != null && Exists(shader, pass, keywords)) continue;
                    missing++;
                    Debug.LogError($"[BuildSteps] {path}: no variant [{keywords}] in {(shader != null ? shader.name : "a deleted shader")}, pass {pass}");
                }
            }
        }
        if (missing > 0) Debug.LogError($"[BuildSteps] {missing} warmed shader variants no longer exist: record them again (record_shaders.sh of unity-playtest)");
        else Debug.Log($"[BuildSteps] {count} warmed shader variants, all in their shaders");
        return missing == 0;
    }

    private static bool Exists(Shader shader, PassType pass, string keywords)
    {
        try
        {
            _ = new ShaderVariantCollection.ShaderVariant(shader, pass, keywords.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool BuildAddressables(BuildTarget target)
    {
        AddressableAssetSettings.CleanPlayerContent();
        AddressableAssetSettings.BuildPlayerContent(out var result);
        if (!string.IsNullOrEmpty(result.Error))
        {
            Debug.LogError("[BuildSteps] Addressables: " + result.Error);
            return false;
        }
        Debug.Log($"[BuildSteps] {target} Addressables built in {result.Duration:F1}s");
        return true;
    }
}

/// <summary>
/// Ships the Release library of Wwise in every build but a development one. Left alone, the integration takes Profile,
/// whose connection to the Wwise profiler listens on the network: Windows then asks the player to let the game through the
/// firewall, over the menu. Runs just before AkBuildPreprocessor (order 0), which activates the library of the build
/// </summary>
public sealed class WwiseLibraryStep : IPreprocessBuildWithReport
{
    public int callbackOrder => -1;

    public void OnPreprocessBuild(BuildReport report)
    {
        bool development = (report.summary.options & BuildOptions.Development) != 0;
        string config = development ? AkPluginActivatorConstants.CONFIG_PROFILE : AkPluginActivatorConstants.CONFIG_RELEASE;
        AkWwiseProjectInfo.GetData().CurrentPluginConfig = config;
        Debug.Log("[BuildSteps] Wwise library: " + config);
    }
}
