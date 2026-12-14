using Laconiq.UITK;
using UnityEngine.UIElements;

/// <summary>
/// A button asking for a second click within its --confirm-duration (UssTime): in between, it reads its confirm key and
/// has the confirm class
/// </summary>
public class SecondClick
{
    private static readonly CustomStyleProperty<string> durationProperty = new("--confirm-duration");

    private readonly Button button;
    private readonly string confirmKey;
    private string key;
    private IVisualElementScheduledItem reset;

    /// <summary>
    /// The first click was made, the second one is awaited
    /// </summary>
    public bool Pending { get; private set; }

    /// <summary>
    /// The button's click asks for a second one, reading "Confirm?" in between (EditionProfile.confirmations): a reflex or
    /// stray click doesn't leave the run or the results
    /// </summary>
    /// <param name="confirmKey">What the second click reads, saying what it loses ("Abandon the run?")</param>
    public static void Guard(Button button, System.Action onConfirmed, string confirmKey = "MenuConfirm")
    {
        var confirm = new SecondClick(button, confirmKey);
        button.clicked += () => {
            if (!Edition.Profile.confirmations || confirm.Confirm()) onConfirmed();
        };
    }

    /// <param name="button">A button with a localized text key (<see cref="ILocalizedText"/>)</param>
    public SecondClick(Button button, string confirmKey)
    {
        this.button = button;
        this.confirmKey = confirmKey;
    }

    /// <summary>
    /// Asks for the second click until the delay ends
    /// </summary>
    public void Ask()
    {
        var text = (ILocalizedText)button;
        key = text.key;
        text.key = confirmKey;
        button.AddToClassList("confirm");
        Pending = true;
        reset = button.schedule.Execute(Cancel).StartingIn(button.customStyle.Milliseconds(durationProperty, 0));
    }

    /// <summary>
    /// Stops asking, the button reading its key again
    /// </summary>
    public void Cancel()
    {
        reset?.Pause();
        if (!Pending) return;
        Pending = false;
        button.RemoveFromClassList("confirm");
        ((ILocalizedText)button).key = key;
    }

    /// <summary>
    /// A click: true on the second one, asking for it otherwise
    /// </summary>
    public bool Confirm()
    {
        if (!Pending)
        {
            Ask();
            return false;
        }
        Cancel();
        return true;
    }
}
