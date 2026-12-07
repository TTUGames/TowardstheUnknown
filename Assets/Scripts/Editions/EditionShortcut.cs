using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The SwitchEdition key (Menus map, F2) switches between the Anniversary and the Classic, in the menus and in the game.
/// On the StartSettings object of Managers/SETTINGS.prefab, in the main menu and the game rig
/// </summary>
public class EditionShortcut : MonoBehaviour
{
    private void OnEnable() => GameInput.Controls.Menus.SwitchEdition.performed += OnSwitch;

    private void OnDisable() => GameInput.Controls.Menus.SwitchEdition.performed -= OnSwitch;

    // Not while the player goes from a room to the next: its fade and the deployment play in real time, unseen behind the wipe
    private void OnSwitch(InputAction.CallbackContext context)
    {
        Map map = GameScene.Map;
        if (map != null && GameScene.Player != null && GameScene.Player.playerMove.IsMapTransitioning) return;
        Edition.Toggle();
    }
}
