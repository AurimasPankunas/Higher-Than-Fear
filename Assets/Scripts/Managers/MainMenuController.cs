using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "Main Scene";
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject deathScreenPanel;
    [SerializeField] private GameObject thanksScreenPanel;

    private static bool deathScreenRequested;
    private static bool thanksScreenRequested;
    private bool isLoadingScene;

    private void Start()
    {
        bool showThanksScreen = thanksScreenRequested;
        bool showDeathScreen = !showThanksScreen && deathScreenRequested;
        deathScreenRequested = false;
        thanksScreenRequested = false;

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(!showThanksScreen && !showDeathScreen);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        if (thanksScreenPanel != null)
        {
            thanksScreenPanel.SetActive(showThanksScreen);
        }
        else if (showThanksScreen)
        {
            Debug.LogError("MainMenuController requires a thanks screen panel for ending transitions.", this);
        }

        if (deathScreenPanel != null)
        {
            deathScreenPanel.SetActive(showDeathScreen);
        }
        else if (showDeathScreen)
        {
            Debug.LogError("MainMenuController requires a death screen panel for death transitions.", this);
        }
    }

    public static void RequestDeathScreen()
    {
        deathScreenRequested = true;
    }

    public static void RequestThanksScreen()
    {
        thanksScreenRequested = true;
    }

    public void CloseThanksScreen()
    {
        if (thanksScreenPanel != null)
        {
            thanksScreenPanel.SetActive(false);
        }

        if (mainMenuPanel == null)
        {
            Debug.LogError("MainMenuController requires a reference to the main menu panel.", this);
            return;
        }

        SetMenuPanels(mainMenuVisible: true, optionsVisible: false);
    }

    public void OpenOptions()
    {
        SetMenuPanels(mainMenuVisible: false, optionsVisible: true);
    }

    public void CloseOptions()
    {
        SetMenuPanels(mainMenuVisible: true, optionsVisible: false);
    }

    public void StartGame()
    {
        if (isLoadingScene)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("MainMenuController requires a gameplay scene name.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError(
                $"Gameplay scene '{gameplaySceneName}' is not enabled in Build Settings.",
                this);
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("MainMenuController requires an active Main Camera to show the loading screen.", this);
            return;
        }

        isLoadingScene = true;
        StartCoroutine(LoadGameplayScene(mainCamera));
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetMenuPanels(bool mainMenuVisible, bool optionsVisible)
    {
        if (mainMenuPanel == null || optionsPanel == null)
        {
            Debug.LogError("MainMenuController requires references to the main menu and options panels.", this);
            return;
        }

        mainMenuPanel.SetActive(mainMenuVisible);
        optionsPanel.SetActive(optionsVisible);
    }

    private IEnumerator LoadGameplayScene(Camera mainCamera)
    {
        GameObject blackout = new GameObject(
            "Loading Blackout",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(Image));

        RectTransform blackoutTransform = blackout.GetComponent<RectTransform>();
        blackoutTransform.SetParent(mainCamera.transform, false);
        blackoutTransform.localPosition = new Vector3(0f, 0f, 0.25f);
        blackoutTransform.localScale = Vector3.one * 0.01f;
        blackoutTransform.sizeDelta = new Vector2(1000f, 1000f);

        Canvas canvas = blackout.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = mainCamera;
        canvas.overrideSorting = true;
        canvas.sortingOrder = short.MaxValue;

        Image image = blackout.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        yield return new WaitForEndOfFrame();

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(gameplaySceneName);
        if (loadOperation == null)
        {
            Debug.LogError($"Could not start loading gameplay scene '{gameplaySceneName}'.", this);
            Destroy(blackout);
            isLoadingScene = false;

            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(true);
            }

            yield break;
        }

        while (!loadOperation.isDone)
        {
            yield return null;
        }
    }
}
