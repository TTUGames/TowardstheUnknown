using Laconiq.UITK;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A screen wipe in the game's 45° shape language: horizontal bands cut at 45° (parallelograms) sweep across the
/// element from left to right to cover it, one after the other, then sweep out on the right to reveal it again.
/// <see cref="Cover"/> and <see cref="Reveal"/> end on the exact covered and hidden states; the element blocks the
/// pointer while it is shown and is not displayed once revealed. <see cref="Covering"/> and <see cref="Revealing"/> tell a sweep
/// starting, for its sound (not a cut's).
/// USS sets its look with custom properties: --fill-color (the bands), --wipe-duration (each way, in seconds), and
/// --wipe-plain (1: the whole element fades in and out linearly instead, the original release's fade).
/// The slanted-wipe class of Common.uss fills its parent with them
/// </summary>
[UxmlElement]
public partial class SlantedWipe : VisualElement
{
    private enum Phase { Hidden, Covering, Covered, Revealing }

    // The start delay of each band, as a rank: a comb rather than one straight diagonal
    private static readonly int[] bandOrder = { 2, 0, 3, 1, 4 };
    // Share of the duration spread over the band delays; each band sweeps during the rest
    private const float Stagger = 0.35f;
    // The bands overlap by this much in height, so that no line of the game shows between two covering bands
    private const float BandOverlap = 1;
    private const float DefaultDuration = 0.4f;
    // The frames that load a room or a scene are long: their duration is capped so that the sweep doesn't skip half its way
    private const float MaxFrameDuration = 1f / 30f;

    private static readonly CustomStyleProperty<Color> fillColorProperty = new("--fill-color");
    // A time ("0.4s", "400ms"): USS gives a custom property holding a time as text only
    private static readonly CustomStyleProperty<string> durationProperty = new("--wipe-duration");
    private static readonly CustomStyleProperty<float> plainProperty = new("--wipe-plain");

    private Color fillColor = Color.black;
    private float duration = DefaultDuration;
    private bool plain;

    private Phase phase = Phase.Hidden;
    // Progress of the current phase, from 0 to 1
    private float progress;
    // The polygon being drawn, reused: a sweep draws its bands every frame
    private readonly Vector2[] quad = new Vector2[4];

    public SlantedWipe()
    {
        pickingMode = PickingMode.Position;
        style.display = DisplayStyle.None;
        generateVisualContent += Draw;
        RegisterCallback<CustomStyleResolvedEvent>(_ => ReadStyle());
    }

    /// <summary>
    /// Seconds each way, from --wipe-duration
    /// </summary>
    public float Duration => duration;

    /// <summary>
    /// Covers and reveals at once: a cut
    /// </summary>
    public bool Instant { get; set; }

    /// <summary>
    /// The bands cover the element, or sweep in to cover it
    /// </summary>
    public bool IsCovered => phase is Phase.Covered or Phase.Covering;

    /// <summary>
    /// The bands start sweeping in, not <see cref="Instant"/>
    /// </summary>
    public event System.Action Covering;

    /// <summary>
    /// The bands start sweeping out, not <see cref="Instant"/>
    /// </summary>
    public event System.Action Revealing;

    /// <summary>
    /// Sweeps the bands in until they cover the element, in game time or <paramref name="unscaledTime"/>
    /// </summary>
    public IEnumerator Cover(bool unscaledTime = false)
    {
        if (phase == Phase.Covered) yield break;
        SetState(Phase.Covering, 0);
        if (!Instant) Covering?.Invoke();
        yield return Run(unscaledTime);
        SetState(Phase.Covered, 1);
    }

    /// <summary>
    /// Sweeps the bands out until the element is revealed and hidden, in game time or <paramref name="unscaledTime"/>
    /// </summary>
    public IEnumerator Reveal(bool unscaledTime = false)
    {
        if (phase == Phase.Hidden) yield break;
        SetState(Phase.Revealing, 0);
        if (!Instant) Revealing?.Invoke();
        yield return Run(unscaledTime);
        SetState(Phase.Hidden, 0);
    }

    private IEnumerator Run(bool unscaledTime)
    {
        if (Instant) SetState(phase, 1);
        while (progress < 1)
        {
            yield return null;
            float deltaTime = Mathf.Min(unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime, MaxFrameDuration);
            SetState(phase, duration > 0 ? progress + deltaTime / duration : 1);
        }
    }

    private void SetState(Phase newPhase, float newProgress)
    {
        phase = newPhase;
        progress = Mathf.Clamp01(newProgress);
        style.display = phase == Phase.Hidden ? DisplayStyle.None : DisplayStyle.Flex;
        MarkDirtyRepaint();
    }

    private void ReadStyle()
    {
        ICustomStyle custom = customStyle;
        if (custom.TryGetValue(fillColorProperty, out Color fill)) fillColor = fill;
        duration = custom.TryGetSeconds(durationProperty, out float seconds) ? seconds : DefaultDuration;
        plain = custom.TryGetValue(plainProperty, out float plainValue) && plainValue > 0;
        MarkDirtyRepaint();
    }

    // The sweep of a band, delayed by its rank, eased in and out
    private float BandProgress(int band)
    {
        float delay = Stagger * bandOrder[band] / (bandOrder.Length - 1);
        float t = Mathf.Clamp01((progress - delay) / (1 - Stagger));
        return t * t * (3 - 2 * t);
    }

    private void Draw(MeshGenerationContext context)
    {
        Rect rect = contentRect;
        if (phase == Phase.Hidden || rect.width <= 0 || rect.height <= 0) return;
        Painter2D painter = context.painter2D;
        if (phase == Phase.Covered || plain)
        {
            Color fill = fillColor;
            if (phase == Phase.Covering) fill.a *= progress;
            else if (phase == Phase.Revealing) fill.a *= 1 - progress;
            FillQuad(painter, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), fill);
            return;
        }

        int count = bandOrder.Length;
        float height = rect.height / count;
        // The edges are cut at 45°: an edge goes back by the band's height from its top to its bottom
        float slant = height + BandOverlap;
        // The distance a top corner travels for the band to go from out on the left to out on the right
        float travel = rect.width + slant;
        for (int i = 0; i < count; i++)
        {
            float top = rect.yMin + i * height;
            float bottom = Mathf.Min(top + slant, rect.yMax);
            float edgeSlant = bottom - top;
            float sweep = BandProgress(i) * travel;
            // The top corners of the band's back and front edges
            float back = phase == Phase.Covering ? rect.xMin : rect.xMin + sweep;
            float front = phase == Phase.Covering ? rect.xMin + sweep : rect.xMin + travel;
            if (front <= back) continue;
            FillQuad(painter, new Vector2(back, top), new Vector2(front, top),
                new Vector2(front - edgeSlant, bottom), new Vector2(back - edgeSlant, bottom), fillColor);
        }
    }

    private void FillQuad(Painter2D painter, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        quad[0] = a;
        quad[1] = b;
        quad[2] = c;
        quad[3] = d;
        painter.FillPolygon(quad, color);
    }
}
