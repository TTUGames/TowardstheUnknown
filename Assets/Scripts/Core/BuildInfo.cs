using UnityEngine;

/// <summary>
/// Which build is running: the CI (com.laconiq.build's <c>BuildCommand</c>) writes the run number and the commit after the version, as semantic
/// versioning's build metadata (<c>2.0.0+412.abc1234</c>), so that a log, a bug report or a hover tells the commit; the editor
/// and a local build have the version alone
/// </summary>
public static class BuildInfo
{
    /// <summary>
    /// The game's version without the build ("2.0.0"): what tells runs of another version apart
    /// </summary>
    public static string Version => Split(out _);

    /// <summary>
    /// The CI's run number and commit ("412.abc1234"), empty outside a CI build
    /// </summary>
    public static string Build
    {
        get
        {
            Split(out string build);
            return build;
        }
    }

    /// <summary>
    /// "v2.0.0 (412.abc1234)", or "v2.0.0" outside a CI build
    /// </summary>
    public static string Label => string.IsNullOrEmpty(Build) ? "v" + Version : $"v{Version} ({Build})";

    private static string Split(out string build)
    {
        string version = Application.version;
        int plus = version.IndexOf('+');
        build = plus < 0 ? "" : version[(plus + 1)..];
        return plus < 0 ? version : version[..plus];
    }
}
