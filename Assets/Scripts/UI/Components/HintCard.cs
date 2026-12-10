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
    private const string KeyboardPrefix = "<Keyboard>/";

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
    public bool TryShow(string id, string textKey, params object[] args)
    {
        if (!Edition.Profile.hints || IsSeen(id)) return false;
        MarkSeen(id);
        Current = id;
        text = string.Format(Localization.UI(textKey), args);
        AddToClassList(ShownClassName);
        return true;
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
    /// The key of an action as the player reads it, in bold: its first keyboard binding, or its first binding
    /// </summary>
    public static string Key(InputAction action)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (binding.isComposite || binding.isPartOfComposite || !binding.effectivePath.StartsWith(KeyboardPrefix)) continue;
            // Named in the player's language, a digit as printed on the key in every layout (KeyNames, KeyLabels)
            return $"<b>{KeyNames.ForBinding(action, i)}</b>";
        }
        return $"<b>{KeyNames.ForBinding(action, 0)}</b>";
    }
}
