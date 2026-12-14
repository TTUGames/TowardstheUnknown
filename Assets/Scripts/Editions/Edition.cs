using System.Collections;
using Laconiq.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using Laconiq.UITK;
#endif

public enum GameEdition { Anniversary, Classic }

/// <summary>
/// The edition the game is shown in: the Anniversary, or the Classic, the look and feel of the original release (its shaders,
/// level art, feedbacks and UX). The gameplay is the same in both. Saved in the settings file (<see cref="Prefs"/>).
/// The visuals follow <see cref="Changed"/> by themselves: <see cref="EditionOnly"/>, <see cref="EditionMaterials"/>,
/// the <see cref="Profile"/> and the <c>classic</c> class of the UI documents; nothing else tests the edition
/// </summary>
public static class Edition
{
    private const string Key = "Edition";
    // The player switched the edition once: the main menu then gets the other edition ready (EditionPrewarm)
    public const string SwitchedKey = "EditionSwitched";
    // Milliseconds of each frame of a switch spent compiling shader variants, behind its wipe (as the splash)
    private const float WarmupBudget = 8;
    // Effects warmed again each frame of a switch, after the edition is set
    private const int EffectsPerFrame = 4;

    private static GameEdition? current;
    private static bool switching;
    // The editions rendered since the launch: the first frame of another one compiles its pipeline states (Metal, Vulkan)
    private static readonly System.Collections.Generic.HashSet<GameEdition> shown = new();

    /// <summary>
    /// Fired once the edition is set, its render pipeline and materials applied
    /// </summary>
    public static event System.Action<GameEdition> Changed;

    public static GameEdition Current => current ??= (GameEdition)Prefs.GetInt(Key, (int)GameEdition.Anniversary);

    public static bool IsClassic => Current == GameEdition.Classic;

    /// <summary>
    /// The settings of the current edition, for the systems that can't simply be turned off
    /// </summary>
    public static EditionProfile Profile => profile ??= GameAssets.Instance.EditionProfile(Current);

    // Read many times a frame (tiles, rooms, HUD): kept until the edition changes
    private static EditionProfile profile;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
        profile = null;
        switching = false;
        shown.Clear();
        Changed = null;
    }

    // Before the first scene, so that a game started in the Classic never shows an Anniversary frame
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnStart()
    {
        shown.Add(Current);
        ApplyPipeline();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EditionMaterials.Apply(scene);

    /// <summary>
    /// Changes the edition behind the wipe of the scene transitions, then calls <paramref name="onDone"/>; ignored while a
    /// transition plays
    /// </summary>
    /// <param name="announce">Names the edition at the top of the screen once revealed (the key: the options show it already)</param>
    public static void SwitchTo(GameEdition edition, System.Action onDone = null, bool announce = false)
    {
        if (switching || edition == Current || ScreenTransition.IsPlaying) return;
        switching = true;
        // Nothing plays unseen behind the wipe: an enemy's turn, the actions queued
        GameTime.SetFrozen(true);
        Prefs.SetInt(SwitchedKey, 1);
        EditionProfile next = GameAssets.Instance.EditionProfile(edition);
        EditionSkin skin = edition == GameEdition.Classic ? GameAssets.Instance.classicSkin : null;
        ScreenTransition.Play(Switching(edition, next, skin), () => {
            switching = false;
            GameTime.SetFrozen(false);
            onDone?.Invoke();
            if (announce) EditionToast.Show(string.Format(Localization.UI("EditionToast"), Localization.UI("Edition" + Current)));
        }, new ScreenTransition.Options {
            // A switch to the Anniversary covers silently (the Classic has no extra interface sounds) and reveals with its sound
            Sounds = () => Profile.extraUISounds,
            // The Classic's assets then the shaders, half each, written beside the loading diamond
            Progress = () => skin != null ? (skin.PreloadProgress + ShaderWarmup.Progress(next)) / 2 : ShaderWarmup.Progress(next),
        });
    }

    // The slow part of a switch (the Classic's assets, the new edition's shader variants) loads and compiles a little each
    // frame, so that the wipe's loading diamond shows and turns; then the edition is set at once
    private static IEnumerator Switching(GameEdition edition, EditionProfile next, EditionSkin skin)
    {
        if (skin != null) yield return skin.Preload();
        while (!ShaderWarmup.Step(next, WarmupBudget)) yield return null;
        // Its first frame blocks a while (several seconds on a Mac): the loading diamond is drawn before it
        if (shown.Add(edition))
        {
            TransitionSetup.ShowLoading();
            yield return null;
        }
        Set(edition, rewarmEffects: false);
        // The effects warmed in the scene, warmed again in the new edition a few a frame
        yield return VFXWarmup.RewarmOverFrames(EffectsPerFrame);
        // Lets the change show: the new materials render and the style sheets resolve
        yield return null;
    }

    /// <summary>
    /// Switches to the other edition (the SwitchEdition key)
    /// </summary>
    public static void Toggle() => SwitchTo(IsClassic ? GameEdition.Anniversary : GameEdition.Classic, announce: true);

    /// <summary>
    /// Saves the edition and applies it at once; <see cref="SwitchTo"/> does it behind a wipe. In the editor outside Play
    /// mode, only saves it
    /// </summary>
    /// <param name="rewarmEffects">Warms the scene's effects again at once; a switch does it over its next frames</param>
    public static void Set(GameEdition edition, bool rewarmEffects = true)
    {
        if (edition == Current) return;
        current = edition;
        profile = null;
        shown.Add(edition);
        Prefs.SetInt(Key, (int)edition);
        Prefs.Save();
#if UNITY_EDITOR
        // Outside Play mode only the choice is saved: the pipeline is a project setting and the materials are the open
        // scenes', which nothing would give back; the next Play mode starts in the edition
        if (!Application.isPlaying) return;
#endif
        ApplyPipeline();
        EditionMaterials.ApplyToLoadedScenes();
        ShaderWarmup.Warm();
        if (rewarmEffects) VFXWarmup.Rewarm();
        Changed?.Invoke(edition);
    }

#if UNITY_EDITOR
    // The pipeline of the quality level is a project setting: the editor gets its own back when Play mode ends
    private static bool pipelineSaved;
    private static RenderPipelineAsset savedPipeline;

    private static void RestorePipeline(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode) return;
        QualitySettings.renderPipeline = savedPipeline;
        pipelineSaved = false;
        EditorApplication.playModeStateChanged -= RestorePipeline;
    }
#endif

    private static void ApplyPipeline()
    {
        RenderPipelineAsset pipeline = Profile.renderPipeline;
        if (pipeline == null || QualitySettings.renderPipeline == pipeline) return;
#if UNITY_EDITOR
        if (!pipelineSaved)
        {
            pipelineSaved = true;
            savedPipeline = QualitySettings.renderPipeline;
            EditorApplication.playModeStateChanged += RestorePipeline;
        }
#endif
        QualitySettings.renderPipeline = pipeline;
    }
}
