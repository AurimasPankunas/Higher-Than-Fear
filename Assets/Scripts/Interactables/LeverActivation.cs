using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(HingeJoint))]
public class LeverActivation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HingeJoint hinge;
    [SerializeField] private Rigidbody leverBody;
    [SerializeField] private XRGrabInteractable grabInteractable;

    [Header("Locking")]
    [Tooltip("How close to the hinge's min limit the lever must get before it locks.")]
    [SerializeField] private float limitTolerance = 1f;

    [SerializeField]
    private bool isLocked;

    [Header("Pull Audio")]
    [SerializeField] private AudioClip pullClip;
    [SerializeField, Range(0f, 1f)] private float pullVolume = 0.8f;
    [SerializeField, Min(0.01f)] private float minAudioDistance = 1f;
    [SerializeField, Min(0.01f)] private float maxAudioDistance = 15f;

    public UnityEvent onLocked;

    private AudioSource pullAudioSource;

    private void Awake()
    {
        if (hinge == null)
            hinge = GetComponent<HingeJoint>();

        if (leverBody == null)
            leverBody = GetComponent<Rigidbody>();

        if (grabInteractable == null)
            grabInteractable = GetComponent<XRGrabInteractable>();

        if (pullClip != null)
        {
            pullAudioSource = gameObject.AddComponent<AudioSource>();
            pullAudioSource.playOnAwake = false;
            pullAudioSource.loop = false;
            pullAudioSource.spatialBlend = 1f;
            pullAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            pullAudioSource.minDistance = minAudioDistance;
            pullAudioSource.maxDistance = Mathf.Max(minAudioDistance, maxAudioDistance);
            pullAudioSource.dopplerLevel = 0f;
            AudioSettingsController.RouteAudioSource(pullAudioSource, GameAudioCategory.SFX);
        }
    }

    private void FixedUpdate()
    {
        if (isLocked || hinge == null || leverBody == null)
            return;

        // Lock the lever as soon as it reaches the hinge's minimum angle.
        if (hinge.angle <= hinge.limits.min + limitTolerance)
            LockLever();
    }

    private void LockLever()
    {
        isLocked = true;
        if (pullAudioSource != null)
            pullAudioSource.PlayOneShot(pullClip, pullVolume);

        onLocked?.Invoke();
        // Stop any residual physics motion.
        leverBody.linearVelocity = Vector3.zero;
        leverBody.angularVelocity = Vector3.zero;

        // Freeze the body so neither physics nor grabbing can move it.
        leverBody.constraints |= RigidbodyConstraints.FreezeAll;

        // Prevent the player from grabbing the lever again.
        if (grabInteractable != null)
            grabInteractable.enabled = false;
    }
}
