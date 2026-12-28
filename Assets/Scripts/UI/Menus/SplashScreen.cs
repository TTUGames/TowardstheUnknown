using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Fades the studio logo (Assets/UI/Menus/Splash.uxml) in and out while the main menu loads, then opens it.
/// Any button skips to the fade out. Meanwhile the sound engine starts and loads the game's bank in the background: the
/// menu's WwiseGlobal then finds them ready (its bank load only counts a reference) instead of freezing on the bank,
/// and the edition's shaders compile, a few each frame (<see cref="ShaderWarmup"/>); a game started in the Classic loads the
/// Classic's assets (<see cref="EditionSkin.Preload"/>)
/// </summary>
public class SplashScreen : MonoBehaviour
{
    [SerializeField] private PanelRenderer document;
    [SerializeField] private float fadeInDuration = 1f;
    [SerializeField] private float holdDuration = 2f;
    [SerializeField] private float fadeOutDuration = 1f;
    [SerializeField, Tooltip("The sound engine's settings (Wwise/ScriptableObjects): referenced so that a build loads them before the AkInitializer made here reads them; otherwise Wwise falls back to empty settings and fails to start")]
    private AkWwiseInitializationSettings wwiseSettings;
    [SerializeField, Tooltip("The bank WwiseGlobal loads, loaded here in the background")] private AK.Wwise.Bank bank = new AK.Wwise.Bank();
    [SerializeField, Tooltip("Seconds the menu waits at most for the bank and the shaders, after the logo")] private float bankTimeout = 10f;
    [SerializeField, Min(1), Tooltip("Milliseconds of each frame of the splash spent compiling shader variants")] private float warmupBudget = 8;

    private bool skipped;
    private IDisposable anyButtonListener;

    private void OnEnable()
    {
        anyButtonListener = InputSystem.onAnyButtonPress.CallOnce(_ => skipped = true);
    }

    private void OnDisable()
    {
        anyButtonListener?.Dispose();
    }

    private IEnumerator Start()
    {
        AsyncOperation loading = SceneManager.LoadSceneAsync(GameFlow.MainMenuScene);
        loading.allowSceneActivation = false;
        bool bankLoaded = !LoadBankAsync(() => bankLoaded = true);

        bool shadersWarmed = false;
        // A game started in the Classic loads its assets now, in the background, rather than all at once before the menu
        bool skinLoaded = true;
        if (Edition.IsClassic && GameAssets.Instance.classicSkin != null)
        {
            skinLoaded = false;
            StartCoroutine(Then(GameAssets.Instance.classicSkin.Preload(), () => skinLoaded = true));
        }

        VisualElement logo = null;
        PanelScreen.OnBuilt(document, root => logo = root.Q("Logo"));
        while (logo == null) yield return null;
        float alpha = 0f;
        while (alpha < 1f && !skipped)
        {
            alpha = Mathf.Min(1f, alpha + Time.deltaTime / fadeInDuration);
            logo.style.opacity = alpha;
            shadersWarmed = shadersWarmed || ShaderWarmup.Step(warmupBudget);
            yield return null;
        }
        for (float time = 0f; time < holdDuration && !skipped; time += Time.deltaTime)
        {
            shadersWarmed = shadersWarmed || ShaderWarmup.Step(warmupBudget);
            yield return null;
        }
        //A skip during the fade in fades out from the current alpha
        while (alpha > 0f)
        {
            alpha = Mathf.Max(0f, alpha - Time.deltaTime / fadeOutDuration);
            logo.style.opacity = alpha;
            shadersWarmed = shadersWarmed || ShaderWarmup.Step(warmupBudget);
            yield return null;
        }

        for (float time = 0f; (!bankLoaded || !shadersWarmed || !skinLoaded) && time < bankTimeout; time += Time.unscaledDeltaTime)
        {
            shadersWarmed = shadersWarmed || ShaderWarmup.Step(warmupBudget);
            yield return null;
        }
        //What the timeout left compiles now, on the black before the menu
        ShaderWarmup.Warm();
        loading.allowSceneActivation = true;
    }

    private static IEnumerator Then(IEnumerator routine, Action done)
    {
        yield return routine;
        done();
    }

    /// <summary>
    /// Starts the sound engine (an AkInitializer, kept across the scenes; WwiseGlobal's own then stands down) and loads the
    /// bank in the background, kept loaded for the game: false if there is nothing to wait for
    /// </summary>
    private bool LoadBankAsync(Action loaded)
    {
        if (!bank.IsValid()) return false;
        if (!AkUnitySoundEngine.IsInitialized()) new GameObject(nameof(AkInitializer)).AddComponent<AkInitializer>();
        if (!AkUnitySoundEngine.IsInitialized()) return false;
        bank.LoadAsync((id, memory, result, cookie) => loaded());
        return true;
    }
}
