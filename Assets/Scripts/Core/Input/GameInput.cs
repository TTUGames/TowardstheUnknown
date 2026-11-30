using Laconiq.Input;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What the player plays with: the mouse and the keyboard, or a gamepad
/// </summary>
public enum InputMode { Pointer, Pad }

/// <summary>
/// Owns the game's <c>Controls</c>, enabled for the whole application, and hands its asset to com.laconiq.input
/// (<see cref="Laconiq.Input.GameInput"/>), which loads the keys the player rebound in the options (<see cref="ControlsPage"/>),
/// saves them in the settings file under <c>Bindings</c>, and tells the device last used (<see cref="InputDevices"/>)
/// </summary>
public static class GameInput
{
    private static Controls controls;

    /// <summary>
    /// The device last used: the board follows the mouse in <see cref="InputMode.Pointer"/>, the gamepad's tile cursor
    /// in <see cref="InputMode.Pad"/> (<see cref="BoardPointer"/>)
    /// </summary>
    public static InputMode Mode { get; private set; }

    /// <summary>
    /// Fired when the player goes from the mouse and keyboard to a gamepad or back
    /// </summary>
    public static event System.Action<InputMode> ModeChanged;

    /// <summary>
    /// The actions' names changed (<see cref="Glyph"/>): another device is played with, a key was rebound or the default
    /// keys given back. The texts naming keys write them again (<see cref="KeyCap"/>, <see cref="KeyText"/>)
    /// </summary>
    public static event System.Action GlyphsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        Mode = InputMode.Pointer;
        ModeChanged = null;
        GlyphsChanged = null;
    }

    // Created before the first scene loads, or again after a script reload in Play Mode, which resets the static fields
    public static Controls Controls => controls ??= Create();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init() {
        controls?.Dispose();
        controls = Create();
        // The package hides the mouse's cursor: the gamepad points with the tile cursor and the UI's focus
        InputDevices.HideCursorOnGamepad = true;
        Mode = ModeOf(InputDevices.Scheme);
        if (Mode == InputMode.Pad) Cursor.visible = false;
        InputDevices.Changed -= OnDeviceChanged;
        InputDevices.Changed += OnDeviceChanged;
        InputBindings.Changed -= OnBindingsChanged;
        InputBindings.Changed += OnBindingsChanged;
    }

    private static InputMode ModeOf(InputScheme scheme) => scheme == InputScheme.Gamepad ? InputMode.Pad : InputMode.Pointer;

    // Also for a gamepad of another family (Xbox, PlayStation), whose buttons have other names
    private static void OnDeviceChanged(InputScheme scheme, GamepadFamily family) {
        InputMode mode = ModeOf(scheme);
        if (mode != Mode) {
            Mode = mode;
            ModeChanged?.Invoke(mode);
        }
        GlyphsChanged?.Invoke();
    }

    private static void OnBindingsChanged() => GlyphsChanged?.Invoke();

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
    /// The key or button of an action as the player reads it on the device played with (<see cref="Mode"/>), rebound keys
    /// included, named by <see cref="KeyNames"/> in the player's language: with a gamepad its first gamepad binding (A,
    /// Cross, LB); otherwise its first keyboard binding, or its first binding. Empty when the action has none
    /// </summary>
    public static string Glyph(InputAction action) {
        int first = -1;
        int keyboard = -1;
        for (int i = 0; i < action.bindings.Count; i++) {
            InputBinding binding = action.bindings[i];
            if (binding.isComposite || binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
            if (binding.effectivePath.StartsWith(GamepadPrefix)) {
                if (Mode == InputMode.Pad) return KeyNames.ForBinding(action, i);
                continue;
            }
            if (first < 0) first = i;
            if (keyboard < 0 && binding.effectivePath.StartsWith(KeyboardPrefix)) keyboard = i;
        }
        int index = keyboard >= 0 ? keyboard : first;
        return index < 0 ? "" : KeyNames.ForBinding(action, index);
    }

    private const string GamepadPrefix = "<Gamepad>/";
    private const string KeyboardPrefix = "<Keyboard>/";

    /// <summary>
    /// The pointer's position on the screen, in pixels
    /// </summary>
    public static Vector2 PointerPosition => Controls.Gameplay.Point.ReadValue<Vector2>();
}
