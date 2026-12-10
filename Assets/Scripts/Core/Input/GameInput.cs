using Laconiq.Input;
using UnityEngine;

/// <summary>
/// Owns the game's <c>Controls</c>, enabled for the whole application, and hands its asset to com.laconiq.input
/// (<see cref="Laconiq.Input.GameInput"/>), which loads the keys the player rebound in the options (<see cref="ControlsPage"/>)
/// and saves them in the settings file under <c>Bindings</c>
/// </summary>
public static class GameInput
{
    private static Controls controls;

    /// <summary>
    /// A key was rebound or the default keys given back: the texts naming keys write them again (<see cref="KeyText"/>)
    /// </summary>
    public static event System.Action BindingsChanged
    {
        add => InputBindings.Changed += value;
        remove => InputBindings.Changed -= value;
    }

    // Created before the first scene loads, or again after a script reload in Play Mode, which resets the static fields
    public static Controls Controls => controls ??= Create();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init() {
        controls?.Dispose();
        controls = Create();
    }

    private static Controls Create() {
        // The key the overrides were saved under before the package, already in the players' settings
        InputBindings.PrefsKey = "Bindings";
        var created = new Controls();
        Laconiq.Input.GameInput.Use(created.asset);
        created.Gameplay.Enable();
        created.Inventory.Enable();
        created.Menus.Enable();
        //Debug shortcuts are never available in release builds
        if (Debug.isDebugBuild) created.Debug.Enable();
        return created;
    }

    /// <summary>
    /// The pointer's position on the screen, in pixels
    /// </summary>
    public static Vector2 PointerPosition => Controls.Gameplay.Point.ReadValue<Vector2>();
}
