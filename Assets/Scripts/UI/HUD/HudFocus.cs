using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// The gamepad's focus on the HUD: <c>FocusHud</c> (the directional pad) takes it and moves it between the elements
/// showing a tooltip (<see cref="FocusableClassName"/>, set by <see cref="HudTooltip.Register"/>: the skills, the health,
/// the energy, the status effects, the timeline), each hovered as the pointer hovers it, so that its tooltip, its sound
/// and the timeline's pointing at the board follow. <c>Select</c> submits the focused element (a skill aims with its
/// artifact; on a timeline item the board clicks the entity's tile, as a click on it does). The stick, <c>Cancel</c>,
/// the mouse or a menu give the pointer back to the board, which has none meanwhile (<see cref="BoardPointer.HeldByUI"/>)
/// </summary>
public class HudFocus : IDisposable
{
    public const string FocusableClassName = "hud-focusable";
    private const string FrameClassName = "hud-focus";
    // Around the focused element, in points
    private const float FramePadding = 5;
    // The frame follows its element, which moves (the skills pop, the timeline slides), every so many milliseconds
    private const long FollowInterval = 50;
    // Added to the score of an element out of the focused one's row or column: more than the HUD is wide
    private const float AsideScore = 100000;

    private readonly VisualElement root;
    private readonly VisualElement frame = new() { pickingMode = PickingMode.Ignore };
    private readonly IVisualElementScheduledItem follow;
    private VisualElement focused;

    public HudFocus(VisualElement root)
    {
        this.root = root;
        frame.AddToClassList(FrameClassName);
        follow = frame.schedule.Execute(Follow).Every(FollowInterval);
        follow.Pause();
        Controls.GameplayActions gameplay = GameInput.Controls.Gameplay;
        gameplay.FocusHud.performed += OnFocusHud;
        gameplay.MoveCursor.performed += OnLeave;
        gameplay.Cancel.performed += OnLeave;
        gameplay.Select.performed += OnSelect;
        GameInput.ModeChanged += OnModeChanged;
    }

    public void Dispose()
    {
        Controls.GameplayActions gameplay = GameInput.Controls.Gameplay;
        gameplay.FocusHud.performed -= OnFocusHud;
        gameplay.MoveCursor.performed -= OnLeave;
        gameplay.Cancel.performed -= OnLeave;
        gameplay.Select.performed -= OnSelect;
        GameInput.ModeChanged -= OnModeChanged;
        BoardPointer.HeldByUI = false;
    }

    /// <summary>
    /// Gives the pointer back to the board: a menu opens over the HUD
    /// </summary>
    public void Leave() => Focus(null);

    private void OnLeave(InputAction.CallbackContext context) => Leave();

    private void OnModeChanged(InputMode mode)
    {
        if (mode != InputMode.Pad) Leave();
    }

    // The first press takes the focus, on the skill aimed with or the first one; the next ones move it
    private void OnFocusHud(InputAction.CallbackContext context)
    {
        if (GameScene.IsGameplayBlocked) return;
        Vector2 pad = context.ReadValue<Vector2>();
        if (pad.sqrMagnitude < 0.25f) return;
        List<VisualElement> elements = root.Query(className: FocusableClassName).Where(IsFocusable).ToList();
        if (elements.Count == 0) return;
        if (focused == null || focused.panel == null)
        {
            Focus(elements.Find(element => element is SkillSlot && element.ClassListContains("selected")) ?? elements.Find(element => element is SkillSlot) ?? elements[0]);
            return;
        }
        // Panel coordinates go down
        Vector2 along = Mathf.Abs(pad.x) >= Mathf.Abs(pad.y) ? new Vector2(Mathf.Sign(pad.x), 0) : new Vector2(0, -Mathf.Sign(pad.y));
        Rect from = focused.worldBound;
        float best = Mathf.Infinity;
        VisualElement next = null;
        foreach (VisualElement element in elements)
        {
            if (element == focused) continue;
            Rect to = element.worldBound;
            Vector2 delta = to.center - from.center;
            float distance = Vector2.Dot(delta, along);
            if (distance < 1f) continue;
            // An element on the same row (or column, moving up or down) comes before any other, the nearest first; the
            // others count the further the more aside they are
            bool aligned = along.x != 0 ? to.yMin < from.yMax && to.yMax > from.yMin : to.xMin < from.xMax && to.xMax > from.xMin;
            float score = aligned ? distance : AsideScore + distance + (delta - along * distance).magnitude * 2f;
            if (score >= best) continue;
            best = score;
            next = element;
        }
        if (next != null) Focus(next);
    }

    // Drawn, and not faded out: a status effect the player doesn't have stays in the layout, transparent
    private static bool IsFocusable(VisualElement element) =>
        element.IsShown() && element.worldBound.width > 0 && element.resolvedStyle.opacity > 0.01f;

    // Submits the focused element, then gives the stick back to the board for a skill: its artifact aims there
    private void OnSelect(InputAction.CallbackContext context)
    {
        if (focused == null || context.control.device is not Gamepad) return;
        using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = focused;
            focused.SendEvent(submit);
        }
        if (focused is SkillSlot) Leave();
    }

    // The element left and the one focused get the pointer's leave and enter events: they answer as to a hover
    private void Focus(VisualElement element)
    {
        if (element == focused) return;
        if (focused != null && focused.panel != null)
            using (PointerLeaveEvent leave = PointerLeaveEvent.GetPooled())
            {
                leave.target = focused;
                focused.SendEvent(leave);
            }
        focused = element;
        BoardPointer.HeldByUI = element != null;
        if (element == null)
        {
            follow.Pause();
            frame.RemoveFromHierarchy();
            return;
        }
        using (PointerEnterEvent enter = PointerEnterEvent.GetPooled())
        {
            enter.target = element;
            element.SendEvent(enter);
        }
        root.Add(frame);
        Follow();
        follow.Resume();
    }

    // The frame around its element; an element removed (the skills rebuilt, an entity dead) loses the focus
    private void Follow()
    {
        if (focused == null) return;
        if (focused.panel == null || !focused.IsShown())
        {
            Leave();
            return;
        }
        Rect bounds = root.WorldToLocal(focused.worldBound);
        frame.style.left = bounds.xMin - FramePadding;
        frame.style.top = bounds.yMin - FramePadding;
        frame.style.width = bounds.width + FramePadding * 2;
        frame.style.height = bounds.height + FramePadding * 2;
    }
}
