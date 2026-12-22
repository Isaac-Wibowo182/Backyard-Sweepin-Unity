using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu logic. Attach to an empty GameObject in the MainMenu scene
/// and drag the buttons into the slots.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene to open when pressing Play (must be in File > Build Profiles / Build Settings)")]
    [SerializeField] private string mapSceneName = "Map";

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    private bool isLoading;

    private void Awake()
    {
        // If you came back from a paused game, make sure time is running again.
        Time.timeScale = 1f;

        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayClicked);
        }
        else
        {
            Debug.LogError("MainMenuController: Play Button is not assigned.", this);
        }

        if (quitButton != null)
        {
            // Application.Quit() does nothing in a browser, so hide the button on WebGL (itch.io).
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                quitButton.gameObject.SetActive(false);
            }
            else
            {
                quitButton.onClick.AddListener(OnQuitClicked);
            }
        }
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
    }

    private void OnPlayClicked()
    {
        if (isLoading) return; // ignore double clicks

        if (!Application.CanStreamedLevelBeLoaded(mapSceneName))
        {
            Debug.LogError($"MainMenuController: scene '{mapSceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }

        isLoading = true;

        //if (GameSession.Instance != null)
        //{
        //    GameSession.Instance.ResetRun(); // new run = tiles dug back to 0
        //}

        SceneManager.LoadScene(mapSceneName);
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}