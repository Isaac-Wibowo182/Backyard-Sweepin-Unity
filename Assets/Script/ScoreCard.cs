using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The sign at the end of a run, with everything the player did.
public static class ScoreCard
{
    private const float Width = 1060f;

    // Going on is a new run after a loss, and an endless run after the final boss.
    public static Sign Open(Score score, int place, bool won, Action goOn, Action menu)
    {
        Sign sign = Sign.Open(HUD.Instance.transform, "Score", Width, 850f);
        PixelUI.Title(sign.Panel, won ? "ALL CLEAN!" : "GAME OVER", 60f, won ? PixelUI.Gold : PixelUI.Red, 0f, 36f, Width - 80f, 64f);

        Image face = PixelUI.Icon(sign.Panel, won ? "dugg_happy" : "dugg_dizzy1", -330f, 120f, 176f);
        face.preserveAspect = true;
        if (!won) face.gameObject.AddComponent<FlipBook>().Show("dugg_dizzy1", "dugg_dizzy2");

        // The digs are the score, so they are the biggest and count up.
        TMP_Text digs = PixelUI.Title(sign.Panel, "0", 84f, PixelUI.Cream, 110f, 128f, 640f, 96f);
        PixelUI.Label(sign.Panel, "tiles dug", 40f, PixelUI.Quiet, 110f, 226f, 640f, 48f);
        sign.StartCoroutine(GameFeel.Play(0.7f, t => digs.text = $"{Mathf.RoundToInt(score.digs * GameFeel.EaseOutSoft(t)):#,0}", 0.35f));

        // On the leaderboard, or how far away it is.
        if (place > 0)
        {
            PixelUI.Icon(sign.Panel, "trophy", 396f, 132f, 80f);
            PixelUI.Title(sign.Panel, $"#{place}", 32f, PixelUI.Gold, 396f, 220f, 180f, 40f);
        }

        AddRow(sign, 0, "flag", "Levels cleared", score.levels.ToString());
        AddRow(sign, 1, "boss", "Bosses beaten", score.bosses.ToString());
        AddRow(sign, 2, "bomb", "Mines destroyed", score.mines.ToString());
        AddRow(sign, 3, "fire1", "Best combo", $"x{score.combo}");
        AddRow(sign, 4, "coin", "Money earned", $"${score.money}");
        AddRow(sign, 5, "clock", "Time", Score.Clock(score.seconds));

        Button go = PixelUI.Button(sign.Panel, won ? "KEEP GOING" : "TRY AGAIN", GameArt.Main.green, -245f, 710f, 470f, 104f, goOn);
        PixelUI.Button(sign.Panel, "MAIN MENU", GameArt.Main.wood, 245f, 710f, 470f, 104f, menu);
        Sign.Select(go);
        return sign;
    }

    // Two columns of three. They follow each other in like a wave.
    private static void AddRow(Sign sign, int index, string icon, string text, string value)
    {
        float x = index % 2 == 0 ? -245f : 245f;
        float y = 296f + index / 2 * 128f;

        RectTransform row = PixelUI.Slot(sign.Panel, x, y, 470f, 112f).rectTransform;
        PixelUI.Icon(row, icon, -181f, 24f, 64f);
        PixelUI.Label(row, text, 30f, PixelUI.Quiet, 38f, 14f, 350f, 38f).alignment = TextAlignmentOptions.Left;
        PixelUI.Title(row, value, 34f, PixelUI.Cream, 38f, 52f, 350f, 44f).alignment = TextAlignmentOptions.Left;

        CanvasGroup group = row.gameObject.AddComponent<CanvasGroup>();
        sign.StartCoroutine(GameFeel.Play(0.2f, t => group.alpha = t, 0.3f + index * 0.06f));
    }
}
