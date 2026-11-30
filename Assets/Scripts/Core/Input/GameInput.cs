using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// What the player plays with: the mouse and the keyboard, or a gamepad
/// </summary>
public enum InputMode { Pointer, Pad }

/// <summary>
/// Owns the game's <c>Controls</c>, enabled for the whole application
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() {
        Mode = InputMode.Pointer;
        ModeChanged = null;
    }

    // Created before the first scene loads, or again after a script reload in Play Mode, which resets the static fields
    public static Controls Controls => controls ??= Create();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init() {
        controls?.Dispose();
        controls = Create();
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;
    }

    // Where the mouse was when the gamepad took over, and how far from there it takes over again, in pixels
    private static Vector2 padMousePosition;
    private const float MouseTakeover = 24f;

    // The device of the last action performed gives the mode, whatever the action
    private static void OnActionChange(object changed, InputActionChange change) {
        if (change != InputActionChange.ActionPerformed || changed is not InputAction action) return;
        InputDevice device = action.activeControl?.device;
        InputMode mode = device is Gamepad ? InputMode.Pad : device is Mouse or Keyboard ? InputMode.Pointer : Mode;
        if (mode == Mode) return;
        // A mouse nudged while a gamepad plays (a desk bumped) doesn't take over: it must move away from where it was
        if (Mode == InputMode.Pad && device is Mouse mouse && action.activeControl == mouse.position
            && (mouse.position.ReadValue() - padMousePosition).sqrMagnitude < MouseTakeover * MouseTakeover) return;
        if (mode == InputMode.Pad && Mouse.current != null) padMousePosition = Mouse.current.position.ReadValue();
        Mode = mode;
        //The gamepad points with the tile cursor and the UI's focus
        Cursor.visible = mode == InputMode.Pointer;
        ModeChanged?.Invoke(mode);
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
    }

    /// <summary>
    /// Gives back the default keys
    /// </summary>
    public static void ResetBindings() {
        Controls.asset.RemoveAllBindingOverrides();
        Prefs.DeleteKey(BindingsKey);
        Prefs.Save();
    }

    private const string PadGroup = "Gamepad";
    private const string KeyboardPrefix = "<Keyboard>/";

    /// <summary>
    /// The key or button of an action as the player reads it on the device played with (<see cref="Mode"/>), rebound keys
    /// included: with a gamepad its first gamepad binding as the gamepad names it (A, Cross, LB); otherwise its first
    /// keyboard binding, or its first binding. Empty when the action has none
    /// </summary>
    public static string Glyph(InputAction action) {
        int first = -1;
        int keyboard = -1;
        for (int i = 0; i < action.bindings.Count; i++) {
            InputBinding binding = action.bindings[i];
            if (binding.isComposite || binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
            bool pad = binding.groups != null && binding.groups.Contains(PadGroup) || binding.effectivePath.StartsWith("<Gamepad>");
            if (pad) {
                if (Mode == InputMode.Pad) return action.GetBindingDisplayString(i);
                continue;
            }
            if (first < 0) first = i;
            if (keyboard < 0 && binding.effectivePath.StartsWith(KeyboardPrefix)) keyboard = i;
        }
        int index = keyboard >= 0 ? keyboard : first;
        if (index < 0) return "";
        // A digit key is written as its digit, printed on it in every layout (the layout's own character on an AZERTY: &)
        string path = action.bindings[index].effectivePath;
        string key = path.StartsWith(KeyboardPrefix) ? path.Substring(KeyboardPrefix.Length) : "";
        return key.Length == 1 && char.IsDigit(key[0]) ? key : action.GetBindingDisplayString(index);
    }

    /// <summary>
    /// The pointer's position on the screen, in pixels
    /// </summary>
    public static Vector2 PointerPosition => Controls.Gameplay.Point.ReadValue<Vector2>();
}
