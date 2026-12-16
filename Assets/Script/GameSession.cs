using System;
using UnityEngine;

/// <summary>
/// Holds run-wide state that must survive scene changes (Map <-> Game).
/// Created automatically before the first scene loads, so you never place it in a scene
/// and it also works when you press Play directly from the Map or Game scene.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    /// <summary>Total tiles dug during the current run (kept across scenes).</summary>
    public int TilesDug { get; private set; }

    /// <summary>Stopwatch for the current level, in seconds.</summary>
    public float LevelTime { get; private set; }

    public bool IsTimerRunning { get; private set; }

    /// <summary>The level the player is on / about to play (1-based).</summary>
    public int CurrentLevel { get; private set; } = 1;

    public event Action TilesDugChanged;
    public event Action LevelChanged;

    // Needed if "Enter Play Mode Options > Reload Domain" is disabled in the editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("GameSession").AddComponent<GameSession>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (IsTimerRunning)
        {
            LevelTime += Time.deltaTime; // respects pause (timeScale = 0)
        }
    }

    /// <summary>Call when a brand-new run starts (Play button on the main menu).</summary>
    public void ResetRun()
    {
        TilesDug = 0;
        LevelTime = 0f;
        IsTimerRunning = false;
        CurrentLevel = 1;
        TilesDugChanged?.Invoke();
        LevelChanged?.Invoke();
    }

    /// <summary>Call when a level begins. Resets the stopwatch to 00:00 and starts it.</summary>
    public void StartLevelTimer()
    {
        LevelTime = 0f;
        IsTimerRunning = true;
    }

    /// <summary>Call when the level is won, lost, or abandoned.</summary>
    public void StopLevelTimer()
    {
        IsTimerRunning = false;
    }

    /// <summary>Call once for every tile that actually becomes dug/revealed.</summary>
    public void AddTilesDug(int amount = 1)
    {
        if (amount <= 0) return;
        TilesDug += amount;
        TilesDugChanged?.Invoke();
    }

    /// <summary>Call when the player picks a level on the map (1-based).</summary>
    public void SetCurrentLevel(int level)
    {
        level = Mathf.Max(1, level);
        if (level == CurrentLevel) return;
        CurrentLevel = level;
        LevelChanged?.Invoke();
    }
}
