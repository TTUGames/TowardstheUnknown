using Laconiq.Input;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// Names the keys in the player's language for com.laconiq.input (<see cref="KeyNames"/>): the entries <c>key.space</c>,
/// <c>key.mouse.rightButton</c>… of the UI string table. A key without an entry keeps the package's name (the letters as
/// printed on the keyboard in use, the digits, F1 to F12)
/// </summary>
public sealed class KeyLabels : IKeyLabelProvider
{
    // After the package forgets the provider of the previous Play session (SubsystemRegistration)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => KeyNames.LabelProvider = new KeyLabels();

    public bool TryGetLabel(string key, out string label)
    {
        StringTable table = LocalizationSettings.StringDatabase.GetTable(Localization.UITable);
        label = table != null ? table.GetEntry(key)?.GetLocalizedString() : null;
        return !string.IsNullOrEmpty(label);
    }
}
