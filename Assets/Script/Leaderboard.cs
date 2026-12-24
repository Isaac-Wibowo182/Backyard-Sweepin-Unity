using System;
using System.Collections.Generic;
using UnityEngine;

// The best runs on this device. An online list can replace this one later:
// only Add and Best have to talk to a server then.
public static class Leaderboard
{
    private const int Places = 10;
    private const string Key = "Leaderboard";

    [Serializable]
    private class Save
    {
        public List<Score> scores = new List<Score>();
    }

    public static List<Score> Best
    {
        get
        {
            string text = PlayerPrefs.GetString(Key, "");
            return text == "" ? new List<Score>() : JsonUtility.FromJson<Save>(text).scores;
        }
    }

    // Returns the place on the list, or 0 when the score is not good enough.
    public static int Add(Score score)
    {
        if (score.digs == 0) return 0;

        List<Score> best = Best;
        best.RemoveAll(other => other.run == score.run); // the same run, but earlier

        int place = 0;
        while (place < best.Count && best[place].digs >= score.digs) place++;
        if (place >= Places) return 0;

        best.Insert(place, score);
        if (best.Count > Places) best.RemoveAt(Places);

        PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Save { scores = best }));
        PlayerPrefs.Save();
        return place + 1;
    }

    // Difficulties that were won, so the player sees what is left to do.
    public static bool HasWon(int difficulty) => (PlayerPrefs.GetInt("Won", 0) & 1 << difficulty) != 0;
    public static void MarkWon(int difficulty) => PlayerPrefs.SetInt("Won", PlayerPrefs.GetInt("Won", 0) | 1 << difficulty);
}
