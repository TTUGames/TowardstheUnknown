using Laconiq.UITK;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A card at the screen's right names each first discovery of the <see cref="Discoveries"/>, new in the journal: an enemy met,
/// an artifact held. Several wait their turn; the card waits for the room wipe to reveal the room. It is taken out of the HUD
/// into a document of its own above the menus: an artifact is mostly found in a chest, under the open inventory. Only in an edition with
/// <see cref="EditionProfile.discoveryToasts"/>: the original had no journal
/// </summary>
public class DiscoveryToast : IDisposable
{
    private const string ShownClassName = "discovery-toast--shown";
    // How long a card stays (--show-duration of .discovery-toast), then fades (--hide-duration)
    private static readonly CustomStyleProperty<string> showDurationProperty = new("--show-duration");
    private static readonly CustomStyleProperty<string> hideDurationProperty = new("--hide-duration");

    // Above the results and the pause (UI.prefab), under the edition's toast and the scene's wipe
    private const float SortingOrder = 3;

    private readonly VisualElement card;
    private GameObject layer;
    private bool disposed;
    private readonly Label title;
    private readonly Label text;
    private readonly SlantedWipe wipe;
    private readonly Queue<(string id, bool enemy)> queue = new();
    private bool covered;
    private bool showing;

    public DiscoveryToast(VisualElement card, SlantedWipe wipe, PanelRenderer hud, UISounds sounds)
    {
        this.card = card;
        this.wipe = wipe;
        title = card.Q<Label>("DiscoveryTitle");
        text = card.Q<Label>("DiscoveryName");
        // Not while the HUD is built: no panel can be added while Unity hands over the roots of the others
        card.schedule.Execute(() => MoveAbove(hud, sounds));
        Discoveries.Discovered += OnDiscovered;
        wipe.Covering += OnCovering;
        wipe.Revealing += OnRevealing;
    }

    // Takes the card out of the HUD into its own panel, above the menus
    private void MoveAbove(PanelRenderer hud, UISounds sounds)
    {
        if (disposed || layer != null) return;
        // Inactive until configured: the panel component joins its panel in OnEnable
        layer = new GameObject(nameof(DiscoveryToast));
        layer.SetActive(false);
        layer.transform.SetParent(hud.transform.parent, false);
        Component panel = PanelRoot.Add(layer, hud.panelSettings, SortingOrder);
        layer.SetActive(true);
        PanelScreen.OnBuilt(panel, root => {
            root.pickingMode = PickingMode.Ignore;
            var area = new VisualElement { pickingMode = PickingMode.Ignore };
            area.AddToClassList("stretch");
            area.Add(card);
            root.Add(area);
            MenuScreen.Setup(area, layer, sounds, originalSounds: false);
        });
    }

    public void Dispose()
    {
        disposed = true;
        Discoveries.Discovered -= OnDiscovered;
        wipe.Covering -= OnCovering;
        wipe.Revealing -= OnRevealing;
        if (layer != null) UnityEngine.Object.Destroy(layer);
    }

    private void OnCovering() => covered = true;

    private void OnRevealing()
    {
        covered = false;
        Next();
    }

    private void OnDiscovered(string id, bool enemy)
    {
        if (!Edition.Profile.discoveryToasts) return;
        queue.Enqueue((id, enemy));
        Next();
    }

    private void Next()
    {
        if (showing || covered || queue.Count == 0) return;
        (string id, bool enemy) = queue.Dequeue();
        showing = true;
        title.text = Localization.UI(enemy ? "DiscoveryEnemy" : "DiscoveryArtifact");
        text.text = enemy ? Localization.Entity(id) : Localization.Artifact(id, "Title");
        card.AddToClassList(ShownClassName);
        long show = card.customStyle.Milliseconds(showDurationProperty, 3000);
        long hide = card.customStyle.Milliseconds(hideDurationProperty, 500);
        card.schedule.Execute(() => card.RemoveFromClassList(ShownClassName)).StartingIn(show);
        card.schedule.Execute(() => {
            showing = false;
            Next();
        }).StartingIn(show + hide);
    }
}
