using System.Collections.Generic;
using Laconiq.UITK;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Keeps the bands around the game's area flat black, in both editions: left empty, they show what the screen held before
/// (grey, stale frames). In the editor, after the first scene, com.laconiq.uitk's <see cref="LetterboxBands"/>, a document of
/// its own with the <see cref="GameAssets"/> panel settings, kept across the scenes, under the others. A build draws the
/// interface inside the camera's rect only, so those bands never show there: the screen is cleared before the cameras
/// instead. The cameras get the game's area from the package's Letterbox Camera
/// </summary>
public static class LetterboxSetup
{
    // Only used by a build, which registers once: nothing to reset
    private static CommandBuffer clear;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBands()
    {
        if (Application.isEditor)
        {
            Letterbox.CreateBands(GameAssets.Instance.panelSettings);
            return;
        }
        clear = new CommandBuffer { name = "Letterbox" };
        clear.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        clear.ClearRenderTarget(false, true, Color.black);
        RenderPipelineManager.beginContextRendering += ClearScreen;
    }

    // URP keeps what the screen holds outside a camera's rect
    private static void ClearScreen(ScriptableRenderContext context, List<Camera> cameras)
    {
        Rect area = Letterbox.Viewport(Screen.width, Screen.height);
        if (area.width >= 1 && area.height >= 1) return;
        context.ExecuteCommandBuffer(clear);
        context.Submit();
    }
}
