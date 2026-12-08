using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "Main Scene";
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject optionsPanel;

    private void Start()
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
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

        SceneManager.LoadScene(gameplaySceneName);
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
}
