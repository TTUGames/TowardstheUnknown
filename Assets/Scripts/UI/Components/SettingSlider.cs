using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// The row of a setting changed by a slider (com.laconiq.uitk's <see cref="SliderRow"/>, bound by OptionsView): its name
/// from the UI string table, its slider and its value, with the classes of the options' rows (Common.uss)
/// </summary>
[UxmlElement]
public partial class SettingSlider : SliderRow
{
    private string textKey;

    public SettingSlider()
    {
        AddToClassList("setting");
        Slider.AddToClassList("setting-slider");
        Slider.fill = true;
        this.Q<Label>("value").AddToClassList("setting__value");
    }

    /// <summary>
    /// The entry of the UI string table naming the setting
    /// </summary>
    [UxmlAttribute]
    public string key { get => textKey; set => LocalizedText.Bind(this.Q<Label>("label"), textKey = value); }
}
