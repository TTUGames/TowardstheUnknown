using System;
using UnityEngine.UIElements;

/// <summary>
/// The health of the boss at the top of the screen while the player is in its room
/// and the health the selected artifact would take from it blinking
/// </summary>
public class BossBar : IDisposable
{
    private readonly VisualElement panel;
    private readonly HealthBar bar;
    private readonly Label title;
    // Where the first phase ends, on the bar until it does (Classic.uss hides it: the original's bar had none)
    private readonly VisualElement notch;
    private readonly PlayerAttack attack;
    private DraregStats boss;
    // Its health was set (Start, after the room raised its entry): 0 is then its death, not a health still unknown
    private bool healthKnown;

    public BossBar(VisualElement panel, PlayerAttack attack)
    {
        this.panel = panel;
        this.attack = attack;
        attack.TargetsPreviewed += OnTargetsPreviewed;
        bar = panel.Q<HealthBar>();
        title = panel.Q<Label>("BossName");
        notch = new VisualElement { pickingMode = PickingMode.Ignore };
        notch.AddToClassList("boss-bar__notch");
        bar.Add(notch);
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.RoomLeft += Unbind;
        GameEvents.RunEnded += OnRunEnded;
    }

    public void Dispose()
    {
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.RoomLeft -= Unbind;
        GameEvents.RunEnded -= OnRunEnded;
        if (attack != null) attack.TargetsPreviewed -= OnTargetsPreviewed;
        Unbind();
    }

    // The most health the artifact may take, after the armor
    private void OnTargetsPreviewed(Artifact artifact, System.Collections.Generic.IReadOnlyList<EntityStats> targets)
    {
        int lost = 0;
        if (boss != null && artifact != null)
            foreach (EntityStats target in targets)
                if (target == boss) lost = boss.CappedLoss(UnityEngine.Mathf.Max(0, artifact.PreviewDamage(attack.Stats, boss).max - boss.Armor));
        bar.Preview(lost);
    }

    private void OnRoomEntered(Room room, bool firstVisit)
    {
        DraregStats found = room.GetComponentInChildren<DraregStats>();
        if (found == null || found.IsDead) return;
        boss = found;
        healthKnown = false;
        boss.StatsChanged += Refresh;
        title.text = Localization.Entity(boss.ID);
        Refresh();
        panel.AddToClassList("shown");
    }

    private void OnRunEnded(bool isVictory) => Unbind();

    private void Unbind()
    {
        if (boss != null) boss.StatsChanged -= Refresh;
        boss = null;
        bar.Preview(0);
        panel.RemoveFromClassList("shown");
    }

    private void Refresh()
    {
        if (boss == null) return;
        //The health is set in Start, after the room raised its entry; the full bar until then. Its death lowers it to 0 before
        //IsDead is set: the bar stays empty while it dies
        int max = boss.MaxHealth;
        if (boss.CurrentHealth > 0) healthKnown = true;
        int current = healthKnown || boss.IsDead ? boss.CurrentHealth : max;
        bar.Set(current, boss.Armor, max);
        notch.style.left = Length.Percent(100f * boss.PhaseThreshold / max);
        notch.EnableInClassList("hidden", boss.IsInSecondPhase);
        if (boss.IsDead) Unbind();
    }
}
