using UnityEngine;

public sealed class StaminaBreathingAudio : MonoBehaviour
{
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private AudioClip breathingClip;
    [SerializeField, Range(0f, 100f)] private float staminaThresholdPercent = 20f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.75f;

    private AudioSource audioSource;
    private float targetVolume;

    private void Awake()
    {
        if (playerStamina == null || breathingClip == null)
        {
            Debug.LogError("StaminaBreathingAudio requires PlayerStamina and a breathing clip.", this);
            enabled = false;
            return;
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = breathingClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0f;
        AudioSettingsController.RouteAudioSource(audioSource, GameAudioCategory.SFX);
    }

    private void OnEnable()
    {
        if (playerStamina == null || audioSource == null)
        {
            return;
        }

        playerStamina.StaminaChanged += OnStaminaChanged;
        OnStaminaChanged(playerStamina.Current, playerStamina.Max);
    }

    private void OnDisable()
    {
        if (playerStamina != null)
        {
            playerStamina.StaminaChanged -= OnStaminaChanged;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = 0f;
        }

        targetVolume = 0f;
    }

    private void Update()
    {
        if (audioSource == null)
        {
            return;
        }

        if (fadeDuration <= 0f)
        {
            audioSource.volume = targetVolume;
        }
        else
        {
            float volumeChangePerSecond = volume / fadeDuration;
            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                targetVolume,
                volumeChangePerSecond * Time.deltaTime);
        }

        if (targetVolume <= 0f && audioSource.volume <= 0f && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    private void OnStaminaChanged(float current, float max)
    {
        bool isBelowThreshold = max > 0f && current <= max * staminaThresholdPercent / 100f;
        targetVolume = isBelowThreshold ? volume : 0f;

        if (isBelowThreshold && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }
}
