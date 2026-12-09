using UnityEngine;

public sealed class AmbienceAudioController : MonoBehaviour
{
    [Header("State Sources")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private Time_Manager timeManager;

    [Header("Wind Ambience")]
    [SerializeField] private AudioClip windAmbienceClip;
    [SerializeField, Range(0f, 1f)] private float calmWindVolume = 0.1f;
    [SerializeField, Range(0f, 1f)] private float windyVolume = 0.6f;
    [SerializeField, Min(0f)] private float windTransitionDuration = 2f;

    [Header("Rain Ambience")]
    [SerializeField] private AudioClip rainAmbienceClip;
    [SerializeField, Range(0f, 1f)] private float rainyVolume = 0.6f;
    [SerializeField, Min(0f)] private float rainTransitionDuration = 2f;

    [Header("Cricket Ambience")]
    [SerializeField] private AudioClip cricketAmbienceClip;
    [SerializeField, Range(0f, 1f)] private float cricketVolume = 0.4f;
    [SerializeField, Range(0f, 24f)] private float cricketFadeInStartHour = 18f;
    [SerializeField, Min(0.01f)] private float cricketFadeInDurationHours = 2f;
    [SerializeField, Range(0f, 24f)] private float cricketFadeOutStartHour = 6f;
    [SerializeField, Min(0.01f)] private float cricketFadeOutDurationHours = 2f;

    [Header("Bird Ambience")]
    [SerializeField] private AudioClip birdAmbienceClip;
    [SerializeField, Range(0f, 1f)] private float birdVolume = 0.3f;
    [SerializeField, Range(0f, 24f)] private float birdFadeInStartHour = 6f;
    [SerializeField, Min(0.01f)] private float birdFadeInDurationHours = 2f;
    [SerializeField, Range(0f, 24f)] private float birdFadeOutStartHour = 18f;
    [SerializeField, Min(0.01f)] private float birdFadeOutDurationHours = 2f;

    private AudioSource windAudioSource;
    private AudioSource rainAudioSource;
    private AudioSource cricketAudioSource;
    private AudioSource birdAudioSource;

    private void Awake()
    {
        if (weatherManager == null || timeManager == null)
        {
            Debug.LogError("AmbienceAudioController requires WeatherManager and Time_Manager references.", this);
            enabled = false;
            return;
        }

        windAudioSource = CreateLoopingSource(windAmbienceClip, calmWindVolume, "wind");
        rainAudioSource = CreateLoopingSource(rainAmbienceClip, 0f, "rain");
        cricketAudioSource = CreateLoopingSource(cricketAmbienceClip, 0f, "cricket");
        birdAudioSource = CreateLoopingSource(birdAmbienceClip, 0f, "bird");
    }

    private void OnEnable()
    {
        PlayIfStopped(windAudioSource);
        PlayIfStopped(rainAudioSource);
        PlayIfStopped(cricketAudioSource);
        PlayIfStopped(birdAudioSource);
    }

    private void OnDisable()
    {
        StopIfPlaying(windAudioSource);
        StopIfPlaying(rainAudioSource);
        StopIfPlaying(cricketAudioSource);
        StopIfPlaying(birdAudioSource);
    }

    private void Update()
    {
        WeatherManager.Weather weather = weatherManager.GetCurrentWeather();
        if (weather == null)
        {
            Debug.LogError("WeatherManager has no current weather.", weatherManager);
            enabled = false;
            return;
        }

        float targetWindVolume = weather.name == "Windy" ? windyVolume : calmWindVolume;
        windAudioSource.volume = MoveTowardsVolume(
            windAudioSource,
            targetWindVolume,
            windTransitionDuration,
            Mathf.Abs(windyVolume - calmWindVolume));

        float targetRainVolume = weather.name == "Rainy" ? rainyVolume : 0f;
        rainAudioSource.volume = MoveTowardsVolume(
            rainAudioSource,
            targetRainVolume,
            rainTransitionDuration,
            rainyVolume);

        float currentHour = timeManager.TimeOfDayHours;
        float cricketIntensity = GetTimeWindowIntensity(
            currentHour,
            cricketFadeInStartHour,
            cricketFadeInDurationHours,
            cricketFadeOutStartHour,
            cricketFadeOutDurationHours);
        cricketAudioSource.volume = cricketVolume * cricketIntensity;

        float birdIntensity = GetTimeWindowIntensity(
            currentHour,
            birdFadeInStartHour,
            birdFadeInDurationHours,
            birdFadeOutStartHour,
            birdFadeOutDurationHours);
        birdAudioSource.volume = birdVolume * birdIntensity;
    }

    private AudioSource CreateLoopingSource(AudioClip clip, float initialVolume, string ambienceName)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = initialVolume;
        AudioSettingsController.RouteAudioSource(source, GameAudioCategory.Ambience);

        if (clip == null)
        {
            Debug.LogWarning($"Assign a {ambienceName} ambience clip to AmbienceAudioController.", this);
        }
        else
        {
            source.Play();
        }

        return source;
    }

    private static float MoveTowardsVolume(AudioSource source, float targetVolume, float duration, float volumeRange)
    {
        if (duration <= 0f)
        {
            return targetVolume;
        }

        float volumeChangePerSecond = volumeRange / duration;
        return Mathf.MoveTowards(source.volume, targetVolume, volumeChangePerSecond * Time.deltaTime);
    }

    private static float GetTimeWindowIntensity(
        float currentHour,
        float fadeInStartHour,
        float fadeInDurationHours,
        float fadeOutStartHour,
        float fadeOutDurationHours)
    {
        float hoursFromFadeIn = Mathf.Repeat(currentHour - fadeInStartHour, 24f);
        float activeDuration = Mathf.Repeat(fadeOutStartHour - fadeInStartHour, 24f);

        if (activeDuration <= 0f)
        {
            return 0f;
        }

        float fadeInDuration = Mathf.Max(0f, Mathf.Min(fadeInDurationHours, activeDuration));
        float fadeOutDuration = Mathf.Max(0f, Mathf.Min(fadeOutDurationHours, 24f - activeDuration));

        if (fadeInDuration > 0f && hoursFromFadeIn < fadeInDuration)
        {
            return Mathf.Clamp01(hoursFromFadeIn / fadeInDuration);
        }

        if (hoursFromFadeIn < activeDuration)
        {
            return 1f;
        }

        float hoursFromFadeOut = Mathf.Repeat(currentHour - fadeOutStartHour, 24f);
        return fadeOutDuration > 0f && hoursFromFadeOut < fadeOutDuration
            ? Mathf.Clamp01(1f - hoursFromFadeOut / fadeOutDuration)
            : 0f;
    }

    private static void PlayIfStopped(AudioSource source)
    {
        if (source != null && source.clip != null && !source.isPlaying)
        {
            source.Play();
        }
    }

    private static void StopIfPlaying(AudioSource source)
    {
        if (source != null && source.isPlaying)
        {
            source.Stop();
        }
    }
}
