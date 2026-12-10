using Laconiq.Build;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

/// <summary>
/// What a build of com.laconiq.build's <see cref="BuildCommand"/> does first: the Addressables content of its platform (the
/// ClassicSkin group), which the player build does not build (<c>BuildAddressablesWithPlayerBuild</c> is off). The CI
/// (<c>.github/workflows/steam-anniversary.yml</c>) runs <c>-executeMethod Laconiq.Build.BuildCommand.Windows</c>, then
/// <c>.Mac</c>, one target per launch
/// </summary>
public static class BuildSteps
{
    [InitializeOnLoadMethod]
    private static void Register()
    {
        BuildCommand.BeforeBuild.Remove(BuildAddressables);
        BuildCommand.BeforeBuild.Add(BuildAddressables);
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
