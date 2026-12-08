using UnityEngine;
using UnityEngine.Events;
using System.Collections;
public class Button : MonoBehaviour
{

    public float deadTime = 1.0f;
    private bool _deadTimeActive = false;

    [Header("Press Audio")]
    [SerializeField] private AudioClip pressClip;
    [SerializeField, Range(0f, 1f)] private float pressVolume = 0.8f;

    private AudioSource pressAudioSource;

    public UnityEvent onPressed, onReleased;

    private void Awake()
    {
        if (pressClip == null)
        {
            return;
        }

        pressAudioSource = gameObject.AddComponent<AudioSource>();
        pressAudioSource.playOnAwake = false;
        pressAudioSource.spatialBlend = 1f;
        AudioSettingsController.RouteAudioSource(pressAudioSource, GameAudioCategory.SFX);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Button" && !_deadTimeActive)
        {
            if (pressClip != null && pressAudioSource != null)
            {
                pressAudioSource.PlayOneShot(pressClip, pressVolume);
            }

            onPressed?.Invoke();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "Button" && !_deadTimeActive)
        {
            onReleased?.Invoke();

            StartCoroutine(WaitForDeadTime());
        }
    }

    IEnumerator WaitForDeadTime()
    {
        _deadTimeActive = true;
        yield return new WaitForSeconds(deadTime);
        _deadTimeActive = false;
    }

}
