using Laconiq.UITK;
using UnityEngine;

/// <summary>
/// Makes, after the first scene, the bands around the game's area (com.laconiq.uitk's <see cref="LetterboxBands"/>, a document of
/// its own with the <see cref="GameAssets"/> panel settings, kept across the scenes, under the others), flat black in both
/// editions: left empty, they showed what the screen held before (the editor's grey, stale frames). The cameras get the
/// game's area from the package's Letterbox Camera. Stateless, so nothing to reset
/// </summary>
public static class LetterboxSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBands() => Letterbox.CreateBands(GameAssets.Instance.panelSettings);
}
