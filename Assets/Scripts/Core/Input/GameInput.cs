using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Owns the game's <c>Controls</c>, enabled for the whole application
/// </summary>
public static class GameInput
{
    private static Controls controls;

    /// <summary>
    /// A key was rebound or the default keys given back: the texts naming keys write them again (<see cref="KeyText"/>)
    /// </summary>
    public static event System.Action BindingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        BindingsChanged = null;
    }

    // Created before the first scene loads, or again after a script reload in Play Mode, which resets the static fields
    public static Controls Controls => controls ??= Create();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init() {
        controls?.Dispose();
        controls = Create();
    }

    private const string BindingsKey = "Bindings";

    private static Controls Create() {
        var created = new Controls();
        //The keys the player rebound in the options (ControlsPage)
        string bindings = Prefs.GetString(BindingsKey, "");
        if (bindings.Length > 0) created.asset.LoadBindingOverridesFromJson(bindings);
        created.Gameplay.Enable();
        created.Inventory.Enable();
        created.Menus.Enable();
        //Debug shortcuts are never available in release builds
        if (Debug.isDebugBuild) created.Debug.Enable();
        return created;
    }

    /// <summary>
    /// Saves the keys rebound in the options
    /// </summary>
    public static void SaveBindings() {
        Prefs.SetString(BindingsKey, Controls.asset.SaveBindingOverridesAsJson());
        Prefs.Save();
        BindingsChanged?.Invoke();
    }

    /// <summary>
    /// Gives back the default keys
    /// </summary>
    public static void ResetBindings() {
        Controls.asset.RemoveAllBindingOverrides();
        Prefs.DeleteKey(BindingsKey);
        Prefs.Save();
        BindingsChanged?.Invoke();
    }

    /// <summary>
    /// The pointer's position on the screen, in pixels
    /// </summary>
    public static Vector2 PointerPosition => Controls.Gameplay.Point.ReadValue<Vector2>();
}
