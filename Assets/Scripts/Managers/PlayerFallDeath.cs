using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;

public sealed class PlayerFallDeath : MonoBehaviour
{
    [SerializeField, Min(0.1f), Tooltip("Vertical distance in meters the player must fall before dying.")]
    private float fallDistance = 8f;
    [SerializeField, Tooltip("World-space UI panel shown after the player dies.")]
    private GameObject deathScreenPanel;

    private CharacterController characterController;
    private LocomotionProvider[] locomotionProviders;
    private XRBaseInteractor[] interactors;
    private float fallStartHeight;
    private bool isFalling;
    private bool shouldDieOnLanding;
    private bool isDead;
    private bool isReloading;

    private void Awake()
    {
        if (deathScreenPanel != null)
        {
            deathScreenPanel.SetActive(false);
        }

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
        if (IsClimbing() && !shouldDieOnLanding)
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

    private void Die()
    {
        isDead = true;
        foreach (LocomotionProvider provider in locomotionProviders)
        {
            provider.enabled = false;
        }

        characterController.enabled = false;
        if (deathScreenPanel == null)
        {
            Debug.LogError("PlayerFallDeath requires a death screen panel.", this);
            return;
        }

        deathScreenPanel.SetActive(true);
    }

    public void Retry()
    {
        if (!isDead || isReloading)
        {
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!Application.CanStreamedLevelBeLoaded(activeScene.name))
        {
            Debug.LogError(
                $"Gameplay scene '{activeScene.name}' is not enabled in Build Settings.",
                this);
            return;
        }

        isReloading = true;
        SceneManager.LoadScene(activeScene.name);
    }
}
