using UnityEngine;

/// <summary>
/// Counts the errors and exceptions logged since the launch, which a player never sees (an exception in a GameAction only
/// drops the action): the options show how many, next to a button opening the folder of the Player.log, for a bug report.
/// The log starts with the version (<see cref="GameFlow"/>) and each run writes its map's seed. A build that did not quit
/// (a crash, the process killed) leaves its <c>session.lock</c> in the data folder: the next launch finds it,
/// <see cref="CrashedLastTime"/>, and the main menu says so, its previous log being Player-prev.log
/// </summary>
public static class ErrorLog
{
    /// <summary>
    /// The errors and exceptions logged since the launch
    /// </summary>
    public static int Count { get; private set; }

    /// <summary>
    /// The last session of a build ended without quitting: its log is Player-prev.log, beside the Player.log. Never in the
    /// editor
    /// </summary>
    public static bool CrashedLastTime { get; private set; }

    private static string LockPath => System.IO.Path.Combine(Application.persistentDataPath, "session.lock");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Application.logMessageReceivedThreaded -= OnLog;
        Count = 0;
        CrashedLastTime = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Application.logMessageReceivedThreaded += OnLog;
        if (!Application.isEditor) LockSession();
    }

    // The lock is laid at the launch and taken away when the game quits
    private static void LockSession()
    {
        try
        {
            CrashedLastTime = System.IO.File.Exists(LockPath);
            if (CrashedLastTime) Debug.LogWarning("The last session ended without quitting: its log is Player-prev.log");
            System.IO.File.WriteAllText(LockPath, System.DateTime.UtcNow.ToString("o"));
            Application.quitting += () => System.IO.File.Delete(LockPath);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("Session lock: " + exception.Message);
        }
    }

    private static void OnLog(string message, string stackTrace, LogType type)
    {
        if (type is LogType.Error or LogType.Exception or LogType.Assert) Count++;
    }

    /// <summary>
    /// The folder of the Player.log (and Player-prev.log), opened in the system's file browser: the data folder on Windows,
    /// ~/Library/Logs/&lt;company&gt;/&lt;product&gt; on macOS; the data folder when there is no log (the editor)
    /// </summary>
    public static void OpenFolder()
    {
        string log = Application.consoleLogPath;
        string folder = string.IsNullOrEmpty(log) || Application.isEditor ? Application.persistentDataPath : System.IO.Path.GetDirectoryName(log);
        // An escaped URI: the paths hold spaces ("Application Support", "TTU Games")
        Application.OpenURL(new System.Uri(folder).AbsoluteUri);
    }
}
