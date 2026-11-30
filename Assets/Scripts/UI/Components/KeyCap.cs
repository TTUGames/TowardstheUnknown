using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Writes an action's key or gamepad button in a chip (a label with the <c>key-cap</c> class), as the device played with
/// names it (<see cref="GameInput.Glyph"/>): write it again on <see cref="GameInput.ModeChanged"/>
/// </summary>
public static class KeyCap
{
    // A gamepad's button, and one named by a single letter or sign (A, B, X, Y), drawn round
    private const string PadClassName = "key-cap--pad";
    private const string RoundClassName = "key-cap--round";

    /// <summary>
    /// Writes the action's key in the chip, hidden when the action has none on the device played with
    /// </summary>
    /// <param name="format">A format around the key ("{0} ›"), none for the key alone</param>
    public static void Write(Label chip, InputAction action, string format = null)
    {
        string glyph = GameInput.Glyph(action);
        bool pad = GameInput.Mode == InputMode.Pad;
        chip.text = format != null && glyph.Length > 0 ? string.Format(format, glyph) : glyph;
        chip.EnableInClassList("hidden", glyph.Length == 0);
        chip.EnableInClassList(PadClassName, pad);
        chip.EnableInClassList(RoundClassName, pad && format == null && glyph.Length == 1);
    }
}
