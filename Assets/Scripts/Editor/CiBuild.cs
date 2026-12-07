using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// The builds of the CI (<c>.github/workflows/steam-anniversary.yml</c>, on the Corsair's runner), run in batch mode, one
/// target per launch: <c>Unity -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod CiBuild.Windows -ciOutput
/// &lt;folder&gt;</c>, or <c>-buildTarget OSXUniversal -executeMethod CiBuild.Mac</c>. Each builds the Addressables content of
/// its platform (the ClassicSkin group: the player build does not, <c>BuildAddressablesWithPlayerBuild</c> is off), then the
/// player (Release, the scenes of the build settings) into the folder, without <c>steam_appid.txt</c>: the build goes to
/// Steam, which launches it. Exits 1 on failure, so that the job fails
/// </summary>
public static class CiBuild
{
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Towards the Unknown.exe");

    // Built from Windows, the app is not signed and its files lose their executable bit: the upload script of the CI
    // (.github/scripts/steam-upload.sh, in WSL) signs it ad hoc and uploads it with the bit set
    public static void Mac() => Build(BuildTarget.StandaloneOSX, "Towards the Unknown.app");

    private static void Build(BuildTarget target, string playerName)
    {
        try
        {
            var output = Argument("-ciOutput") ?? throw new ArgumentException("-ciOutput <folder> is missing");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new Exception($"the editor is on {EditorUserBuildSettings.activeBuildTarget}, not {target}: pass -buildTarget");
            Directory.CreateDirectory(output);
            StampBuild();

            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error)) throw new Exception("Addressables: " + addressables.Error);
            Debug.Log($"[CiBuild] {target} Addressables built in {addressables.Duration:F1}s");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(output, playerName),
                target = target,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            Debug.Log($"[CiBuild] {target} player {summary.result}: {summary.totalSize / (1024f * 1024f):F0} MB in {summary.totalTime.TotalMinutes:F1} min, {summary.totalErrors} errors");
            if (summary.result != BuildResult.Succeeded) throw new Exception("Player build " + summary.result);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[CiBuild] FAILED " + e.Message);
            EditorApplication.Exit(1);
        }
    }

    // The run number and the commit of the workflow after the version ("2.0.0+412.abc1234", read by BuildInfo), and the run
    // number as the Mac bundle's build number; the change stays in the CI's checkout, never committed
    private static void StampBuild()
    {
        string run = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        string sha = Environment.GetEnvironmentVariable("GITHUB_SHA");
        if (string.IsNullOrEmpty(run) || string.IsNullOrEmpty(sha)) return;
        string version = PlayerSettings.bundleVersion.Split('+')[0];
        PlayerSettings.bundleVersion = $"{version}+{run}.{sha[..Math.Min(7, sha.Length)]}";
        PlayerSettings.macOS.buildNumber = run;
        Debug.Log("[CiBuild] version " + PlayerSettings.bundleVersion);
    }

    private static string Argument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
