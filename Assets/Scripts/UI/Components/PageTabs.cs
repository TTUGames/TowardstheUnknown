using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Laconiq.Input;

/// <summary>
/// Tabs over pages, as the options' and the journal's: a click on a tab, a page key (Menus.PreviousPage, NextPage, written on
/// each side of the tabs and clickable) or <see cref="Show"/> shows its page. A page turned keeps the scroll of the one left,
/// fades in (the page--turning class, which the Classic's sheet and the reduced animations leave still) and plays
/// <see cref="Turned"/>'s listeners, the screen's sound; the focus moved into a scrolled page brings it into view
/// </summary>
public class PageTabs
{
    public const string SelectedClassName = "options-tab--selected";
    private const string TurningClassName = "page--turning";

    private readonly IReadOnlyList<Button> tabs;
    private readonly IReadOnlyList<VisualElement> pages;
    private readonly Vector2[] offsets;
    private readonly Label previousKey, nextKey;
    private bool listening;

    /// <summary>
    /// The page shown, -1 before the first
    /// </summary>
    public int Shown { get; private set; } = -1;

    /// <summary>
    /// A page turned by the player (a tab, a key), not by the code: its index
    /// </summary>
    public event Action<int> Turned;

    /// <param name="previousKey">The label left of the tabs, written with the previous page's key; null for none</param>
    public PageTabs(IReadOnlyList<Button> tabs, IReadOnlyList<VisualElement> pages, Label previousKey = null, Label nextKey = null)
    {
        this.tabs = tabs;
        this.pages = pages;
        this.previousKey = previousKey;
        this.nextKey = nextKey;
        offsets = new Vector2[pages.Count];
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            tabs[i].clicked += () => Turn(index);
        }
        foreach (VisualElement page in pages)
            if (page is ScrollView scroll)
                scroll.RegisterCallback<FocusInEvent>(evt => {
                    if (evt.target is VisualElement focused && scroll.contentContainer.Contains(focused)) scroll.ScrollTo(focused);
                });
        previousKey?.RegisterCallback<ClickEvent>(_ => Step(-1));
        nextKey?.RegisterCallback<ClickEvent>(_ => Step(1));
        WriteKeys();
    }

    // The page keys as bound now: the controls page rebinds them
    private void WriteKeys()
    {
        if (previousKey != null) previousKey.text = $"‹ {KeyNames.ForBinding(GameInput.Controls.Menus.PreviousPage, 0)}";
        if (nextKey != null) nextKey.text = $"{KeyNames.ForBinding(GameInput.Controls.Menus.NextPage, 0)} ›";
    }

    /// <summary>
    /// Listens to the page keys while the pages are shown
    /// </summary>
    public void Listen(bool listen)
    {
        if (listen == listening) return;
        listening = listen;
        var menus = GameInput.Controls.Menus;
        if (listen)
        {
            WriteKeys();
            menus.PreviousPage.performed += OnPreviousPage;
            menus.NextPage.performed += OnNextPage;
        }
        else
        {
            menus.PreviousPage.performed -= OnPreviousPage;
            menus.NextPage.performed -= OnNextPage;
        }
    }

    private void OnPreviousPage(InputAction.CallbackContext context) => Step(-1);

    private void OnNextPage(InputAction.CallbackContext context) => Step(1);

    // To the next or previous page, the last one coming back to the first
    private void Step(int step) => Turn((Shown + step + pages.Count) % pages.Count);

    private void Turn(int index)
    {
        if (index == Shown) return;
        Show(index);
        Turned?.Invoke(index);
    }

    /// <summary>
    /// Shows a page, at the scroll it was left at
    /// </summary>
    public void Show(int index)
    {
        if (Shown >= 0 && pages[Shown] is ScrollView left) offsets[Shown] = left.scrollOffset;
        bool turned = Shown >= 0 && index != Shown;
        Shown = index;
        for (int i = 0; i < pages.Count; i++)
        {
            if (i < tabs.Count) tabs[i].EnableInClassList(SelectedClassName, i == index);
            pages[i].EnableInClassList("hidden", i != index);
        }
        VisualElement page = pages[index];
        // Once laid out: a page just shown has no size yet
        if (page is ScrollView scroll) scroll.schedule.Execute(() => scroll.scrollOffset = offsets[index]);
        if (!turned) return;
        page.AddToClassList(TurningClassName);
        page.schedule.Execute(() => page.RemoveFromClassList(TurningClassName)).StartingIn(16);
    }

    /// <summary>
    /// Forgets the pages' scroll: they open at the top again
    /// </summary>
    public void ResetScroll()
    {
        for (int i = 0; i < offsets.Length; i++) offsets[i] = Vector2.zero;
        if (Shown >= 0 && pages[Shown] is ScrollView scroll) scroll.scrollOffset = Vector2.zero;
    }
}
