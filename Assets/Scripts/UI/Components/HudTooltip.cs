using System;
using System.Globalization;
using System.Linq;
using Laconiq.UITK;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The HUD's tooltips: com.laconiq.uitk's <see cref="SharedTooltip"/> (registered elements, delay, nesting, placement,
/// blocking) in the game's slanted shape (<see cref="CutShape"/>, as a <see cref="SlantedLabel"/>), with the stat colors
/// and sizes its texts read from its own style. Its delay is scaled by the player's setting
/// (<see cref="GameSettings.TooltipDelay"/>, through <see cref="SharedTooltip.DelayScale"/>)
/// </summary>
[UxmlElement]
public partial class HudTooltip : SharedTooltip
{
    private static readonly CustomStyleProperty<Color> statColorProperty = new("--tooltip-stat-color");

    /// <summary>
    /// The sizes of the original's infobox (TimelinePanel), in points, set on the tooltip by the Classic's style:
    /// its title, its stat lines and their spacing
    /// </summary>
    public static readonly CustomStyleProperty<float> TitleSize = new("--tooltip-title-size");
    public static readonly CustomStyleProperty<float> StatSize = new("--tooltip-stat-size");
    public static readonly CustomStyleProperty<float> StatLineHeight = new("--tooltip-stat-line-height");

    /// <summary>
    /// The colors of the stats in a tooltip's text (<see cref="Tint"/>), set on the tooltip itself
    /// </summary>
    public static readonly CustomStyleProperty<Color> HealthColor = new("--tooltip-health-color");
    public static readonly CustomStyleProperty<Color> ArmorColor = new("--tooltip-armor-color");
    public static readonly CustomStyleProperty<Color> EnergyColor = new("--tooltip-energy-color");
    public static readonly CustomStyleProperty<Color> MovementColor = new("--tooltip-movement-color");
    // A value raised or lowered by a status (the skills' damage under AttackUp or AttackDown)
    public static readonly CustomStyleProperty<Color> BuffColor = new("--tooltip-buff-color");
    public static readonly CustomStyleProperty<Color> DebuffColor = new("--tooltip-debuff-color");

    private readonly CutShape shape;
    private Color? statColor;

    // The package keeps the scale from one Play session to the next: set again at each, before the HUD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure() => DelayScale = () => GameSettings.TooltipDelay;

    [UxmlAttribute]
    public Corners corners { get => shape.Corners; set => shape.Corners = value; }

    [UxmlAttribute]
    public Corners dots { get => shape.Dots; set => shape.Dots = value; }

    /// <summary>
    /// The color of a text's secondary lines: <c>--tooltip-stat-color</c>, set on the tooltip itself (customStyle doesn't
    /// see the inherited ones), or else the text's color
    /// </summary>
    public Color StatColor => statColor ?? resolvedStyle.color;

    public HudTooltip()
    {
        shape = new CutShape(this);
        RegisterCallback<CustomStyleResolvedEvent>(_ =>
            statColor = customStyle.TryGetValue(statColorProperty, out Color color) ? color : (Color?)null);
    }

    /// <summary>
    /// Registers an element as <see cref="SharedTooltip.Register"/> does; the gamepad's focus goes over it (<see cref="HudFocus"/>)
    /// </summary>
    public new void Register(VisualElement target, Func<string> text, Placement placement = Placement.Above, Func<long> delay = null)
    {
        target.AddToClassList(HudFocus.FocusableClassName);
        base.Register(target, text, placement, delay);
    }

    /// <summary>
    /// <paramref name="text"/> in the stat color <paramref name="color"/> of this tooltip, or as it is if the tooltip
    /// has none
    /// </summary>
    public string Tint(string text, CustomStyleProperty<Color> color) =>
        customStyle.TryGetValue(color, out Color value) ? $"<color=#{ColorUtility.ToHtmlStringRGBA(value)}>{text}</color>" : text;

    /// <summary>
    /// <paramref name="text"/> in a rich text <paramref name="tag"/> (size, line-height) set to the value of
    /// <paramref name="property"/> on this tooltip followed by <paramref name="unit"/>, or as it is if the tooltip has none
    /// </summary>
    public string Wrap(string text, string tag, CustomStyleProperty<float> property, string unit = "") =>
        customStyle.TryGetValue(property, out float value)
            ? $"<{tag}={value.ToString(CultureInfo.InvariantCulture)}{unit}>{text}</{tag}>"
            : text;

    /// <summary>
    /// The entity's status effects with their remaining turns, on one line; empty without any
    /// </summary>
    public static string StatusLine(EntityStats stats) =>
        string.Join("   ", stats.StatusEffects.Select(status => $"{Localization.UI("Status" + status.Data.name)} ({status.Duration})"));
}
