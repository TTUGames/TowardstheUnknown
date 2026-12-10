using System.Collections.Generic;
using Laconiq.Input;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

/// <summary>
/// The controls page of the options, a <see cref="RebindView"/> of com.laconiq.input: a line per rebindable action, its
/// name on the left, its primary and secondary keys on the right. Clicking a key waits for a new one (Escape cancels);
/// two actions on the same key are flagged under their line. The overrides are saved in the settings file by the package
/// (<see cref="InputBindings"/>)
/// </summary>
public class ControlsPage
{
    // A label holding an argument is written "key:argument" (the artifacts' number)
    private const char ArgumentSeparator = ':';

    private static readonly (string action, string label, bool mouseButtons)[] Rows =
    {
        ("Gameplay/EndTurn", "ControlsEndTurn", false),
        ("Menus/ToggleInventory", "ControlsInventory", false),
        ("Inventory/Rotate", "ControlsRotate", true),
        ("Gameplay/Skill1", "ControlsArtifact:1", false),
        ("Gameplay/Skill2", "ControlsArtifact:2", false),
        ("Gameplay/Skill3", "ControlsArtifact:3", false),
        ("Gameplay/Skill4", "ControlsArtifact:4", false),
        ("Gameplay/Skill5", "ControlsArtifact:5", false),
        ("Gameplay/Skill6", "ControlsArtifact:6", false),
        ("Gameplay/Skill7", "ControlsArtifact:7", false),
        ("Gameplay/Skill8", "ControlsArtifact:8", false),
        ("Gameplay/Skill9", "ControlsArtifact:9", false),
        ("Gameplay/Skill0", "ControlsArtifact:10", false),
        ("Menus/PreviousPage", "ControlsPreviousPage", false),
        ("Menus/NextPage", "ControlsNextPage", false),
        ("Menus/Back", "ControlsBack", false),
        ("Menus/SwitchEdition", "ControlsSwitchEdition", false),
    };

    // The view's own texts (RebindView's rebind.* keys) in the UI string table
    private static readonly Dictionary<string, string> Texts = new()
    {
        { RebindView.HintText, "ControlsHint" },
        { RebindView.ListeningText, "ControlsListening" },
        { RebindView.PressText, "ControlsPressKey" },
        { RebindView.ResetText, "OptionsResetToDefault" },
        { RebindView.ConflictText, "ControlsConflict" },
    };

    private readonly VisualElement page;
    private RebindView view;

    public ControlsPage(VisualElement page)
    {
        this.page = page;
        page.RegisterCallback<DetachFromPanelEvent>(_ => Cancel());
    }

    /// <summary>
    /// Shows each action's keys as they are now, in the language chosen
    /// </summary>
    public void Refresh()
    {
        if (view == null)
        {
            view = new RebindView(page, CreateLayout())
            {
                Translate = Translate,
                CreateButton = () => new SlantedButton { corners = Corners.TopLeft | Corners.BottomRight },
                ConfigureKey = button =>
                {
                    button.AddToClassList("outline-button");
                    button.AddToClassList("panel");
                },
            };
            // The game is played with the keyboard and the mouse: their keys, even if a gamepad was touched last
            view.Show(InputScheme.KeyboardMouse);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            page.RegisterCallback<DetachFromPanelEvent>(_ => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged);
        }
        else view.Refresh();
    }

    /// <summary>
    /// Gives back the default keys
    /// </summary>
    public void ResetToDefault()
    {
        Cancel();
        InputBindings.ResetAll();
    }

    /// <summary>
    /// Stops waiting for a key, the page left or the options closed
    /// </summary>
    public void Cancel() => Rebinder.Cancel();

    private void OnLocaleChanged(Locale locale)
    {
        if (!Rebinder.IsListening) view.Refresh();
    }

    private static RebindLayout CreateLayout()
    {
        var layout = ScriptableObject.CreateInstance<RebindLayout>();
        layout.name = "Controls";
        layout.hideFlags = HideFlags.HideAndDontSave;
        layout.slots = 2;
        foreach (var (action, label, mouseButtons) in Rows)
            layout.rows.Add(new RebindLayout.Row { action = action, label = label, devices = RebindLayout.Devices.KeyboardMouse, allowMouseButtons = mouseButtons });
        // Escape closes the options: the menus' keys wait while a key is awaited
        layout.suspendedMaps.Add("Menus");
        // Every map but the debug's listens at once: a key shared by two of them is flagged
        layout.alwaysActiveMaps.AddRange(new[] { "Gameplay", "Inventory", "Menus" });
        return layout;
    }

    private static string Translate(string key)
    {
        if (Texts.TryGetValue(key, out string text)) return Localization.UI(text);
        if (key.StartsWith("rebind.")) return null;
        int separator = key.IndexOf(ArgumentSeparator);
        return separator < 0 ? Localization.UI(key) : Localization.UI(key[..separator], int.Parse(key[(separator + 1)..]));
    }
}
