using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Announces the steps of a combat in the middle of the screen: its start, a boss's name at its entrance and at its new phase, the player's turns with their number, the enemies' turns and the victory.
/// A banner slides in with its sound (EditionProfile.extraUISounds; none for a boss's name), stays, then fades out (transitions of Hud.uss); the next one waits for it.
/// A banner USS doesn't display (the Classic's) announces nothing
/// </summary>
public class BannerPanel : IDisposable
{
    private const long ShowDuration = 900;
    // The victory stays through the victory's beat (EditionProfile.victoryBeat)
    private const long VictoryShowDuration = 1500;
    private const long HideDuration = 250;

    private readonly SlantedLabel banner;
    private readonly GameObject soundEmitter;
    private readonly UISounds sounds;
    private readonly Queue<(string text, string style)> queue = new();
    private bool isShowing;
    // The class of the banner shown last, which the next one replaces
    private string shownStyle;
    private bool wasPlayerTurn;
    // The player's turns since the combat started
    private int playerTurns;

    public BannerPanel(SlantedLabel banner, GameObject soundEmitter, UISounds sounds)
    {
        this.banner = banner;
        this.soundEmitter = soundEmitter;
        this.sounds = sounds;
        GameEvents.CombatStarted += OnCombatStarted;
        GameEvents.BossIntroStarted += OnBossIntroStarted;
        GameEvents.BossPhaseRevealed += OnBossPhaseRevealed;
        GameEvents.CombatEnded += OnCombatEnded;
        GameEvents.RoomLeft += Clear;
        TurnSystem.Instance.TurnChanged += OnTurnChanged;
    }

    public void Dispose()
    {
        GameEvents.CombatStarted -= OnCombatStarted;
        GameEvents.BossIntroStarted -= OnBossIntroStarted;
        GameEvents.BossPhaseRevealed -= OnBossPhaseRevealed;
        GameEvents.CombatEnded -= OnCombatEnded;
        GameEvents.RoomLeft -= Clear;
        //The turn system may be destroyed first when the scene unloads
        if (TurnSystem.Instance != null) TurnSystem.Instance.TurnChanged -= OnTurnChanged;
    }

    private void OnCombatStarted()
    {
        wasPlayerTurn = false;
        playerTurns = 0;
        Show(Localization.UI("BannerCombat"), "banner--combat");
    }

    // The boss's name, its title under it, smaller
    private void OnBossIntroStarted(EntityStats boss, float seconds)
    {
        string title = Localization.EntityTitle(boss.ID);
        Show(Localization.Entity(boss.ID) + (title != null ? $"\n<size=45%>{title}</size>" : ""), "banner--boss");
    }

    // The boss's name again over its new form, as at its entrance (EditionProfile.bossIntro: the Classic had neither)
    private void OnBossPhaseRevealed(EntityStats boss, int phase)
    {
        if (!Edition.Profile.bossIntro) return;
        Show(Localization.Entity(boss.ID) + $"\n<size=45%>{Localization.UI("BannerBossUnleashed")}</size>", "banner--boss");
    }

    private void OnCombatEnded() => Show(Localization.UI("BannerVictory"), "banner--victory");

    /// <summary>
    /// The player's turn, then the enemies' turns once: not each enemy's
    /// </summary>
    private void OnTurnChanged()
    {
        TurnSystem turnSystem = TurnSystem.Instance;
        if (!turnSystem.IsCombat) return;
        bool isPlayerTurn = turnSystem.IsPlayerTurn;
        if (isPlayerTurn) Show(string.Format(Localization.UI("BannerPlayerTurnNumber"), ++playerTurns), "banner--player");
        else if (wasPlayerTurn) Show(Localization.UI("BannerEnemyTurn"), "banner--enemy");
        wasPlayerTurn = isPlayerTurn;
    }

    private void Show(string text, string style)
    {
        if (banner.resolvedStyle.display == DisplayStyle.None) return;
        queue.Enqueue((text, style));
        if (!isShowing) ShowNext();
    }

    private void ShowNext()
    {
        if (queue.Count == 0)
        {
            isShowing = false;
            return;
        }
        isShowing = true;
        (string text, string style) = queue.Dequeue();
        banner.text = text;
        if (shownStyle != null) banner.RemoveFromClassList(shownStyle);
        shownStyle = style;
        banner.AddToClassList(style);
        banner.AddToClassList("shown");
        if (Edition.Profile.extraUISounds) Sound(style)?.Post(soundEmitter);
        long showDuration = style == "banner--victory" ? VictoryShowDuration : ShowDuration;
        banner.schedule.Execute(() => banner.RemoveFromClassList("shown")).StartingIn(showDuration);
        banner.schedule.Execute(ShowNext).StartingIn(showDuration + HideDuration);
    }

    // A boss's name has none: it comes right after the combat's start, under its sound
    private AK.Wwise.Event Sound(string style) => style switch
    {
        "banner--combat" => sounds.combatStart,
        "banner--victory" => sounds.bannerVictory,
        "banner--player" => sounds.bannerPlayerTurn,
        "banner--enemy" => sounds.bannerEnemyTurn,
        _ => null,
    };

    private void Clear()
    {
        queue.Clear();
        banner.RemoveFromClassList("shown");
    }
}
