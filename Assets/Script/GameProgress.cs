using UnityEngine;

// How far the player is in this run, shared by the map and the game scene.
// The levels themselves are in Levels, money and items are in Run.
public static class GameProgress
{
    private const string Key = "HighestCompleted";

    // Set by the map before it loads the game scene.
    public static int SelectedLevel = 1;

    // How many levels were completed when the map was open last, so it can show what is new.
    // -1 until the map has been open once.
    public static int SeenOnMap = -1;

    public static int Completed => PlayerPrefs.GetInt(Key, 0);
    public static int Unlocked => Completed + 1; // it goes on after the last level

    // A run that can be continued.
    public static bool InRun => Completed > 0 || TotalDug > 0;

    // Totals shown on the HUD, across all levels.
    public static int TotalDug => PlayerPrefs.GetInt("TotalDug", 0);
    public static float TotalTime => PlayerPrefs.GetFloat("TotalTime", 0f);

    public static void AddDug(int amount)
    {
        PlayerPrefs.SetInt("TotalDug", TotalDug + amount);
        Unlocks.CountDigs(amount, TotalDug);
    }

    public static void AddTime(float seconds) => PlayerPrefs.SetFloat("TotalTime", TotalTime + seconds);
    public static void Save() => PlayerPrefs.Save();

    // Ends the run and starts a new one. Its score goes on the leaderboard, settings are kept.
    // Without a difficulty, the new run is as hard as the last one. Returns the place on the leaderboard.
    public static int ResetRun(int difficulty = 0)
    {
        int place = Leaderboard.Add(Score.Now());

        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey("TotalDug");
        PlayerPrefs.DeleteKey("TotalTime");
        SelectedLevel = 1;
        Run.Begin(difficulty > 0 ? difficulty : Run.Difficulty); // money and items
        return place;
    }

    public static void Complete(int level)
    {
        if (level > Completed)
        {
            PlayerPrefs.SetInt(Key, level);
            PlayerPrefs.Save();
        }
    }
}
