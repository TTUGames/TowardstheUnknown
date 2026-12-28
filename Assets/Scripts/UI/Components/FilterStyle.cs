using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// The animated filter of an element (<see cref="ArtifactPiece"/>, the parts of a <see cref="HealthBar"/>), set many times a
/// second without allocating: it keeps two lists and alternates them, since UI Toolkit compares a style list by reference
/// (the same list changed would not be redrawn). <see cref="Run"/> redraws it about 30 times a second
/// </summary>
public class FilterStyle
{
    private const long Interval = 33;
    // 0 (the Classic edition's style) leaves the animated filters out; read on the element whose rule sets it
    private static readonly CustomStyleProperty<float> effectsProperty = new("--ui-effects");

    private readonly VisualElement element;
    private readonly List<FilterFunction>[] lists = { new(1), new(1) };
    private int index;

    public FilterStyle(VisualElement element) => this.element = element;

    /// <summary>
    /// Calls <paramref name="animate"/> about 30 times a second while <paramref name="owner"/> is shown, and in its scroll view's
    /// viewport if it is in one (the journal's lists hold dozens of pieces; the time picks the
    /// animation up where it would have been), unless its style sets <c>--ui-effects</c> to 0: the schedule then stops and
    /// the <paramref name="filters"/> are left out
    /// </summary>
    public static void Run(VisualElement owner, Action animate, params FilterStyle[] filters)
    {
        ScrollView scroll = null;
        owner.RegisterCallback<AttachToPanelEvent>(_ => scroll = owner.GetFirstAncestorOfType<ScrollView>());
        IVisualElementScheduledItem tick = owner.schedule.Execute(() => {
            if (owner.IsShown() && (scroll == null || scroll.contentViewport.worldBound.Overlaps(owner.worldBound))) animate();
        }).Every(Interval);
        owner.RegisterCallback<CustomStyleResolvedEvent>(_ => {
            if (!owner.customStyle.TryGetValue(effectsProperty, out float effects) || effects > 0)
            {
                tick.Resume();
                return;
            }
            tick.Pause();
            foreach (FilterStyle filter in filters) filter.Clear();
        });
    }

    /// <summary>
    /// Draws the element through the filter, given its three parameters then the time: each call redraws it
    /// </summary>
    public void Animate(FilterFunctionDefinition effect, FilterParameter first, FilterParameter second, FilterParameter third)
    {
        var function = new FilterFunction(effect);
        function.AddParameter(first);
        function.AddParameter(second);
        function.AddParameter(third);
        function.AddParameter(new FilterParameter(Time.unscaledTime % 1000));
        index ^= 1;
        List<FilterFunction> list = lists[index];
        list.Clear();
        list.Add(function);
        element.style.filter = new StyleList<FilterFunction>(list);
    }

    /// <summary>
    /// Leaves the filter out (the Classic edition's style)
    /// </summary>
    public void Clear()
    {
        if (element.style.filter.keyword != StyleKeyword.Null) element.style.filter = StyleKeyword.Null;
    }
}
