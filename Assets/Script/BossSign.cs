using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tells what a boss does to its yard: on a big sign before the first dig,
// and after that on a small one below the board.
public static class BossSign
{
    private static Sign big;
    private static RectTransform small;

    public static void Show(Levels.Level level)
    {
        if (big != null) Object.Destroy(big.gameObject);
        if (small != null) Object.Destroy(small.gameObject);
        if (level.boss == null || HUD.Instance == null) return;

        List<string> rules = Levels.Rules(level);
        float height = 470f + rules.Count * 52f;

        big = Sign.Open(HUD.Instance.transform, "Boss", 920f, height, delay: 0.3f);
        PixelUI.Icon(big.Panel, "boss", 0f, 40f, 144f);
        PixelUI.Title(big.Panel, level.boss.ToUpper(), 44f, PixelUI.Red, 0f, 200f, 860f, 60f);

        float y = 276f;
        foreach (string rule in rules)
        {
            PixelUI.Label(big.Panel, rule, 42f, PixelUI.Cream, 0f, y, 840f, 52f);
            y += 52f;
        }

        Button start = PixelUI.Button(big.Panel, "DIG IN!", GameArt.Main.green, 0f, y + 38f, 420f, 100f, () =>
        {
            big.Close();
            ShowSmall(level.boss, string.Join(" ", rules));
        });
        Sign.Select(start);
    }

    private static void ShowSmall(string boss, string rules)
    {
        small = PixelUI.Panel(HUD.Instance.transform, 0f, 0f, 480f, 112f).rectTransform;
        PixelUI.Pin(small, new Vector2(0.5f, 0f), 420f, 12f);
        small.SetAsFirstSibling();
        PixelUI.Icon(small, "boss", -184f, 24f, 64f);
        PixelUI.Label(small, boss, 32f, PixelUI.Gold, 34f, 14f, 350f, 38f);

        TMPro.TMP_Text text = PixelUI.Label(small, rules, 27f, PixelUI.Cream, 34f, 50f, 350f, 44f);
        text.enableAutoSizing = true; // two rules are smaller
        text.fontSizeMax = 27f;
        text.fontSizeMin = 18f;
    }
}
