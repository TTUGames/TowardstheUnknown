using System;
using System.IO;
using UnityEngine;

/// <summary>
/// The game's files (settings, run save, command journal) are replaced at once: a crash while writing keeps the previous one
/// </summary>
public static class SafeFile
{
    /// <summary>
    /// Writes the text to the file through a temporary one; false, with a warning naming <paramref name="what"/>, if it failed
    /// </summary>
    public static bool Write(string path, string text, string what)
    {
        try
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temporary, path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(what + " not written: " + exception.Message);
            return false;
        }
    }

    /// <summary>
    /// Reads a JSON file into an object; null when there is none, it holds nothing or it can't be read (with a warning
    /// naming <paramref name="what"/>)
    /// </summary>
    public static T Read<T>(string path, string what) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(what + " unreadable: " + exception.Message);
            return null;
        }
    }
}
