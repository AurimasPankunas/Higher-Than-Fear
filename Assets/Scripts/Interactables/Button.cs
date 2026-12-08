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

    public UnityEvent onPressed, onReleased;
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Button" && !_deadTimeActive)
        {
            if (pressClip != null)
            {
                AudioSource.PlayClipAtPoint(pressClip, transform.position, pressVolume);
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
