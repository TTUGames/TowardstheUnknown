using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Laconiq.UITK;

/// <summary>
/// The skills of the artifacts in the player's inventory. Clicking one attacks with it, hovering it shows its effects;
/// both play the buttons' sounds
/// </summary>
public class SkillsBar : IDisposable
{
    // Between the appearance of two skills
    private const long StaggerDelay = 50;
    // The skills--count-N classes go up to this count, for styles spacing the skills by their number
    private const int MaxCountClass = 10;

    private readonly VisualElement root;
    private readonly HudTooltip tooltip;
    private readonly PlayerTurn player;
    private readonly GameObject soundEmitter;
    private readonly UISounds sounds;
    private readonly List<SkillSlot> skills = new();
    // The gamepad's buttons going around the bar, at its ends (key-cap); hidden with the mouse and the keyboard
    private readonly Label previousKey = new() { pickingMode = PickingMode.Ignore };
    private readonly Label nextKey = new() { pickingMode = PickingMode.Ignore };

    public SkillsBar(VisualElement root, HudTooltip tooltip, PlayerTurn player, GameObject soundEmitter, UISounds sounds)
    {
        this.root = root;
        this.tooltip = tooltip;
        this.player = player;
        this.soundEmitter = soundEmitter;
        this.sounds = sounds;

        player.Stats.EnergyChanged += Refresh;
        player.Inventory.ArtifactsChanged += Refresh;
        player.SelectedArtifactChanged += Highlight;
        player.SkillKeyPressed += OnSkillKey;
        player.playerAttack.ArtifactRefused += Refuse;
        player.playerAttack.QueueChanged += Refresh;
        GameInput.GlyphsChanged += WriteKeys;
        previousKey.AddToClassList("key-cap");
        previousKey.AddToClassList("skills__key");
        nextKey.AddToClassList("key-cap");
        nextKey.AddToClassList("skills__key");
        // The inventory may have been filled before the HUD was built
        Refresh();
    }

    public void Dispose()
    {
        GameInput.GlyphsChanged -= WriteKeys;
        // The player can be destroyed first when the scene unloads, taking its events with it
        if (player == null) return;
        player.Stats.EnergyChanged -= Refresh;
        player.Inventory.ArtifactsChanged -= Refresh;
        player.SelectedArtifactChanged -= Highlight;
        player.SkillKeyPressed -= OnSkillKey;
        player.playerAttack.ArtifactRefused -= Refuse;
        player.playerAttack.QueueChanged -= Refresh;
    }

    /// <summary>
    /// Shakes the skill of an artifact the player can't cast, its cost or cooldown in the accent color
    /// </summary>
    private void Refuse(Artifact artifact)
    {
        int index = -1;
        IReadOnlyList<Artifact> artifacts = player.Inventory.GetPlayerArtifacts();
        for (int i = 0; i < artifacts.Count; i++)
            if (artifacts[i] == artifact) index = i;
        if (index < 0 || index >= skills.Count) return;
        RefuseShake.Play(skills[index], "skill--refused");
    }

    /// <summary>
    /// Highlights the skill of the artifact the player attacks with, none if its index is -1
    /// </summary>
    private void Highlight(int artifactIndex)
    {
        for (int i = 0; i < skills.Count; i++)
            skills[i].EnableInClassList("selected", i == artifactIndex);
    }

    /// <summary>
    /// Updates the skills, keeping their elements while their number stays the same so that they animate
    /// </summary>
    private void Refresh()
    {
        IReadOnlyList<Artifact> artifacts = player.Inventory.GetPlayerArtifacts();
        if (artifacts.Count != skills.Count)
        {
            root.Clear();
            // The removed skills hide their tooltip
            skills.Clear();
            root.Add(previousKey);
            for (int i = 0; i < artifacts.Count; i++)
                skills.Add(CreateSkill(i));
            root.Add(nextKey);
            WriteKeys();
            // The original spread the skills over a width growing with their count
            for (int i = 0; i <= MaxCountClass; i++) root.RemoveFromClassList("skills--count-" + i);
            root.AddToClassList("skills--count-" + Mathf.Min(artifacts.Count, MaxCountClass));
        }
        IReadOnlyList<PlayerAttack.QueuedCast> queued = player.playerAttack.QueuedCasts;
        for (int i = 0; i < artifacts.Count; i++)
        {
            skills[i].Set(artifacts[i], artifacts[i].CanUse(player.Stats));
            int count = 0;
            foreach (PlayerAttack.QueuedCast cast in queued)
                if (cast.Artifact == artifacts[i]) count++;
            skills[i].Queued = count;
        }
    }

    // LB and RB at the ends of the bar with a gamepad and several skills to go around
    private void WriteKeys()
    {
        KeyCap.Write(previousKey, GameInput.Controls.Gameplay.PreviousSkill);
        KeyCap.Write(nextKey, GameInput.Controls.Gameplay.NextSkill);
        bool shown = GameInput.Mode == InputMode.Pad && skills.Count > 1;
        if (!shown) previousKey.AddToClassList("hidden");
        if (!shown) nextKey.AddToClassList("hidden");
    }

    private SkillSlot CreateSkill(int index)
    {
        // The keys 1 to 9, then 0, select the first ten skills
        var skill = new SkillSlot();
        skill.RegisterCallback<PointerDownEvent>(_ => Select(index));
        // Submitted by the gamepad's focus (HudFocus)
        skill.RegisterCallback<NavigationSubmitEvent>(_ => Select(index));
        skill.RegisterCallback<PointerEnterEvent>(_ => {
            if (Edition.Profile.extraUISounds) sounds.buttonHover.Post(soundEmitter);
        });
        // The tooltip keeps its place, above the middle of the bar
        tooltip.Register(skill, () => TooltipText(index), HudTooltip.Placement.Styled, () => Edition.Profile.skillTooltipDelay);
        root.Add(skill);
        // The skills pop one after the other (transition of Hud.uss)
        skill.schedule.Execute(() => skill.AddToClassList("skill--shown")).StartingIn(StaggerDelay * (index + 1));
        return skill;
    }

    // A skill picked with its key clicks like one picked with the pointer
    private void OnSkillKey(int index)
    {
        if (Edition.Profile.extraUISounds) sounds.buttonClick.Post(soundEmitter);
    }

    /// <summary>
    /// Attacks with the artifact, or goes back to moving if the player already attacks with it
    /// </summary>
    private void Select(int index)
    {
        if (GameScene.IsGameplayBlocked) return;
        if (Edition.Profile.extraUISounds) sounds.buttonClick.Post(soundEmitter);
        PlayerAttack attack = player.playerAttack;
        if (!player.IsAttacking || attack.currentArtifact != player.Inventory.GetPlayerArtifacts()[index])
            player.Aim(index);
        else
            player.Move();
    }

    /// <summary>
    /// The artifact's title, effects, then its range and its cooldown, one line each
    /// </summary>
    private string TooltipText(int index)
    {
        IReadOnlyList<Artifact> artifacts = player.Inventory.GetPlayerArtifacts();
        if (index >= artifacts.Count) return null;
        Artifact artifact = artifacts[index];
        // The damage dealt now, the attack's statuses counted, after the base struck out: raised in the buff color, lowered in
        // the debuff one, with a raised + or − so that it doesn't rest on the color alone
        string effects = Edition.Profile.liveDamageTooltip
            ? artifact.EffectDescriptionDealt(player.Stats.DamageDealtMultiplier, (damage, dealt) =>
                $"<color=#{ColorUtility.ToHtmlStringRGBA(tooltip.StatColor)}><s>{damage}</s></color> " +
                tooltip.Tint(dealt + (dealt > damage ? "<voffset=0.35em><size=75%>+</size></voffset>" : "<voffset=0.35em><size=75%>\u2212</size></voffset>"), dealt > damage ? HudTooltip.BuffColor : HudTooltip.DebuffColor))
            : artifact.EffectDescription;
        string text = Edition.Profile.detailedTooltips
            ? tooltip.Format(artifact.Title, effects, artifact.RangeDescription + "\n" + artifact.CooldownDescription)
            : effects;
        return RichText.Highlight(tooltip, text);
    }
}
