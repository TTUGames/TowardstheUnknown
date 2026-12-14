using System;
using UnityEngine;
using Laconiq.UITK;

/// <summary>
/// The HUD's sounds that follow the game rather than a button: the refusal when the player selects an artifact it can't cast
/// or clicks the board out of reach or range, and, in an edition with <see cref="EditionProfile.extraUISounds"/> (the
/// original's were silent), a soft tick when a click starts a move (<see cref="PlayerMove.MoveConfirmed"/>), a status
/// effect applied to any entity or wearing off and the room changes' wipe
/// </summary>
public class HudSounds : IDisposable
{
    private readonly PlayerTurn player;
    private readonly PlayerAttack attack;
    private readonly PlayerMove move;
    private readonly SlantedWipe wipe;
    private readonly GameObject soundEmitter;
    private readonly UISounds sounds;

    public HudSounds(PlayerTurn player, SlantedWipe wipe, GameObject soundEmitter, UISounds sounds)
    {
        this.player = player;
        attack = player.playerAttack;
        move = player.playerMove;
        this.wipe = wipe;
        this.soundEmitter = soundEmitter;
        this.sounds = sounds;
        player.ClickRefused += PlayRefused;
        attack.ArtifactRefused += OnArtifactRefused;
        move.MoveConfirmed += OnMoveConfirmed;
        GameEvents.StatusApplied += OnStatusApplied;
        GameEvents.StatusExpired += OnStatusExpired;
        wipe.Covering += OnWipeCovering;
        wipe.Revealing += OnWipeRevealing;
    }

    public void Dispose()
    {
        GameEvents.StatusApplied -= OnStatusApplied;
        GameEvents.StatusExpired -= OnStatusExpired;
        wipe.Covering -= OnWipeCovering;
        wipe.Revealing -= OnWipeRevealing;
        // The player can be destroyed first when the scene unloads, taking its events with it
        if (player != null) player.ClickRefused -= PlayRefused;
        if (attack != null) attack.ArtifactRefused -= OnArtifactRefused;
        if (move != null) move.MoveConfirmed -= OnMoveConfirmed;
    }

    private void OnArtifactRefused(Artifact artifact) => PlayRefused();

    // RefuseCombat in the rig; a field left empty stays silent
    private void PlayRefused()
    {
        if (sounds.refused.IsValid()) sounds.refused.Post(soundEmitter);
    }

    private void OnMoveConfirmed() => PlayExtra(sounds.moveConfirm);

    private void OnStatusApplied(EntityStats entity, StatusEffectData status) => PlayExtra(status.isBuff ? sounds.statusBuff : sounds.statusDebuff);

    // Several statuses wearing off together play one sound: the event's limit in Wwise
    private void OnStatusExpired(EntityStats entity, StatusEffectData status) => PlayExtra(sounds.statusExpired);

    private void OnWipeCovering() => PlayExtra(sounds.wipeCover);

    private void OnWipeRevealing() => PlayExtra(sounds.wipeReveal);

    private void PlayExtra(AK.Wwise.Event sound)
    {
        if (Edition.Profile.extraUISounds) sound.Post(soundEmitter);
    }
}
