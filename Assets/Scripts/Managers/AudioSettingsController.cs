using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public enum GameAudioCategory
{
    SFX,
    Ambience
}

public sealed class AudioSettingsController : MonoBehaviour
{
    private const string MasterPreferenceKey = "MasterVolume";
    private const string SfxPreferenceKey = "SFXVolume";
    private const string AmbiencePreferenceKey = "AmbienceVolume";

    private static AudioSettingsController instance;
    private static bool warnedAboutMissingController;
    private static bool warnedAboutMissingSfxGroup;
    private static bool warnedAboutMissingAmbienceGroup;

    [Header("Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup ambienceGroup;
    [SerializeField] private string masterVolumeParameter = "Volume (of Master)";
    [SerializeField] private string sfxVolumeParameter = "Volume (of SFX)";
    [SerializeField] private string ambienceVolumeParameter = "Volume (of Ambience)";

    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider ambienceSlider;

    private readonly HashSet<string> reportedMissingParameters = new HashSet<string>();
    private float masterVolume = 1f;
    private float sfxVolume = 1f;
    private float ambienceVolume = 1f;
    private bool isDuplicate;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            isDuplicate = true;
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterPreferenceKey, 1f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPreferenceKey, 1f));
        ambienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbiencePreferenceKey, 1f));

        SetSliderValue(masterSlider, masterVolume);
        SetSliderValue(sfxSlider, sfxVolume);
        SetSliderValue(ambienceSlider, ambienceVolume);
    }

    private void OnEnable()
    {
        if (isDuplicate)
        {
            return;
        }

        if (masterSlider != null)
        {
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        }

        if (ambienceSlider != null)
        {
            ambienceSlider.onValueChanged.AddListener(SetAmbienceVolume);
        }
    }

    private void Start()
    {
        if (isDuplicate)
        {
            return;
        }

        if (audioMixer == null)
        {
            Debug.LogError("AudioSettingsController requires an Audio Mixer reference.", this);
            return;
        }

        if (sfxGroup == null)
        {
            Debug.LogError("AudioSettingsController requires the SFX Audio Mixer Group.", this);
        }

        if (ambienceGroup == null)
        {
            Debug.LogError("AudioSettingsController requires the Ambience Audio Mixer Group.", this);
        }

        if (masterSlider == null || sfxSlider == null || ambienceSlider == null)
        {
            Debug.LogError("AudioSettingsController requires Master, SFX, and Ambience slider references.", this);
        }

        ApplyAllVolumes();
    }

    private void OnDisable()
    {
        if (masterSlider != null)
        {
            masterSlider.onValueChanged.RemoveListener(SetMasterVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);
        }

        if (ambienceSlider != null)
        {
            ambienceSlider.onValueChanged.RemoveListener(SetAmbienceVolume);
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterPreferenceKey, masterVolume);
        ApplyVolume(masterVolumeParameter, masterVolume);
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxPreferenceKey, sfxVolume);
        ApplyVolume(sfxVolumeParameter, sfxVolume);
    }

    public void SetAmbienceVolume(float value)
    {
        ambienceVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(AmbiencePreferenceKey, ambienceVolume);
        ApplyVolume(ambienceVolumeParameter, ambienceVolume);
    }

    public static void RouteAudioSource(AudioSource source, GameAudioCategory category)
    {
        if (source == null)
        {
            return;
        }

        if (instance == null)
        {
            if (!warnedAboutMissingController)
            {
                Debug.LogWarning("Audio source was not routed because AudioSettingsController is not loaded.");
                warnedAboutMissingController = true;
            }

            return;
        }

        AudioMixerGroup outputGroup = category == GameAudioCategory.SFX
            ? instance.sfxGroup
            : instance.ambienceGroup;

        if (outputGroup == null)
        {
            if (category == GameAudioCategory.SFX && !warnedAboutMissingSfxGroup)
            {
                Debug.LogError($"AudioSettingsController requires the {category} Audio Mixer Group.", instance);
                warnedAboutMissingSfxGroup = true;
            }
            else if (category == GameAudioCategory.Ambience && !warnedAboutMissingAmbienceGroup)
            {
                Debug.LogError($"AudioSettingsController requires the {category} Audio Mixer Group.", instance);
                warnedAboutMissingAmbienceGroup = true;
            }

            return;
        }

        source.outputAudioMixerGroup = outputGroup;
    }

    private void ApplyAllVolumes()
    {
        ApplyVolume(masterVolumeParameter, masterVolume);
        ApplyVolume(sfxVolumeParameter, sfxVolume);
        ApplyVolume(ambienceVolumeParameter, ambienceVolume);
    }

    private void ApplyVolume(string parameterName, float value)
    {
        if (string.IsNullOrWhiteSpace(parameterName))
        {
            Debug.LogError("An exposed Audio Mixer volume parameter name is missing.", this);
            return;
        }

        float decibels = value <= 0f ? -80f : Mathf.Log10(value) * 20f;
        if (!audioMixer.SetFloat(parameterName, decibels) && reportedMissingParameters.Add(parameterName))
        {
            Debug.LogError(
                $"Audio Mixer parameter '{parameterName}' is not exposed. Check its exact name in the Audio Mixer.",
                this);
        }
    }

    private static void SetSliderValue(Slider slider, float value)
    {
        if (slider != null)
        {
            slider.SetValueWithoutNotify(value);
        }
    }

}
