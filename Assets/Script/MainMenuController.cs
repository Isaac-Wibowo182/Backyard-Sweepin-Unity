using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu logic. Attach to an empty GameObject in the MainMenu scene
/// and drag the buttons into the slots.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene to open when pressing Continue (must be in File > Build Profiles / Build Settings)")]
    [SerializeField] private string mapSceneName = "Map";

    [Header("Buttons")]
    [SerializeField] private Button playButton; // a new run
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button quitButton;

    private Transform canvas; // the menus open here

    private void Awake()
    {
        // If you came back from a paused game, make sure time is running again.
        Time.timeScale = 1f;
        canvas = GetComponentInParent<Canvas>().transform;

        Connect(playButton, () => NewRunCard.Open(canvas));
        Connect(continueButton, OnContinueClicked);
        Connect(settingsButton, () => Popups.OpenSettings(canvas, false));
        Connect(leaderboardButton, () => LeaderboardCard.Open(canvas));
        Connect(quitButton, OnQuitClicked);

        PixelUI.SetUsable(continueButton, GameProgress.InRun);

        // Application.Quit() does nothing in a browser and is not allowed on iOS, so there is no button.
        if (Application.platform == RuntimePlatform.WebGLPlayer || Application.platform == RuntimePlatform.IPhonePlayer)
        {
            quitButton.gameObject.SetActive(false);
        }
    }

    private void Connect(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            Debug.LogError("MainMenuController: a button is not assigned.", this);
            return;
        }

        button.onClick.AddListener(() => AudioManager.Play("click"));
        button.onClick.AddListener(action);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Popups.Close();
    }

    private void OnContinueClicked()
    {
        if (!GameProgress.InRun)
        {
            AudioManager.Play("error"); // nothing to continue
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(mapSceneName))
        {
            Debug.LogError($"MainMenuController: scene '{mapSceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }

        SceneTransition.Load(mapSceneName);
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
