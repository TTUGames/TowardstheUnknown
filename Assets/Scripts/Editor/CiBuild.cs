using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// The build of the CI (<c>.github/workflows/steam-anniversary.yml</c>, on the Corsair's runner), run in batch mode:
/// <c>Unity -batchmode -quit -projectPath . -executeMethod CiBuild.Windows -ciOutput &lt;folder&gt;</c>. Builds the
/// Addressables content (the ClassicSkin group: the player build does not, <c>BuildAddressablesWithPlayerBuild</c> is off),
/// then the Windows player (Release, the scenes of the build settings) into the folder, without <c>steam_appid.txt</c>:
/// the build goes to Steam, which launches it. Exits 1 on failure, so that the job fails
/// </summary>
public static class CiBuild
{
    private const string ExeName = "Towards the Unknown.exe";

    public static void Windows()
    {
        try
        {
            var output = Argument("-ciOutput") ?? throw new ArgumentException("-ciOutput <folder> is missing");
            Directory.CreateDirectory(output);

            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error)) throw new Exception("Addressables: " + addressables.Error);
            Debug.Log($"[CiBuild] Addressables built in {addressables.Duration:F1}s");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(output, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            Debug.Log($"[CiBuild] Player {summary.result}: {summary.totalSize / (1024f * 1024f):F0} MB in {summary.totalTime.TotalMinutes:F1} min, {summary.totalErrors} errors");
            if (summary.result != BuildResult.Succeeded) throw new Exception("Player build " + summary.result);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[CiBuild] FAILED " + e.Message);
            EditorApplication.Exit(1);
        }
    }

    private static string Argument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
