using System;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UIElements;

/// <summary>
/// Binds a text to an entry of the UI string table whose arguments ({0}, {1}…) are keys, written as they are bound now
/// (<see cref="HintCard.Key"/>): the text follows the language and the keys rebound in the options
/// </summary>
public static class KeyText
{
    public static void Bind(TextElement element, string key, params Func<InputAction>[] actions)
    {
        var text = new LocalizedString(Localization.UITable, key) { Arguments = actions.Select(action => (object)new KeyArgument(action)).ToArray() };
        element.SetBinding("text", text);
        Action refresh = () => text.RefreshString();
        element.RegisterCallback<AttachToPanelEvent>(_ => GameInput.BindingsChanged += refresh);
        element.RegisterCallback<DetachFromPanelEvent>(_ => GameInput.BindingsChanged -= refresh);
        if (element.panel != null) GameInput.BindingsChanged += refresh;
    }

    // Formatted at each refresh, so as the key is bound then
    private sealed class KeyArgument
    {
        private readonly Func<InputAction> action;

        public KeyArgument(Func<InputAction> action) => this.action = action;

        public override string ToString() => HintCard.Key(action());
    }
}
