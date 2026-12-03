using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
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
    // Shader variants compiled each frame of a switch, behind its wipe (as many as the splash)
    private const int VariantsPerFrame = 8;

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
        if (switching || edition == Current || SceneTransition.IsPlaying) return;
        switching = true;
        SceneTransition.Play(Switching(edition), () => {
            switching = false;
            onDone?.Invoke();
        }, announce ? () => string.Format(Localization.UI("EditionToast"), Localization.UI("Edition" + Current)) : null);
    }

    // The slow part of a switch (the Classic's assets, the new edition's shader variants) loads and compiles a little each
    // frame, so that the wipe's loading diamond shows and turns; then the edition is set at once
    private static IEnumerator Switching(GameEdition edition)
    {
        if (edition == GameEdition.Classic && GameAssets.Instance.classicSkin != null)
            yield return GameAssets.Instance.classicSkin.Preload();
        EditionProfile next = GameAssets.Instance.EditionProfile(edition);
        while (!ShaderWarmup.Step(next, VariantsPerFrame)) yield return null;
        // Its first frame blocks a while (several seconds on a Mac): the loading diamond is drawn before it
        if (shown.Add(edition))
        {
            SceneTransition.ShowLoading();
            yield return null;
        }
        Set(edition);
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
    public static void Set(GameEdition edition)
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
        VFXWarmup.Rewarm();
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
