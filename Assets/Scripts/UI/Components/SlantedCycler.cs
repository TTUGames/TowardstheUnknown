using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// A setting's choice (com.laconiq.uitk's <see cref="OptionCycler"/>) looking like a <see cref="SlantedButton"/>: a click
/// or a submit goes to the next value, back to the first after the last; left and right step through them on the keyboard
/// and the gamepad. Its label and its arrows are hidden (Common.uss): the setting's name is on its row
/// </summary>
[UxmlElement]
public partial class SlantedCycler : OptionCycler
{
    private readonly CutShape shape;

    public SlantedCycler()
    {
        shape = new CutShape(this);
        AddToClassList("slanted-button");
        AddToClassList("slanted-cycler");
        // The whole control is the button, for the pointer's events and the pressed look
        foreach (VisualElement child in Children()) child.pickingMode = PickingMode.Ignore;
        this.AddManipulator(new Clickable(() => Adjust(1)));
    }

    [UxmlAttribute]
    public Corners corners { get => shape.Corners; set => shape.Corners = value; }
}
