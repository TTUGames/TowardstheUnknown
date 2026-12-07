using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Applies the saved settings when the scene starts, keeps the display mode Alt+Enter chooses and tells the settings when
/// the window loses the focus
/// </summary>
public class SettingsLoader : MonoBehaviour
{
    [SerializeField, Tooltip("Disabled in the scene, activated once the saved luminosity and contrast are applied")]
    private Volume colorVolume;
    [SerializeField, Tooltip("The game parameters of the volume sliders, from 0 to 100")]
    private AK.Wwise.RTPC masterVolume = new AK.Wwise.RTPC(), musicVolume = new AK.Wwise.RTPC(), sfxVolume = new AK.Wwise.RTPC(),
        uiVolume = new AK.Wwise.RTPC(), ambienceVolume = new AK.Wwise.RTPC();
    [SerializeField, Tooltip("The Wwise bus the mono setting downmixes to one channel: the master bus")]
    private string masterBus;

    private void Awake()
    {
        GameSettings.Load(colorVolume, masterVolume, musicVolume, sfxVolume, uiVolume, ambienceVolume, masterBus);
    }

    private void Start()
    {
        colorVolume.gameObject.SetActive(true);
        // The sound engine may start after Awake (a scene played straight from the editor)
        GameSettings.ApplyMono();
    }

    // The window lost to another (Alt+Tab, a browser): the BackgroundAudio setting lowers the sound; the editor's never has it
    private void OnApplicationFocus(bool focus)
    {
        if (!Application.isEditor) GameSettings.SetFocused(focus);
    }

    private void Update()
    {
        GameSettings.WatchDisplayMode();
    }
}
