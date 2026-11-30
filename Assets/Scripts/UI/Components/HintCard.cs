using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Laconiq.Core;
using Laconiq.Input;

/// <summary>
/// A hint for a first-time player: each one is shown once ever (remembered in the settings file, <see cref="Prefs"/>, key <c>HintSeen.&lt;id&gt;</c>),
/// in an edition with <see cref="EditionProfile.hints"/>, until its owner hides it. Its keys are written from the bindings,
/// rebound ones included (<see cref="Key"/>)
/// </summary>
[UxmlElement]
public partial class HintCard : SlantedLabel
{
    private const string ShownClassName = "hint--shown";

    /// <summary>
    /// The id of the hint shown, null if none
    /// </summary>
    public string Current { get; private set; }

    public HintCard()
    {
        pickingMode = PickingMode.Ignore;
        enableRichText = true;
        corners = Corners.TopLeft | Corners.BottomRight;
        AddToClassList("hint");
        AddToClassList("panel");
    }

    /// <summary>
    /// Shows a hint, with the text of a UI key formatted with <paramref name="args"/>, unless it was already seen or the edition
    /// has none: true if it did. It counts as seen from then on
    /// </summary>
    public bool TryShow(string id, string textKey, params object[] args) =>
        TryShow(id, () => string.Format(Localization.UI(textKey), args));

    /// <summary>
    /// Shows a hint whose text may change while it is shown (the keys of the device played with): <see cref="Refresh"/>
    /// asks for it again
    /// </summary>
    public bool TryShow(string id, System.Func<string> content)
    {
        if (!Edition.Profile.hints || IsSeen(id)) return false;
        MarkSeen(id);
        Current = id;
        this.content = content;
        text = content();
        AddToClassList(ShownClassName);
        return true;
    }

    private System.Func<string> content;

    /// <summary>
    /// Writes the shown hint's text again
    /// </summary>
    public void Refresh()
    {
        if (Current != null && content != null) text = content();
    }

    /// <summary>
    /// Hides the hint shown, or only the one of <paramref name="id"/>
    /// </summary>
    public void Hide(string id = null)
    {
        if (Current == null || (id != null && id != Current)) return;
        Current = null;
        RemoveFromClassList(ShownClassName);
    }

    public static bool IsSeen(string id) => Prefs.GetInt(GamePrefs.HintPrefix + id, 0) == 1;

    /// <summary>
    /// The player did what the hint teaches without it: it won't be shown
    /// </summary>
    public static void MarkSeen(string id) => Prefs.SetInt(GamePrefs.HintPrefix + id, 1);

    /// <summary>
    /// The key or button of an action as the player reads it on the device played with, in bold (<see cref="GameInput.Glyph"/>)
    /// </summary>
    public static string Key(InputAction action) => $"<b>{GameInput.Glyph(action)}</b>";
}
