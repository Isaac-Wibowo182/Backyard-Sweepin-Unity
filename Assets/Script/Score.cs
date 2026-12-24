using System;

// How a run went. Shown at its end and kept on the leaderboard.
[Serializable]
public class Score
{
    public string run; // the same run can be won first and go on after that
    public int digs; // this is what counts
    public int levels; // cleared
    public int bosses;
    public int mines; // destroyed
    public int combo; // the best one
    public int money; // earned
    public float seconds;
    public int difficulty;
    public string day;

    public bool Won => levels >= Levels.Last;

    public static Score Now()
    {
        Score score = Run.Stats();
        score.digs = GameProgress.TotalDug;
        score.levels = GameProgress.Completed;
        score.seconds = GameProgress.TotalTime;
        score.difficulty = Run.Difficulty;
        score.day = DateTime.Now.ToString("yyyy-MM-dd");
        return score;
    }

    public static string Clock(float seconds)
    {
        int all = (int)seconds;
        return all < 3600 ? $"{all / 60:00}:{all % 60:00}" : $"{all / 3600}:{all / 60 % 60:00}:{all % 60:00}";
    }
}
