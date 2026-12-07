using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Fades a sound of the scene out while the wipe of a scene load covers the screen (<see cref="SceneTransition.SceneLeaving"/>),
/// rather than cutting it when the scene unloads: the main menu's ambience. A cut (the Classic, without sceneWipe) raises
/// nothing: the sound stops with the scene, as the original's
/// </summary>
public class FadeOnSceneLeave : MonoBehaviour
{
    [SerializeField, Required, Tooltip("The component playing the sound, on this object")] private AkEvent sound;

    private void OnEnable() => SceneTransition.SceneLeaving += OnSceneLeaving;

    private void OnDisable() => SceneTransition.SceneLeaving -= OnSceneLeaving;

    private void OnSceneLeaving(float seconds) => sound.Stop(Mathf.RoundToInt(seconds * 1000));
}
