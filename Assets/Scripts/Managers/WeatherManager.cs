using System.Collections;
using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    /// <summary>
    /// Cardinal direction the wind travels toward, using Unity's horizontal world axes.
    /// </summary>
    public enum WindDirection
    {
        North,
        East,
        South,
        West
    }

    /// <summary>
    /// Represents a weather condition with its properties.
    /// </summary>
    [System.Serializable]
    public class Weather
    {
        public string name;
        // The first enum value is North, so older scene data with no saved direction defaults north.
        public WindDirection windDirection;

        /// <summary>Creates a weather value; omitted wind directions default to North.</summary>
        public Weather(string name, WindDirection windDirection = WindDirection.North)
        {
            this.name = name;
            this.windDirection = windDirection;
        }
    }

    [Header("Random Weather")]
    [SerializeField, Min(0f)] private float calmDurationMin = 120f;
    [SerializeField, Min(0f)] private float calmDurationMax = 300f;
    [SerializeField, Min(0f)] private float eventDurationMin = 60f;
    [SerializeField, Min(0f)] private float eventDurationMax = 90f;

    [Header("Rain Particles")]
    [SerializeField] private ParticleSystem rainParticles;

    /// <summary>
    /// The current weather condition.
    /// </summary>
    [SerializeField] private Weather currentWeather = new Weather("Sunny");

    private float timeUntilNextChange;
    private bool isEventActive;
    private Coroutine disableRainRoutine;

    /// <summary>
    /// Returns the current weather condition.
    /// </summary>
    /// <returns>The current weather condition.</returns>
    public Weather GetCurrentWeather()
    {
        return currentWeather;
    }

    /// <summary>
    /// Returns the horizontal direction the wind travels toward as a unit vector.
    /// </summary>
    public Vector3 GetWindDirectionVector()
    {
        // Convert the inspector-friendly compass setting to a unit vector in world space.
        return currentWeather.windDirection switch
        {
            WindDirection.East => Vector3.right,
            WindDirection.South => Vector3.back,
            WindDirection.West => Vector3.left,
            _ => Vector3.forward
        };
    }

    /// <summary>
    /// Sets the current weather condition.
    /// </summary>
    /// <param name="name">The name of the weather condition.</param>
    /// <param name="windDirection">The compass direction the wind travels toward.</param>
    public void SetWeather(string name, WindDirection windDirection = WindDirection.North)
    {
        currentWeather = new Weather(name, windDirection);
        SetRainParticlesActive(name == "Rainy");
    }

    private void Start()
    {
        SetWeather("Sunny", GetRandomWindDirection());
        timeUntilNextChange = GetRandomDuration(calmDurationMin, calmDurationMax);
    }

    private void Update()
    {
        timeUntilNextChange -= Time.deltaTime;
        if (timeUntilNextChange > 0f)
        {
            return;
        }

        if (!isEventActive)
        {
            // Start a random wind or rain event for a random duration.
            isEventActive = true;
            timeUntilNextChange = GetRandomDuration(eventDurationMin, eventDurationMax);
            string eventName = Random.Range(0, 2) == 0 ? "Windy" : "Rainy";
            SetWeather(eventName, GetRandomWindDirection());
            Debug.Log($"Weather changed to {eventName}");
        }
        else
        {
            // Return to calm weather for a random duration before the next event.
            isEventActive = false;
            timeUntilNextChange = GetRandomDuration(calmDurationMin, calmDurationMax);
            SetWeather("Sunny", GetRandomWindDirection());
            Debug.Log("Weather changed to Sunny");
        }
    }

    private static float GetRandomDuration(float min, float max)
    {
        return Random.Range(Mathf.Min(min, max), Mathf.Max(min, max));
    }

    private static WindDirection GetRandomWindDirection()
    {
        return (WindDirection)Random.Range(0, 4);
    }

    private void SetRainParticlesActive(bool active)
    {
        if (rainParticles == null)
        {
            return;
        }

        if (active)
        {
            if (disableRainRoutine != null)
            {
                StopCoroutine(disableRainRoutine);
                disableRainRoutine = null;
            }

            // The rain object starts disabled in the scene, so enable it before playing.
            if (!rainParticles.gameObject.activeSelf)
            {
                rainParticles.gameObject.SetActive(true);
            }

            rainParticles.Play();
            return;
        }

        if (!rainParticles.gameObject.activeSelf)
        {
            return;
        }

        // Let raindrops already in the air finish falling before hiding the emitter.
        rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (disableRainRoutine != null)
        {
            StopCoroutine(disableRainRoutine);
        }

        disableRainRoutine = StartCoroutine(DisableRainWhenFinished());
    }

    private IEnumerator DisableRainWhenFinished()
    {
        yield return null;

        while (rainParticles != null && rainParticles.particleCount > 0)
        {
            yield return null;
        }

        if (rainParticles != null && currentWeather.name != "Rainy")
        {
            rainParticles.gameObject.SetActive(false);
        }

        disableRainRoutine = null;
    }
}
