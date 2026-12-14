using Laconiq.UITK;
using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

/// <summary>
/// A card at the screen's right names each first discovery of the <see cref="Discoveries"/>, new in the journal: an enemy met,
/// an artifact held. Several wait their turn; the card waits for the room wipe to reveal the room. Only in an edition with
/// <see cref="EditionProfile.discoveryToasts"/>: the original had no journal
/// </summary>
public class DiscoveryToast : IDisposable
{
    private const string ShownClassName = "discovery-toast--shown";
    // How long a card stays (--show-duration of .discovery-toast), then fades (--hide-duration)
    private static readonly CustomStyleProperty<string> showDurationProperty = new("--show-duration");
    private static readonly CustomStyleProperty<string> hideDurationProperty = new("--hide-duration");

    private readonly VisualElement card;
    private readonly Label title;
    private readonly Label text;
    private readonly SlantedWipe wipe;
    private readonly Queue<(string id, bool enemy)> queue = new();
    private bool covered;
    private bool showing;

    public DiscoveryToast(VisualElement card, SlantedWipe wipe)
    {
        this.card = card;
        this.wipe = wipe;
        title = card.Q<Label>("DiscoveryTitle");
        text = card.Q<Label>("DiscoveryName");
        Discoveries.Discovered += OnDiscovered;
        wipe.Covering += OnCovering;
        wipe.Revealing += OnRevealing;
    }

    public void Dispose()
    {
        Discoveries.Discovered -= OnDiscovered;
        wipe.Covering -= OnCovering;
        wipe.Revealing -= OnRevealing;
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
