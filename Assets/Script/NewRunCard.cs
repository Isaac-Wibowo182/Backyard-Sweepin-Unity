using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Picks how hard a new run is. The list shows every challenge that comes with it.
public static class NewRunCard
{
    public static void Open(Transform canvas)
    {
        Sign sign = Popups.Open(canvas, "New Run", 1180f, 880f);
        PixelUI.Title(sign.Panel, "NEW RUN", 56f, PixelUI.Gold, 0f, 34f, 900f, 60f);

        // Starting a new run ends the old one, so the player has to know.
        bool inRun = GameProgress.InRun;
        PixelUI.Label(sign.Panel, inRun ? $"This ends your run on level {GameProgress.Unlocked}!" : "Clean the whole neighborhood! How hard should it be?", 38f,
            inRun ? PixelUI.Red : PixelUI.Quiet, 0f, 100f, 1064f, 44f);

        RectTransform list = PixelUI.Slot(sign.Panel, 0f, 278f, 1064f, 400f).rectTransform;
        Button[] numbers = new Button[Challenges.Steps];
        TMP_Text[] lines = new TMP_Text[Challenges.Steps];
        int chosen = Run.Difficulty;

        Action show = () =>
        {
            for (int i = 0; i < Challenges.Steps; i++)
            {
                PixelUI.SetLook(numbers[i], i + 1 == chosen ? GameArt.Main.green : GameArt.Main.wood);
                lines[i].alpha = i < chosen ? 1f : 0.25f;
            }
        };

        for (int i = 0; i < Challenges.Steps; i++)
        {
            int difficulty = i + 1;
            numbers[i] = PixelUI.Button(sign.Panel, difficulty.ToString(), GameArt.Main.wood, (i - (Challenges.Steps - 1) / 2f) * 119f, 160f, 108f, 100f,
                () => { chosen = difficulty; show(); });

            if (Leaderboard.HasWon(difficulty)) PixelUI.Icon(numbers[i].transform, "trophy", 34f, -12f, 48f);

            lines[i] = PixelUI.Label(list, $"{difficulty}  {Challenges.Adds[i]}", 34f, PixelUI.Cream, 0f, 15f + i * 41f, 984f, 42f);
            lines[i].alignment = TextAlignmentOptions.Left;
        }

        PixelUI.Button(sign.Panel, "BACK", GameArt.Main.wood, -362f, 706f, 340f, 108f, Popups.Close);
        Button go = PixelUI.Button(sign.Panel, "START", GameArt.Main.green, 182f, 706f, 700f, 108f, () => StartRun(chosen), 40f);
        Sign.Select(go);
        show();
    }

    // First the map, where the player picks the level.
    private static void StartRun(int difficulty)
    {
        SceneTransition.Cover(() =>
        {
            GameProgress.ResetRun(difficulty);
            GameProgress.SeenOnMap = -1; // nothing to turn over
            SceneManager.LoadScene("MainMapLevel");
        });
    }
}
