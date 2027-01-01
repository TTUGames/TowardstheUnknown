using System;
using System.Collections.Generic;
using Laconiq.Settings;
using UnityEngine;

/// <summary>
/// Applies the VolumeSettings to Wwise: one game parameter (RTPC) per channel, from 0 to 100, and the mono sound
/// (VolumeSettings.Mono) by downmixing the busses under the master bus. Put it in the first scene, on an object that
/// lives as long as the game. Needs the Wwise Unity integration in the project (2024.1 or later: AkUnitySoundEngine).
/// A game whose sound is all Wwise sets VolumeSettings.MonoAppliesToUnityAudio to false.
/// The "Wwise Volumes" sample of com.laconiq.settings as it is, but for the silence in batch mode (SetVolume)
/// </summary>
public sealed class WwiseVolumes : MonoBehaviour, IVolumeBackend
{
    [Serializable]
    public struct Channel
    {
        [Tooltip("The channel's id: master, music, sfx...")]
        public string id;
        [Tooltip("The game parameter of the bus volume, from 0 to 100")]
        public AK.Wwise.RTPC parameter;
    }

    private const float RtpcScale = 100f;

    [SerializeField] private List<Channel> channels = new();
    [SerializeField, Tooltip("The names of the busses downmixed to one channel when the player asks for mono: every child of the master bus, the auxiliary busses (reverbs) too. Not the master bus itself: its configuration is the output device's and Wwise refuses to change it. Empty leaves the mono to Unity's audio")]
    private List<string> monoBusses = new();

    private bool started;

    private void Awake()
    {
        foreach (Channel channel in channels)
            if (!string.IsNullOrEmpty(channel.id)) VolumeSettings.Declare(channel.id);
    }

    // Not in Awake: the Wwise engine starts in AkInitializer's Awake, and the order of the Awakes isn't guaranteed
    private void Start()
    {
        started = true;
        VolumeSettings.AddBackend(this);
    }

    private void OnEnable()
    {
        if (started) VolumeSettings.AddBackend(this);
    }

    private void OnDisable() => VolumeSettings.RemoveBackend(this);

    public void SetVolume(string channel, float volume)
    {
        // Without a window (the CI launches the build so, on a PC in use), the sounds play silent
        if (Application.isBatchMode) volume = 0;
        foreach (Channel entry in channels)
            if (entry.id == channel) entry.parameter?.SetGlobalValue(volume * RtpcScale);
    }

    // One channel played on both speakers, or the busses' authored configuration back. Also called by AddBackend in Start,
    // once the sound engine runs, when the player chose mono
    public void SetMono(bool mono)
    {
        if (monoBusses.Count == 0 || !AkUnitySoundEngine.IsInitialized()) return;
        using AkChannelConfig config = mono ? AkChannelConfig.Standard(AkUnitySoundEngine.AK_SPEAKER_SETUP_MONO) : new AkChannelConfig();
        foreach (string bus in monoBusses)
            if (!string.IsNullOrEmpty(bus)) AkUnitySoundEngine.SetBusConfig(bus, config);
    }
}
