using UnityEngine;

// Level settings and save data, shared by the map and the game scene.
public static class GameProgress
{
    public struct Level
    {
        public int width, height, mines;

        public Level(int width, int height, int mines)
        {
            this.width = width;
            this.height = height;
            this.mines = mines;
        }
    }

    public static readonly Level[] Levels =
    {
        new Level(8, 8, 8),     // 1
        new Level(10, 9, 13),   // 2
        new Level(12, 10, 18),  // 3
        new Level(14, 12, 27),  // 4
        new Level(16, 13, 35),  // 5
        new Level(18, 14, 44),  // 6
        new Level(22, 15, 60),  // 7
        new Level(26, 16, 83),  // 8
    };

    private const string Key = "HighestCompleted";

    // Set by the map before it loads the game scene.
    public static int SelectedLevel = 1;

    // How many levels were completed when the map was open last, so it can show what is new.
    // -1 until the map has been open once.
    public static int SeenOnMap = -1;

    public static int Completed => PlayerPrefs.GetInt(Key, 0);
    public static int Unlocked => Mathf.Clamp(Completed + 1, 1, Levels.Length);

    // Totals shown on the HUD, across all levels.
    public static int TotalDug => PlayerPrefs.GetInt("TotalDug", 0);
    public static float TotalTime => PlayerPrefs.GetFloat("TotalTime", 0f);

    public static void AddDug(int amount) => PlayerPrefs.SetInt("TotalDug", TotalDug + amount);
    public static void AddTime(float seconds) => PlayerPrefs.SetFloat("TotalTime", TotalTime + seconds);
    public static void Save() => PlayerPrefs.Save();

    private const int StartMoney = 15;
    public static int Money => PlayerPrefs.GetInt("Money", StartMoney);

    public static bool TrySpend(int price)
    {
        if (Money < price) return false;

        PlayerPrefs.SetInt("Money", Money - price);
        PlayerPrefs.Save();
        AudioManager.Play("coin");
        return true;
    }

    // Wipes the run. Volume settings are kept.
    public static void ResetRun()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey("TotalDug");
        PlayerPrefs.DeleteKey("TotalTime");
        PlayerPrefs.DeleteKey("Money");
        SelectedLevel = 1;
        PlayerPrefs.Save();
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