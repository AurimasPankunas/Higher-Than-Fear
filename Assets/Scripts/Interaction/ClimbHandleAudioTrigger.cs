using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;

public sealed class ClimbHandleAudioTrigger : MonoBehaviour
{
    private enum PlaybackMode
    {
        OncePerPlaySession,
        EveryGrab
    }

    [FormerlySerializedAs("targetHandle")]
    [SerializeField] private Transform handleGroup;
    [SerializeField] private AudioClip creakClip;
    [SerializeField] private PlaybackMode playbackMode = PlaybackMode.OncePerPlaySession;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [SerializeField, Min(0.01f)] private float minDistance = 1f;
    [SerializeField, Min(0.01f)] private float maxDistance = 25f;

    private ClimbInteractable climbable;
    private Collider[] handleColliders;
    private readonly Dictionary<Collider, AudioSource> audioSources = new Dictionary<Collider, AudioSource>();
    private bool hasPlayed;

    private void Awake()
    {
        if (handleGroup == null || creakClip == null)
        {
            Debug.LogError("ClimbHandleAudioTrigger requires a handle group and creak clip.", this);
            enabled = false;
            return;
        }

        climbable = handleGroup.GetComponentInParent<ClimbInteractable>();
        if (climbable == null)
        {
            Debug.LogError("The handle group must be under a ClimbInteractable.", handleGroup);
            enabled = false;
            return;
        }

        handleColliders = handleGroup.GetComponentsInChildren<Collider>(true);
        if (handleColliders.Length == 0 || !HandleGroupHasClimbCollider())
        {
            Debug.LogError("The handle group must contain a collider used by its ClimbInteractable.", handleGroup);
            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        if (climbable != null)
        {
            climbable.selectEntered.AddListener(OnSelectEntered);
        }
    }

    private void OnDisable()
    {
        if (climbable != null)
        {
            climbable.selectEntered.RemoveListener(OnSelectEntered);
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        Vector3 handPosition = args.interactorObject.GetAttachTransform(climbable).position;
        Collider nearestCollider = FindNearestClimbCollider(handPosition);
        if (nearestCollider == null || !ContainsHandleCollider(nearestCollider))
        {
            return;
        }

        if (playbackMode == PlaybackMode.OncePerPlaySession && hasPlayed)
        {
            return;
        }

        AudioSource audioSource = GetOrCreateAudioSource(nearestCollider);
        audioSource.transform.position = nearestCollider.ClosestPoint(handPosition);
        hasPlayed = true;
        audioSource.PlayOneShot(creakClip, volume);
    }

    private AudioSource GetOrCreateAudioSource(Collider handleCollider)
    {
        if (audioSources.TryGetValue(handleCollider, out AudioSource audioSource) && audioSource != null)
        {
            return audioSource;
        }

        GameObject audioObject = new GameObject("Climb Handle Audio Source");
        audioObject.transform.SetParent(handleCollider.transform, false);

        audioSource = audioObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = Mathf.Max(minDistance, maxDistance);
        audioSource.dopplerLevel = 0f;
        AudioSettingsController.RouteAudioSource(audioSource, GameAudioCategory.SFX);

        audioSources[handleCollider] = audioSource;
        return audioSource;
    }

    private bool HandleGroupHasClimbCollider()
    {
        IReadOnlyList<Collider> colliders = GetClimbColliders();
        foreach (Collider collider in handleColliders)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                if (colliders[i] == collider)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool ContainsHandleCollider(Collider candidate)
    {
        foreach (Collider handleCollider in handleColliders)
        {
            if (handleCollider == candidate)
            {
                return true;
            }
        }

        return false;
    }

    private Collider FindNearestClimbCollider(Vector3 position)
    {
        IReadOnlyList<Collider> colliders = GetClimbColliders();
        Collider nearest = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        for (int i = 0; i < colliders.Count; i++)
        {
            Collider candidate = colliders[i];
            if (candidate == null || !candidate.enabled || !candidate.gameObject.activeInHierarchy)
            {
                continue;
            }

            float distanceSquared = (candidate.ClosestPoint(position) - position).sqrMagnitude;
            if (distanceSquared < nearestDistanceSquared)
            {
                nearestDistanceSquared = distanceSquared;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private IReadOnlyList<Collider> GetClimbColliders()
    {
        return climbable.colliders.Count > 0
            ? climbable.colliders
            : (IReadOnlyList<Collider>)climbable.GetComponentsInChildren<Collider>();
    }
}
