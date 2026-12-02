using UnityEngine;

/// <summary>
/// Gives the macOS player a cursor of a system cursor's size. The player settings' default cursor
/// (<c>Art/UI/Cursor/cursorTTU.png</c>, imported at 64 px) is right on Windows, which scales a hardware cursor to the system's
/// size; macOS shows it at its size in points, 128 pixels on a Retina screen. The macOS player takes
/// <see cref="GameAssets.macCursor"/> instead, the same image at 32 px, in both editions (they share the cursor). Stateless,
/// so nothing to reset
/// </summary>
public static class MacCursor
{
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        Texture2D cursor = GameAssets.Instance.macCursor;
        if (cursor != null) Cursor.SetCursor(cursor, Vector2.zero, CursorMode.Auto);
    }
#endif
}
