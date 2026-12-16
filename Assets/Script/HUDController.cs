using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shows tiles dug, stopwatch, current level and a Map button.
/// Put this on the root of the HUD prefab and drag the references into the slots.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text tilesDugText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text levelText;

    [Header("Map button")]
    [SerializeField] private Button mapButton;
    [SerializeField] private string mapSceneName = "Map";

    private int lastShownSeconds = -1;
    private bool isLoading;

    private void Awake()
    {
        if (mapButton == null) return;

        // You are already on the map, so the button is pointless there.
        if (SceneManager.GetActiveScene().name == mapSceneName)
        {
            mapButton.gameObject.SetActive(false);
        }
        else
        {
            mapButton.onClick.AddListener(OnMapClicked);
        }
    }

    private void OnDestroy()
    {
        if (mapButton != null) mapButton.onClick.RemoveListener(OnMapClicked);
    }

    private void OnEnable()
    {
        if (GameSession.Instance != null)
        {
            GameSession.Instance.TilesDugChanged += RefreshTiles;
            GameSession.Instance.LevelChanged += RefreshLevel;
        }

        lastShownSeconds = -1;
        RefreshTiles();
        RefreshLevel();
        RefreshTimer();
    }

    private void OnDisable()
    {
        if (GameSession.Instance != null)
        {
            GameSession.Instance.TilesDugChanged -= RefreshTiles;
            GameSession.Instance.LevelChanged -= RefreshLevel;
        }
    }

    private void Update()
    {
        RefreshTimer();
    }

    private void RefreshTiles()
    {
        if (tilesDugText == null || GameSession.Instance == null) return;
        tilesDugText.text = $"Dug: {GameSession.Instance.TilesDug}";
    }

    private void RefreshLevel()
    {
        if (levelText == null || GameSession.Instance == null) return;
        levelText.text = $"Level {GameSession.Instance.CurrentLevel}";
    }

    private void RefreshTimer()
    {
        if (timerText == null || GameSession.Instance == null) return;

        int totalSeconds = Mathf.FloorToInt(GameSession.Instance.LevelTime);
        if (totalSeconds == lastShownSeconds) return; // only rebuild the string when the second changes

        lastShownSeconds = totalSeconds;
        timerText.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void OnMapClicked()
    {
        if (isLoading) return; // ignore double clicks

        if (!Application.CanStreamedLevelBeLoaded(mapSceneName))
        {
            Debug.LogError($"HUDController: scene '{mapSceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }

        isLoading = true;
        Time.timeScale = 1f; // in case the game was paused

        if (GameSession.Instance != null)
        {
            GameSession.Instance.StopLevelTimer(); // leaving the level stops the stopwatch
        }

        SceneManager.LoadScene(mapSceneName);
    }
}