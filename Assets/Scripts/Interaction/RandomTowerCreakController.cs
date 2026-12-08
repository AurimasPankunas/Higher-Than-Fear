using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;

public sealed class RandomTowerCreakController : MonoBehaviour
{
    [Header("Climbables")]
    [SerializeField] private ClimbInteractable[] ladderClimbables;

    [Header("Creak Audio")]
    [SerializeField] private AudioClip creakClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [SerializeField, Min(0.01f)] private float minDistance = 1f;
    [SerializeField, Min(0.01f)] private float maxDistance = 25f;

    [Header("Random Timing (Active Climbing Seconds)")]
    [SerializeField, Min(0f)] private float minTimeBeforeFirstCreak = 15f;
    [SerializeField, Min(0f)] private float maxTimeBeforeFirstCreak = 45f;
    [SerializeField, Min(0f)] private float minTimeBetweenCreaks = 30f;
    [SerializeField, Min(0f)] private float maxTimeBetweenCreaks = 75f;

    private readonly HashSet<ClimbInteractable> subscribedClimbables = new HashSet<ClimbInteractable>();
    private readonly Dictionary<IXRSelectInteractor, ClimbInteractable> activeClimbers =
        new Dictionary<IXRSelectInteractor, ClimbInteractable>();

    private AudioSource audioSource;
    private float timeUntilNextCreak;
    private int creaksPlayed;

    private const int CreaksPerPlaySession = 2;

    private void Awake()
    {
        if (creakClip == null || ladderClimbables == null || ladderClimbables.Length == 0)
        {
            Debug.LogError("RandomTowerCreakController requires a creak clip and ladder climbable references.", this);
            enabled = false;
            return;
        }

        foreach (ClimbInteractable climbable in ladderClimbables)
        {
            if (climbable != null)
            {
                subscribedClimbables.Add(climbable);
            }
        }

        if (subscribedClimbables.Count == 0)
        {
            Debug.LogError("RandomTowerCreakController needs at least one valid ladder ClimbInteractable.", this);
            enabled = false;
            return;
        }

        timeUntilNextCreak = Random.Range(minTimeBeforeFirstCreak, maxTimeBeforeFirstCreak);
        CreateAudioSource();
    }

    private void OnEnable()
    {
        foreach (ClimbInteractable climbable in subscribedClimbables)
        {
            climbable.selectEntered.AddListener(OnSelectEntered);
            climbable.selectExited.AddListener(OnSelectExited);

            foreach (IXRSelectInteractor interactor in climbable.interactorsSelecting)
            {
                activeClimbers[interactor] = climbable;
            }
        }
    }

    private void OnDisable()
    {
        foreach (ClimbInteractable climbable in subscribedClimbables)
        {
            climbable.selectEntered.RemoveListener(OnSelectEntered);
            climbable.selectExited.RemoveListener(OnSelectExited);
        }

        activeClimbers.Clear();

        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    private void Update()
    {
        if (creaksPlayed >= CreaksPerPlaySession || activeClimbers.Count == 0)
        {
            return;
        }

        timeUntilNextCreak -= Time.deltaTime;
        if (timeUntilNextCreak > 0f)
        {
            return;
        }

        PlayCreakAtActiveHand();
        creaksPlayed++;

        if (creaksPlayed < CreaksPerPlaySession)
        {
            timeUntilNextCreak = Random.Range(minTimeBetweenCreaks, maxTimeBetweenCreaks);
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (args.interactableObject is ClimbInteractable climbable && subscribedClimbables.Contains(climbable))
        {
            activeClimbers[args.interactorObject] = climbable;
        }
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (args.interactableObject is ClimbInteractable climbable
            && activeClimbers.TryGetValue(args.interactorObject, out ClimbInteractable activeClimbable)
            && activeClimbable == climbable)
        {
            activeClimbers.Remove(args.interactorObject);
        }
    }

    private void CreateAudioSource()
    {
        GameObject audioObject = new GameObject("Random Tower Creak Audio Source");
        audioObject.transform.SetParent(transform, false);

        audioSource = audioObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = Mathf.Max(minDistance, maxDistance);
        audioSource.dopplerLevel = 0f;
        AudioSettingsController.RouteAudioSource(audioSource, GameAudioCategory.SFX);
    }

    private void PlayCreakAtActiveHand()
    {
        foreach (KeyValuePair<IXRSelectInteractor, ClimbInteractable> activeClimber in activeClimbers)
        {
            audioSource.transform.position =
                activeClimber.Key.GetAttachTransform(activeClimber.Value).position;
            audioSource.PlayOneShot(creakClip, volume);
            return;
        }
    }
}
