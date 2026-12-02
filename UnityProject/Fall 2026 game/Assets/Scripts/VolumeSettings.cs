using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// Master / Music / SFX volume, saved between sessions and applied to an
/// Audio Mixer. Put this on an object in your options menu scene and assign
/// the three sliders. To make sure saved volumes also apply when you start in
/// another scene (or press Play from it in the editor), put a copy on an
/// object there too and leave the sliders empty.
///
/// Mixer setup: expose each group's Volume parameter (right-click the
/// Volume label > Expose to script) and rename them to match the names
/// below ("MasterVolume", "MusicVolume", "SFXVolume").
///
/// Slider setup: Min Value 0.0001, Max Value 1, Whole Numbers off.
/// </summary>
public class VolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;

    [Header("Exposed Parameter Names")]
    [SerializeField] private string masterParameter = "MasterVolume";
    [SerializeField] private string musicParameter = "MusicVolume";
    [SerializeField] private string sfxParameter = "SFXVolume";

    [Header("Sliders (optional)")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private const string MasterKey = "Volume_Master";
    private const string MusicKey = "Volume_Music";
    private const string SfxKey = "Volume_SFX";

    private void Start()
    {
        Setup(masterSlider, masterParameter, MasterKey);
        Setup(musicSlider, musicParameter, MusicKey);
        Setup(sfxSlider, sfxParameter, SfxKey);
    }

    // Loads the saved value (full volume if none), applies it to the mixer,
    // and, if there's a slider, shows it and listens for changes.
    private void Setup(Slider slider, string parameter, string key)
    {
        float value = PlayerPrefs.GetFloat(key, 1f);
        Apply(parameter, value);

        if (slider == null) return;

        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v =>
        {
            Apply(parameter, v);
            PlayerPrefs.SetFloat(key, v);
        });
    }

    // Sliders are 0 to 1, the mixer wants decibels. The floor stops 0 from
    // becoming negative infinity.
    private void Apply(string parameter, float value01)
    {
        if (mixer == null) return;

        float dB = Mathf.Log10(Mathf.Clamp(value01, 0.0001f, 1f)) * 20f;
        mixer.SetFloat(parameter, dB);
    }

    private void OnDisable()
    {
        // Covers leaving the menu: make sure the last drag is on disk.
        PlayerPrefs.Save();
    }
}
