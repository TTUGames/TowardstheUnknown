using UnityEngine;

/// <summary>
/// Turns a stick held in a direction into steps: one when pushed, then one every <see cref="Repeat"/> seconds after
/// <see cref="FirstRepeat"/>, in real time. One per cursor a gamepad moves (the board's, the inventory's)
/// </summary>
public class StickRepeat
{
    private const float FirstRepeat = 0.3f;
    private const float Repeat = 0.11f;
    // The stick's push from which it steps, squared
    private const float Threshold = 0.25f;

    private bool held;
    private float repeatAt;

    /// <summary>
    /// Whether the stick steps this frame, to call every frame with its value
    /// </summary>
    public bool Step(Vector2 stick)
    {
        if (stick.sqrMagnitude < Threshold)
        {
            held = false;
            return false;
        }
        if (held && Time.unscaledTime < repeatAt) return false;
        repeatAt = Time.unscaledTime + (held ? Repeat : FirstRepeat);
        held = true;
        return true;
    }
}
