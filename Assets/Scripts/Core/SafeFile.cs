using System;
using System.IO;
using UnityEngine;

/// <summary>
/// The game's files (settings, run save, command journal, run history) are replaced at once: a crash while writing keeps the
/// previous one, or leaves the new one beside it (<c>.tmp</c>), which reading takes up. A file that can't be read is kept
/// aside (<c>.corrupt</c>) before anything writes over it
/// </summary>
public static class SafeFile
{
    private const string Temporary = ".tmp";

    /// <summary>
    /// Writes the text to the file through a temporary one swapped in at once (File.Replace, atomic on NTFS and APFS);
    /// false, with a warning naming <paramref name="what"/>, if it failed
    /// </summary>
    public static bool Write(string path, string text, string what)
    {
        try
        {
            string temporary = path + Temporary;
            File.WriteAllText(temporary, text);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(what + " not written: " + exception.Message);
            return false;
        }
    }

    /// <summary>
    /// Deletes the file and its temporary copy, which reading would otherwise take up
    /// </summary>
    public static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        if (File.Exists(path + Temporary)) File.Delete(path + Temporary);
    }

    /// <summary>
    /// Whether the file is there, or only its temporary copy, left by a crash between the write and the swap
    /// </summary>
    public static bool Exists(string path) => File.Exists(path) || File.Exists(path + Temporary);

    /// <summary>
    /// Reads a JSON file into an object; null when there is none, it holds nothing or it can't be read (with a warning
    /// naming <paramref name="what"/>, the file kept aside as <c>.corrupt</c>). Without the file, its temporary copy is read
    /// and put in its place
    /// </summary>
    public static T Read<T>(string path, string what) where T : class
    {
        try
        {
            if (!File.Exists(path) && File.Exists(path + Temporary))
            {
                File.Move(path + Temporary, path);
                Debug.LogWarning(what + ": taken up from its temporary copy");
            }
            return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(what + " unreadable: " + exception.Message);
            Keep(path, "corrupt");
            return null;
        }
    }

    /// <summary>
    /// Copies the file beside itself as <c>path.suffix</c> (replacing an older copy), before it is written over
    /// </summary>
    public static void Keep(string path, string suffix)
    {
        try
        {
            if (File.Exists(path)) File.Copy(path, path + "." + suffix, true);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Not kept aside: " + exception.Message);
        }
    }
}
