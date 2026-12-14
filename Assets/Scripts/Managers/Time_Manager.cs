using System;
using System.Collections;
using UnityEngine;

public class Time_Manager : MonoBehaviour
{
    // Skyboxes
    [SerializeField] private Texture2D skyboxNight;
    [SerializeField] private Texture2D skyboxSunrise;
    [SerializeField] private Texture2D skyboxDay;
    [SerializeField] private Texture2D skyboxSunset;

    // Gradients for light change
    [SerializeField] private Gradient gradientNightToSunrise;
    [SerializeField] private Gradient gradientSunriseToDay;
    [SerializeField] private Gradient gradientDayToSunset;
    [SerializeField] private Gradient gradientSunsetToNight;

    [SerializeField, Min(0f)] private float fogNightDensity = 0.06f;
    [SerializeField, Min(0f)] private float fogTwilightDensity = 0.02f;
    [SerializeField, Min(0f)] private float fogDayDensity = 0.005f;

    [SerializeField] private Light directionalLight;

    [Header("Weather Visuals")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField, Min(0.01f)] private float weatherTransitionDuration = 4f;
    [SerializeField, Min(0f)] private float rainyFogDensityBoost = 0.06f;
    [SerializeField] private Color rainyFogColor = new Color(0.17f, 0.2f, 0.24f, 1f);
    [SerializeField, Range(0f, 8f)] private float rainySkyExposure = 0.35f;
    [SerializeField] private Color rainySkyTint = new Color(0.32f, 0.35f, 0.4f, 1f);
    [SerializeField, Range(0f, 1f)] private float rainyLightDimming = 0.45f;
    [SerializeField, Range(0f, 1f)] private float windyVisualStrength = 0.3f;

    private Material originalSkybox;
    private Material runtimeSkybox;

    private float baseFogDensity;
    private Color baseFogColor;
    private float baseAmbientIntensity;
    private float baseDirectionalLightIntensity;

    private float baseSkyExposure1;
    private float baseSkyExposure2;
    private Color baseSkyTint1;
    private Color baseSkyTint2;

    private float weatherVisualStrength;

    [SerializeField] private int minutes;
    public int Minutes
    {
        get { return minutes; }
        set { minutes = value; OnMinuteChange(value); }
    }

    [SerializeField] private int hours;
    public int Hours
    {
        get { return hours; }
        set { hours = value; OnHoursChange(value); }
    }

    public float TimeOfDayHours => hours + (minutes + Mathf.Clamp01(tempSecond)) / 60f;

    [SerializeField] private int days;
    public int Days
    {
        get { return days; }
        set { days = value; }
    }

    private float tempSecond;

    private void Awake()
    {
        if (weatherManager == null)
        {
            weatherManager = FindAnyObjectByType<WeatherManager>();
        }
    }

    private void OnEnable()
    {
        originalSkybox = RenderSettings.skybox;
        if (originalSkybox != null)
        {
            runtimeSkybox = new Material(originalSkybox);
            RenderSettings.skybox = runtimeSkybox;

            // Remember the authored sky values so weather can tint and dim the sky.
            baseSkyExposure1 = runtimeSkybox.GetFloat("_Exposure1");
            baseSkyExposure2 = runtimeSkybox.GetFloat("_Exposure2");
            baseSkyTint1 = runtimeSkybox.GetColor("_Tint1");
            baseSkyTint2 = runtimeSkybox.GetColor("_Tint2");
        }
    }

    private void OnDisable()
    {
        if (runtimeSkybox == null)
        {
            return;
        }

        if (RenderSettings.skybox == runtimeSkybox)
        {
            RenderSettings.skybox = originalSkybox;
        }

        Destroy(runtimeSkybox);
        runtimeSkybox = null;
    }

    private void Start()
    {
        baseFogDensity = GetFogDensityForHour(hours);
        baseFogColor = RenderSettings.fogColor;
        baseAmbientIntensity = RenderSettings.ambientIntensity;
        if (directionalLight != null)
        {
            baseDirectionalLightIntensity = directionalLight.intensity;
        }

        ApplyWeatherVisuals();
    }

    public void Update()
    {
        tempSecond += Time.deltaTime;
        if(tempSecond >= 1f)
        {
            tempSecond = 0f;
            Minutes = minutes + 1;
        }

        UpdateWeatherVisuals();
    }

    private void OnMinuteChange(int value)
    {
        if (directionalLight != null)
        {
            directionalLight.transform.Rotate(Vector3.up, (1f / 1440f) * 360f, Space.World);
        }
        if (value >= 60)
        {
            minutes = 0;
            Hours = hours + 1;
            if (hours >= 24)
            {
                Hours = 0;
                Days++;
            }
        }
    }

    private void OnHoursChange(int value)
    {
        // Change skybox and light based on the hour of the day
        // 6 AM - Sunrise
        if (value == 6)
        {
            StartCoroutine(LerpSkyBox(skyboxNight, skyboxSunrise, 90f));
            StartCoroutine(LerpLight(gradientNightToSunrise, fogTwilightDensity, 90f));
        } // 8 AM - Day
        else if (value == 8)
        {
            StartCoroutine(LerpSkyBox(skyboxSunrise, skyboxDay, 90f));
            StartCoroutine(LerpLight(gradientSunriseToDay, fogDayDensity, 90f));
        } // 6 PM - Sunset
        else if (value == 18)
        {
            StartCoroutine(LerpSkyBox(skyboxDay, skyboxSunset, 90f));
            StartCoroutine(LerpLight(gradientDayToSunset, fogTwilightDensity, 90f));
        } // 8 PM - Night
        else if (value == 20)
        {
            StartCoroutine(LerpSkyBox(skyboxSunset, skyboxNight, 90f));
            StartCoroutine(LerpLight(gradientSunsetToNight, fogNightDensity, 90f));
        }
    }

    private IEnumerator LerpSkyBox(Texture2D a, Texture2D b, float duration)
    {
        runtimeSkybox.SetTexture("_Texture1", a);
        runtimeSkybox.SetTexture("_Texture2", b);
        runtimeSkybox.SetFloat("_Blend", 0f);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            runtimeSkybox.SetFloat("_Blend", t / duration);
            yield return null;
        }
        runtimeSkybox.SetTexture("_Texture1", b);
        runtimeSkybox.SetTexture("_Texture2", b);
        runtimeSkybox.SetFloat("_Blend", 0f);
    }

    private IEnumerator LerpLight(Gradient lightGradient, float targetFogDensity, float duration)
    {
        float startingFogDensity = baseFogDensity;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float blend = t / duration;
            Color lightColor = lightGradient.Evaluate(blend);
            if (directionalLight != null)
            {
                directionalLight.color = lightColor;
            }

            // Update the day/night baseline; weather is applied on top of it later this frame.
            baseFogColor = lightColor;
            baseFogDensity = Mathf.Lerp(startingFogDensity, targetFogDensity, blend);
            yield return null;
        }
        Color finalLightColor = lightGradient.Evaluate(1f);
        if (directionalLight != null)
        {
            directionalLight.color = finalLightColor;
        }
        baseFogColor = finalLightColor;
        baseFogDensity = targetFogDensity;
    }

    private float GetFogDensityForHour(int hour)
    {
        if (hour >= 20 || hour < 6)
        {
            return fogNightDensity;
        }

        if ((hour >= 6 && hour < 8) || (hour >= 18 && hour < 20))
        {
            return fogTwilightDensity;
        }

        return fogDayDensity;
    }

    private void UpdateWeatherVisuals()
    {
        float targetStrength = 0f;
        WeatherManager.Weather weather = weatherManager != null ? weatherManager.GetCurrentWeather() : null;
        if (weather != null)
        {
            if (weather.name == "Rainy")
            {
                targetStrength = 1f;
            }
            else if (weather.name == "Windy")
            {
                targetStrength = windyVisualStrength;
            }
        }

        // Blend weather in and out so the sky and fog do not change abruptly.
        weatherVisualStrength = Mathf.MoveTowards(
            weatherVisualStrength,
            targetStrength,
            Time.deltaTime / Mathf.Max(0.01f, weatherTransitionDuration));

        ApplyWeatherVisuals();
    }

    private void ApplyWeatherVisuals()
    {
        float strength = weatherVisualStrength;

        // Fog is applied on top of the current day/night baseline so both systems can run together.
        RenderSettings.fogDensity = baseFogDensity + rainyFogDensityBoost * strength;
        RenderSettings.fogColor = Color.Lerp(baseFogColor, rainyFogColor, strength);
        RenderSettings.ambientIntensity = Mathf.Lerp(
            baseAmbientIntensity,
            baseAmbientIntensity * (1f - rainyLightDimming),
            strength);

        if (directionalLight != null)
        {
            directionalLight.intensity = Mathf.Lerp(
                baseDirectionalLightIntensity,
                baseDirectionalLightIntensity * (1f - rainyLightDimming),
                strength);
        }

        if (runtimeSkybox != null)
        {
            float exposure = Mathf.Lerp(baseSkyExposure1, rainySkyExposure, strength);
            runtimeSkybox.SetFloat("_Exposure1", exposure);
            runtimeSkybox.SetFloat("_Exposure2", Mathf.Lerp(baseSkyExposure2, rainySkyExposure, strength));
            runtimeSkybox.SetColor("_Tint1", Color.Lerp(baseSkyTint1, rainySkyTint, strength));
            runtimeSkybox.SetColor("_Tint2", Color.Lerp(baseSkyTint2, rainySkyTint, strength));
        }
    }
}
