using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

public sealed class TowerEndingController : MonoBehaviour
{
    private const string MainMenuSceneName = "Main Menu";

    [Header("Ending Conditions")]
    [SerializeField, Min(0.5f), Tooltip("Horizontal distance in meters from the highest lamp socket within which the ending can trigger.")]
    private float summitRadius = 3.5f;

    [SerializeField, Min(0f), Tooltip("Vertical distance in meters from the highest lamp socket within which the ending can trigger. The top platform sits below Lamp4's socket, so this needs to cover that gap.")]
    private float summitVerticalTolerance = 8f;

    [Header("Cinematic Drag")]
    [SerializeField, Min(0.5f), Tooltip("Duration in seconds of the drag upwards before the player is dropped.")]
    private float dragDuration = 7f;

    [SerializeField, Tooltip("World-space offset from the highest lamp socket to the end of the drag.")]
    private Vector3 dragOffset = new Vector3(0f, 16f, -24f);

    [Header("Drop")]
    [SerializeField, Min(0.5f), Tooltip("Seconds after the drop begins before the ending death is forced if the player has not died yet.")]
    private float dropTimeout = 12f;

    [Header("Debug")]
    [SerializeField, Tooltip("Testing only: treat every bulb socket as having its bulb installed.")]
    private bool debugIgnoreBulbCheck;

    private BulbSocket[] bulbSockets;
    private Vector3 summitPosition;

    private PlayerFallDeath player;
    private CharacterController characterController;
    private XRBaseInteractor[] playerInteractors;
    private LocomotionProvider[] playerLocomotionProviders;

    private bool hasTriggered;
    private bool dropStarted;
    private float dropElapsed;
    private bool forcedEndingDeath;

    private void Start()
    {
        if (!RefreshSockets())
        {
            Debug.LogError("TowerEndingController requires at least one BulbSocket in the scene.", this);
            enabled = false;
            return;
        }

        if (!TryFindPlayer())
        {
            Debug.LogError("TowerEndingController could not find a PlayerFallDeath in the scene.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (!hasTriggered)
        {
            if (!AreAllBulbsInstalled() || !IsPlayerAtSummit())
            {
                return;
            }

            hasTriggered = true;
            StartCoroutine(PlayEndingSequence());
            return;
        }

        if (!dropStarted || forcedEndingDeath)
        {
            return;
        }

        dropElapsed += Time.deltaTime;
        if (dropElapsed >= dropTimeout)
        {
            forcedEndingDeath = true;
            if (player != null)
            {
                player.ForceEndingDeath();
            }
            else if (Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                MainMenuController.RequestThanksScreen();
                SceneManager.LoadScene(MainMenuSceneName);
            }
        }
    }

    private bool RefreshSockets()
    {
        bulbSockets = FindObjectsByType<BulbSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (bulbSockets == null || bulbSockets.Length == 0)
        {
            return false;
        }

        float highestY = float.NegativeInfinity;
        foreach (BulbSocket socket in bulbSockets)
        {
            if (socket == null)
            {
                continue;
            }

            Vector3 position = socket.transform.position;
            if (position.y > highestY)
            {
                highestY = position.y;
                summitPosition = position;
            }
        }

        return true;
    }

    private bool TryFindPlayer()
    {
        player = FindFirstObjectByType<PlayerFallDeath>();
        if (player == null)
        {
            return false;
        }

        characterController = player.GetComponent<CharacterController>();
        if (characterController == null)
        {
            Debug.LogError("TowerEndingController requires the player to have a CharacterController.", this);
            return false;
        }

        playerInteractors = player.GetComponentsInChildren<XRBaseInteractor>(true);
        playerLocomotionProviders = player.GetComponentsInChildren<LocomotionProvider>(true);
        return true;
    }

    private bool AreAllBulbsInstalled()
    {
        if (debugIgnoreBulbCheck)
        {
            return true;
        }

        foreach (BulbSocket socket in bulbSockets)
        {
            if (socket == null)
            {
                continue;
            }

            if (!socket.HasBulb)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsPlayerAtSummit()
    {
        Vector3 offset = player.transform.position - summitPosition;
        float horizontalSqr = offset.x * offset.x + offset.z * offset.z;
        if (horizontalSqr > summitRadius * summitRadius)
        {
            return false;
        }

        return Mathf.Abs(offset.y) <= summitVerticalTolerance;
    }

    private IEnumerator PlayEndingSequence()
    {
        characterController.enabled = false;

        if (playerInteractors != null)
        {
            foreach (XRBaseInteractor interactor in playerInteractors)
            {
                if (interactor != null)
                {
                    interactor.enabled = false;
                }
            }
        }

        if (playerLocomotionProviders != null)
        {
            foreach (LocomotionProvider provider in playerLocomotionProviders)
            {
                if (provider != null && !IsTurnProvider(provider))
                {
                    provider.enabled = false;
                }
            }
        }

        player.enabled = false;

        Transform playerRoot = player.transform;
        Vector3 startPosition = playerRoot.position;
        Vector3 endPosition = summitPosition + dragOffset;

        float elapsed = 0f;
        while (elapsed < dragDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dragDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            playerRoot.position = Vector3.Lerp(startPosition, endPosition, eased);
            yield return null;
        }

        playerRoot.position = endPosition;

        characterController.enabled = true;
        if (playerLocomotionProviders != null)
        {
            foreach (LocomotionProvider provider in playerLocomotionProviders)
            {
                if (provider is GravityProvider)
                {
                    provider.enabled = true;
                }
            }
        }

        player.PrepareEndingFall();
        player.enabled = true;
        dropStarted = true;
        dropElapsed = 0f;
    }

    private static bool IsTurnProvider(LocomotionProvider provider)
    {
        return provider is SnapTurnProvider || provider is ContinuousTurnProvider;
    }
}
