using System;
using UnityEngine;
using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// Builds a screen once on the root of its panel component. A <see cref="PanelRenderer"/> gives its root a frame after it is
/// enabled, so after every Start of the scene: what may use the screen before that checks that it is built
/// </summary>
public static class PanelScreen
{
    /// <summary>
    /// Calls build with the panel's root, at once if it is there, only the first time: the game never changes a screen's
    /// tree. Called from a Start, build can use what the other objects set in their Awake
    /// </summary>
    public static void OnBuilt(Component panel, Action<VisualElement> build)
    {
        bool built = false;
        PanelRoot.Watch(panel, root => {
            if (built) return;
            built = true;
            build(root);
        });
    }
}
