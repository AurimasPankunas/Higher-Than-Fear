using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;

public sealed class PlayerFallDeath : MonoBehaviour
{
    private const string MainMenuSceneName = "Main Menu";

    [SerializeField, Min(0.1f), Tooltip("Vertical distance in meters the player must fall before dying.")]
    private float fallDistance = 8f;

    [SerializeField, Min(0f), Tooltip("Minimum fall distance in meters before playing the landing impact.")]
    private float minimumImpactFallDistance = 1f;

    [SerializeField] private AudioClip landingImpactClip;
    [SerializeField, Range(0f, 1f), Tooltip("Volume for landings that do not trigger death.")]
    private float nonLethalLandingImpactVolume = 0.35f;

    [SerializeField, Range(0f, 1f), Tooltip("Volume for landings that trigger death.")]
    private float lethalLandingImpactVolume = 0.8f;

    private static AudioSource sharedLandingAudioSource;
    private CharacterController characterController;
    private LocomotionProvider[] locomotionProviders;
    private XRBaseInteractor[] interactors;
    private float fallStartHeight;
    private bool isFalling;
    private bool shouldDieOnLanding;
    private bool isDead;
    private bool endingDeathRequested;

    public bool IsDead => isDead;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            Debug.LogError("PlayerFallDeath requires a CharacterController.", this);
            enabled = false;
            return;
        }

        if (fallDistance <= 0f)
        {
            Debug.LogError("PlayerFallDeath fall distance must be greater than zero.", this);
            enabled = false;
            return;
        }

        if (landingImpactClip == null)
        {
            Debug.LogError("PlayerFallDeath requires a landing impact clip.", this);
        }

        locomotionProviders = GetComponents<LocomotionProvider>();
        interactors = GetComponentsInChildren<XRBaseInteractor>(true);
        fallStartHeight = transform.position.y;
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        bool isGrounded = characterController.isGrounded;
        if (!endingDeathRequested && IsClimbing() && !shouldDieOnLanding)
        {
            ResetFallTracking();
            return;
        }

        float currentHeight = transform.position.y;
        if (!isFalling && !isGrounded)
        {
            isFalling = true;
            fallStartHeight = currentHeight;
        }

        if (isFalling)
        {
            fallStartHeight = Mathf.Max(fallStartHeight, currentHeight);
            if (fallStartHeight - currentHeight >= fallDistance)
            {
                shouldDieOnLanding = true;
            }
        }

        if (isGrounded)
        {
            if (isFalling && fallStartHeight - currentHeight >= minimumImpactFallDistance)
            {
                PlayLandingImpact();
            }

            if (shouldDieOnLanding)
            {
                Die();
            }
            else
            {
                ResetFallTracking();
            }
        }
    }

    private bool IsClimbing()
    {
        foreach (XRBaseInteractor interactor in interactors)
        {
            foreach (IXRSelectInteractable interactable in interactor.interactablesSelected)
            {
                if (interactable is ClimbInteractable)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void ResetFallTracking()
    {
        isFalling = false;
        shouldDieOnLanding = false;
        fallStartHeight = transform.position.y;
    }

    private void PlayLandingImpact()
    {
        if (landingImpactClip == null)
        {
            return;
        }

        float volume = shouldDieOnLanding
            ? lethalLandingImpactVolume
            : nonLethalLandingImpactVolume;
        GetSharedLandingAudioSource().PlayOneShot(landingImpactClip, volume);
    }

    private static AudioSource GetSharedLandingAudioSource()
    {
        if (sharedLandingAudioSource != null)
        {
            return sharedLandingAudioSource;
        }

        GameObject audioObject = new GameObject("Player Landing Audio");
        DontDestroyOnLoad(audioObject);

        sharedLandingAudioSource = audioObject.AddComponent<AudioSource>();
        sharedLandingAudioSource.playOnAwake = false;
        sharedLandingAudioSource.loop = false;
        sharedLandingAudioSource.spatialBlend = 0f;
        sharedLandingAudioSource.dopplerLevel = 0f;
        AudioSettingsController.RouteAudioSource(sharedLandingAudioSource, GameAudioCategory.SFX);
        return sharedLandingAudioSource;
    }

    public void PrepareEndingFall()
    {
        endingDeathRequested = true;
        isFalling = false;
        shouldDieOnLanding = false;
        fallStartHeight = transform.position.y;
    }

    public void ForceEndingDeath()
    {
        if (isDead)
        {
            return;
        }

        endingDeathRequested = true;
        Die();
    }

    private void Die()
    {
        isDead = true;
        foreach (LocomotionProvider provider in locomotionProviders)
        {
            provider.enabled = false;
        }

        characterController.enabled = false;
        if (!Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
        {
            Debug.LogError(
                $"Main menu scene '{MainMenuSceneName}' is not enabled in Build Settings.",
                this);
            return;
        }

        if (endingDeathRequested)
        {
            MainMenuController.RequestThanksScreen();
        }
        else
        {
            MainMenuController.RequestDeathScreen();
        }

        SceneManager.LoadScene(MainMenuSceneName);
    }
}
