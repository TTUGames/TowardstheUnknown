using Laconiq.UITK;
using UnityEngine;

/// <summary>
/// Keeps the bands around the game's area flat black, in both editions: left empty, they show what the screen held before
/// (grey, stale frames). After the first scene, it makes com.laconiq.uitk's <see cref="LetterboxBands"/> with the
/// <see cref="GameAssets"/> panel settings: a document of its own, kept across the scenes, under the others, which also
/// clears the screen in a build. The cameras get the game's area from the package's Letterbox Camera
/// </summary>
public static class LetterboxSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBands() => Letterbox.CreateBands(GameAssets.Instance.panelSettings);
}
