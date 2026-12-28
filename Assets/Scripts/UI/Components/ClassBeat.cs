using System;
using UnityEngine.UIElements;
using Laconiq.Settings;

/// <summary>
/// A beat of the HUD: every interval, turns a class on then off (the end turn button, the lethal previews, the targeted
/// minimap room, the health an action would take). With the reduced animations (<see cref="ComfortSettings.ReducedMotion"/>)
/// it holds still instead, the class off, or on with <c>stillOn</c> (the end turn button stays lit)
/// </summary>
public sealed class ClassBeat
{
    private readonly VisualElement element;
    private readonly Action<bool> set;
    private readonly bool stillOn;
    private IVisualElementScheduledItem item;
    private bool running;
    private bool on;

    /// <param name="element">Schedules the beat</param>
    /// <param name="set">Puts the class on or off what beats</param>
    public ClassBeat(VisualElement element, Action<bool> set, bool stillOn = false)
    {
        this.element = element;
        this.set = set;
        this.stillOn = stillOn;
    }

    /// <summary>
    /// Beats every <paramref name="interval"/> milliseconds (the first start's) until <see cref="Stop"/>; already beating, it goes on
    /// </summary>
    public void Start(long interval)
    {
        if (item == null) item = element.schedule.Execute(Tick).Every(interval);
        else if (!running) item.Resume();
        running = true;
        // At once, a setting changed in the options not waiting for the next beat
        if (ComfortSettings.ReducedMotion) Apply(stillOn);
    }

    /// <summary>
    /// Stops beating, the class off
    /// </summary>
    public void Stop()
    {
        item?.Pause();
        running = false;
        Apply(false);
    }

    private void Tick() => Apply(ComfortSettings.ReducedMotion ? stillOn : !on);

    private void Apply(bool value)
    {
        on = value;
        set(value);
    }
}
