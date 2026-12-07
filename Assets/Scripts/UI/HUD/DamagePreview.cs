using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Over each entity the player's selected artifact would hit: the health it would lose, and whether the hit kills it for sure or may kill it,
/// those previews beating, and the statuses it would take with their turns; over the player, the statuses the cast would put on it and the health its own damage would cost it (ExplosiveSacrifice, HitBuff), likewise, and
/// under its feet the armor and health it would gain (Barrier, ProtectiveEnvelope, Vampirism; <see cref="EditionProfile.gainPreview"/>)
/// </summary>
public class DamagePreview : IDisposable
{
    // Above the entity, in panel points; the gains under its feet, clear of the info panels above
    private const float OffsetUp = 150;
    private const float GainOffsetUp = -40;
    private const long BeatInterval = 400;

    private readonly VisualElement root;
    private readonly PlayerAttack attack;
    private readonly WorldLabels labels;
    private readonly ClassBeat beat;

    public DamagePreview(VisualElement root, PlayerAttack attack)
    {
        this.root = root;
        this.attack = attack;
        labels = new WorldLabels(root, "damage-preview");
        attack.TargetsPreviewed += Show;
        // The lethal previews beat together (transition of Hud.uss), only while some are shown; not with the reduced animations
        beat = new ClassBeat(root, on => {
            for (int i = 0; i < labels.Count; i++) labels[i].EnableInClassList("damage-preview--beat", on);
        });
    }

    public void Dispose()
    {
        if (attack != null) attack.TargetsPreviewed -= Show;
    }

    /// <summary>
    /// Writes in the label, over the entity, the health it would lose and whether that kills it for sure or may: one that
    /// cannot die (Drareg in his first phase, the training dummy) is never killed. The player's own loss reads with a minus
    /// </summary>
    private void ShowLoss(Label label, EntityStats entity, int minLoss, int maxLoss, bool self)
    {
        bool lethal = entity.CanDie && minLoss >= entity.CurrentHealth, mayKill = entity.CanDie && maxLoss >= entity.CurrentHealth;
        // Drareg's first phase stops at its threshold: the blow that reaches it reads its real loss and that it sheds
        bool sheds = entity is DraregStats boss && boss.WouldShed(maxLoss);
        minLoss = entity.CappedLoss(minLoss);
        maxLoss = entity.CappedLoss(maxLoss);
        label.text = (self ? "-" : "") + (minLoss == maxLoss ? minLoss.ToString() : minLoss + "-" + maxLoss)
            + (lethal ? "\n" + Localization.UI("PreviewLethal") : mayKill ? "\n" + Localization.UI("PreviewMayKill")
                : sheds ? "\n" + Localization.UI("PreviewSheds") : "");
        label.EnableInClassList("damage-preview--sheds", sheds && !lethal && !mayKill);
        label.EnableInClassList("damage-preview--self", self);
        label.RemoveFromClassList("damage-preview--armor");
        label.RemoveFromClassList("damage-preview--heal");
        label.EnableInClassList("damage-preview--lethal", lethal);
        label.EnableInClassList("damage-preview--may-kill", mayKill && !lethal);
        WorldLabels.Place(root, label, entity.transform.position, OffsetUp);
    }

    /// <summary>
    /// Writes in the label the health the artifact's own damage would cost the player: false if none
    /// </summary>
    private bool ShowSelfDamage(Artifact artifact, Label label)
    {
        (int minLoss, int maxLoss) = artifact.PreviewSelfDamage(attack.Stats);
        if (maxLoss > 0) ShowLoss(label, attack.Stats, minLoss, maxLoss, true);
        // A first click asked for a second one: the cast would surely kill the player
        if (maxLoss > 0 && attack.AwaitingLethalConfirm) label.text += "\n" + Localization.UI("PreviewConfirmLethal");
        return maxLoss > 0;
    }

    /// <summary>
    /// Writes in the label the armor and health the cast would give the player: false if none. A heal lost to the full health
    /// reads as such
    /// </summary>
    private bool ShowGains(Artifact artifact, int targets, Label label)
    {
        EntityStats player = attack.Stats;
        (int armor, int heal) = artifact.PreviewGains(player, targets);
        // A heal the full health would waste reads as such
        bool heals = heal > 0;
        int healed = Mathf.Min(heal, player.MaxHealth - player.CurrentHealth);
        if (armor <= 0 && !heals) return false;
        var lines = new List<string>();
        if (armor > 0) lines.Add(string.Format(Localization.UI("PreviewArmor"), armor));
        if (heals) lines.Add(healed > 0 ? string.Format(Localization.UI("PreviewHeal"), healed) : Localization.UI("PreviewHealthFull"));
        label.text = string.Join("\n", lines);
        label.RemoveFromClassList("damage-preview--self");
        label.RemoveFromClassList("damage-preview--lethal");
        label.RemoveFromClassList("damage-preview--may-kill");
        label.EnableInClassList("damage-preview--armor", armor > 0 && !heals);
        label.EnableInClassList("damage-preview--heal", heals);
        WorldLabels.Place(root, label, player.transform.position, GainOffsetUp);
        return true;
    }

    // "Défense − · 2": the statuses the cast would put, on its targets or on the player, with their turns
    private static string StatusLines(Artifact artifact, bool onCaster, bool hasTargets)
    {
        var lines = new List<string>();
        void Add(CombatEffect effect, bool castEffect)
        {
            if (effect is not StatModifierEffect modifier || modifier.status == null) return;
            // A cast effect falls on the caster whatever its side; a target's effect on its side, if there is a target
            bool caster = castEffect || modifier.on == EffectTarget.Caster;
            if (caster != onCaster || (!castEffect && !hasTargets)) return;
            string line = Localization.UI("Status" + modifier.status.name) + " · " + modifier.duration;
            if (!lines.Contains(line)) lines.Add(line);
        }
        foreach (CombatEffect effect in artifact.Data.effects) Add(effect, false);
        if (onCaster) foreach (CombatEffect effect in artifact.Data.castEffects) Add(effect, true);
        return string.Join("\n", lines);
    }

    // The statuses under the loss written in the label, or alone in a new one: the number of labels shown then
    private int AddStatuses(int shown, int lossLabel, EntityStats entity, string statuses)
    {
        if (statuses.Length == 0) return shown;
        if (lossLabel >= 0)
        {
            labels[lossLabel].text += "\n" + statuses;
            return shown;
        }
        Label label = labels.Show(shown);
        label.text = statuses;
        foreach (string className in new[] { "damage-preview--self", "damage-preview--lethal", "damage-preview--may-kill", "damage-preview--armor", "damage-preview--heal", "damage-preview--sheds" })
            label.RemoveFromClassList(className);
        WorldLabels.Place(root, label, entity.transform.position, OffsetUp);
        return shown + 1;
    }

    private void Show(Artifact artifact, IReadOnlyList<EntityStats> targets)
    {
        int shown = 0;
        bool can = artifact != null && WorldLabels.CanPlace(root), damage = can && Edition.Profile.damagePreview;
        string targetStatuses = damage ? StatusLines(artifact, false, targets.Count > 0) : "";
        if (damage)
            foreach (EntityStats target in targets)
            {
                (int min, int max) = artifact.PreviewDamage(attack.Stats, target);
                // The armor takes the damage first
                int lossLabel = -1;
                if (max > 0)
                {
                    lossLabel = shown;
                    ShowLoss(labels.Show(shown++), target, Mathf.Max(0, min - target.Armor), Mathf.Max(0, max - target.Armor), false);
                }
                shown = AddStatuses(shown, lossLabel, target, targetStatuses);
            }
        int selfLabel = -1;
        if (damage && ShowSelfDamage(artifact, labels.Show(shown))) selfLabel = shown++;
        if (damage) shown = AddStatuses(shown, selfLabel, attack.Stats, StatusLines(artifact, true, targets.Count > 0));
        if (can && Edition.Profile.gainPreview && ShowGains(artifact, targets.Count, labels.Show(shown))) shown++;
        labels.HideFrom(shown);
        if (shown > 0) beat.Start(BeatInterval);
        else beat.Stop();
    }
}
