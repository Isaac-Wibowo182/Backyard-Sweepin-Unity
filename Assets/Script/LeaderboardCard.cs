using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The best runs, and on its second page the items that can still be unlocked.
public static class LeaderboardCard
{
    private const float Width = 1240f;

    public static void Open(Transform canvas)
    {
        Sign sign = Popups.Open(canvas, "Leaderboard", Width, 920f);
        RectTransform page = PixelUI.Area(sign.Panel, "Page", 0f, 160f, Width, 620f);
        Button runs = null;
        Button items = null;

        System.Action<bool> turn = showRuns =>
        {
            foreach (Transform old in page) Object.Destroy(old.gameObject);
            if (showRuns) ShowRuns(page);
            else ShowUnlocks(page);
            PixelUI.SetLook(runs, showRuns ? GameArt.Main.green : GameArt.Main.wood);
            PixelUI.SetLook(items, showRuns ? GameArt.Main.wood : GameArt.Main.green);
        };

        runs = PixelUI.Button(sign.Panel, "BEST RUNS", GameArt.Main.wood, -290f, 36f, 560f, 100f, () => turn(true));
        items = PixelUI.Button(sign.Panel, "NEW ITEMS", GameArt.Main.wood, 290f, 36f, 560f, 100f, () => turn(false));
        Button close = PixelUI.Button(sign.Panel, "CLOSE", GameArt.Main.wood, 0f, 788f, 1140f, 96f, Popups.Close);
        turn(true);
        Sign.Select(close);
    }

    // ---------- Best runs ----------

    private static void ShowRuns(RectTransform page)
    {
        List<Score> best = Leaderboard.Best;

        if (best.Count == 0)
        {
            PixelUI.Label(page, "No runs yet. Dig in!", 44f, PixelUI.Quiet, 0f, 260f, 1100f, 60f);
            return;
        }

        AddCells(page, 0f, 28f, PixelUI.Quiet, false, "", "Digs", "Levels", "Difficulty", "Time", "Day");

        for (int i = 0; i < best.Count; i++)
        {
            Score score = best[i];
            float y = 44f + i * 57f;
            Color color = i == 0 ? PixelUI.Gold : PixelUI.Cream;

            PixelUI.Slot(page, 0f, y, 1140f, 52f);
            if (i == 0) PixelUI.Icon(page, "trophy", -528f, y + 2f, 48f);
            AddCells(page, y + 6f, 24f, color, true, i == 0 ? "" : (i + 1).ToString(), $"{score.digs:#,0}",
                score.Won ? $"{score.levels} WON" : score.levels.ToString(), score.difficulty.ToString(), Score.Clock(score.seconds), score.day);
        }
    }

    private static void AddCells(RectTransform page, float y, float size, Color color, bool clear, params string[] texts)
    {
        float[] places = { -528f, -400f, -210f, -10f, 190f, 420f };

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == "") continue;
            if (clear) PixelUI.Title(page, texts[i], size, color, places[i], y, 260f, 40f);
            else PixelUI.Label(page, texts[i], size + 4f, color, places[i], y, 260f, 40f);
        }
    }

    // ---------- Items to unlock ----------

    private static void ShowUnlocks(RectTransform page)
    {
        for (int i = 0; i < Unlocks.All.Length; i++)
        {
            Unlocks.Unlock unlock = Unlocks.All[i];
            RectTransform row = PixelUI.Slot(page, 0f, i * 103f, 1140f, 96f).rectTransform;

            // A dark shape until it is unlocked.
            Image icon = PixelUI.Icon(row, unlock.item.id, -506f, 16f, 64f);
            if (!unlock.IsOpen) icon.color = new Color(0f, 0f, 0f, 0.55f);

            PixelUI.Label(row, unlock.IsOpen ? unlock.item.name : "???", 36f, PixelUI.Gold, -245f, 8f, 400f, 42f).alignment = TextAlignmentOptions.Left;
            TMP_Text goal = PixelUI.Label(row, unlock.IsOpen ? unlock.item.text : unlock.Text, 28f, PixelUI.Cream, 0f, 48f, 890f, 38f);
            goal.alignment = TextAlignmentOptions.Left;

            if (unlock.IsOpen)
            {
                PixelUI.Icon(row, "flag", 506f, 16f, 64f);
                continue;
            }

            TMP_Text count = PixelUI.Title(row, $"{unlock.Done:#,0}/{unlock.amount:#,0}", 22f, PixelUI.Quiet, 330f, 14f, 440f, 32f);
            count.alignment = TextAlignmentOptions.Right;

            // How far the player is.
            float share = unlock.Done / (float)unlock.amount;
            PixelUI.Picture(row, null, 450f, 56f, 200f, 20f).color = new Color32(63, 38, 49, 255);
            Image bar = PixelUI.Picture(row, null, 454f - 100f + 96f * share, 60f, 192f * share, 12f);
            bar.color = PixelUI.Gold;
        }
    }
}
