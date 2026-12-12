using UnityEngine;

public sealed class MenuButtonClickSound : MonoBehaviour
{
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.75f;

    private static AudioSource sharedAudioSource;

    private void Awake()
    {
        if (clickClip == null)
        {
            Debug.LogError("MenuButtonClickSound requires a click clip.", this);
        }
    }

    public void PlayClick()
    {
        if (clickClip == null)
        {
            return;
        }

        GetSharedAudioSource().PlayOneShot(clickClip, Mathf.Clamp01(volume));
    }

    private static AudioSource GetSharedAudioSource()
    {
        if (sharedAudioSource != null)
        {
            return sharedAudioSource;
        }

        GameObject audioObject = new GameObject("Menu UI Audio");
        DontDestroyOnLoad(audioObject);

        sharedAudioSource = audioObject.AddComponent<AudioSource>();
        sharedAudioSource.playOnAwake = false;
        sharedAudioSource.loop = false;
        sharedAudioSource.spatialBlend = 0f;
        sharedAudioSource.dopplerLevel = 0f;
        AudioSettingsController.RouteAudioSource(sharedAudioSource, GameAudioCategory.SFX);
        return sharedAudioSource;
    }
}
