/// <summary>
/// Something that takes time or must happen in order, processed by the <c>ActionManager</c> queue
/// </summary>
public abstract class GameAction
{
    public bool isDone = false;
    public bool IsStarted { get; private set; }

    /// <summary>
    /// Called by the <c>ActionManager</c> once, when the action reaches the head of the queue
    /// </summary>
    public void Start() {
        IsStarted = true;
        OnStart();
    }

    /// <summary>
    /// Starts the action. Use it rather than the constructor for anything visible or timed.
    /// </summary>
    protected virtual void OnStart() { }

    /// <summary>
    /// Called every frame while the action is at the head of the queue, until <c>isDone</c> is set
    /// </summary>
    public virtual void Apply() { }
}

/// <summary>
/// An instant action: one call, done at once
/// </summary>
public class CallAction : GameAction
{
    private readonly System.Action call;

    public CallAction(System.Action call) => this.call = call;

    public override void Apply() {
        call();
        isDone = true;
    }
}

/// <summary>
/// A pause in the queue, in game seconds: the pause menu and the slow motions stretch it
/// </summary>
public class WaitAction : GameAction
{
    private float remaining;

    public WaitAction(float seconds) => remaining = seconds;

    public override void Apply() {
        remaining -= UnityEngine.Time.deltaTime;
        isDone = remaining <= 0;
    }
}

/// <summary>
/// Holds the queue until a condition holds, checked at each frame
/// </summary>
public class WaitUntilAction : GameAction
{
    private readonly System.Func<bool> condition;

    public WaitUntilAction(System.Func<bool> condition) => this.condition = condition;

    public override void Apply() => isDone = condition();
}
