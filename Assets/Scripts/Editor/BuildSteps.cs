using Laconiq.Build;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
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
