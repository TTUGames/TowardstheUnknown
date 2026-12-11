using Laconiq.UITK;
using UnityEngine;

/// <summary>
/// Letterboxes or pillarboxes the camera to the game's area between 16:10 and 16:9 (com.laconiq.uitk's <see cref="Letterbox"/>;
/// the UI follows through Letterbox.Fit), and gives an orthographic camera the size that keeps the view's width of 16:9
/// (<see cref="Letterbox.CameraSizeScale"/>; <see cref="ImpactFeedback"/>, which zooms it, applies the same factor). The
/// package's LetterboxCamera does the same, but it shares a file with Letterbox and cannot be put on a prefab
/// </summary>
public class CameraResolution : MonoBehaviour
{
    private Camera cam;
    private float restSize;
    private int screenWidth = 0;
    private int screenHeight = 0;

    // The flat black bands around the game's area, in both editions: left empty, they showed what the screen held before
    // (the editor's grey, stale frames). A document of its own, kept across the scenes
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBands() => Letterbox.CreateBands(GameAssets.Instance.panelSettings);

    private void Start()
    {
        cam = GetComponent<Camera>();
        restSize = cam.orthographicSize;
    }

    private void Update()
    {
        if (Screen.width == screenWidth && Screen.height == screenHeight) return;
        screenWidth = Screen.width;
        screenHeight = Screen.height;

        cam.rect = Letterbox.Viewport(screenWidth, screenHeight);
        if (cam.orthographic) cam.orthographicSize = restSize * Letterbox.CameraSizeScale(screenWidth, screenHeight);
    }
}
