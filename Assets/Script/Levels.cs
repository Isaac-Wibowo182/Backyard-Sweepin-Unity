using System;
using System.Collections.Generic;
using UnityEngine;

// What can be special about a yard. Bosses use these, and one yard can have several.
[Flags]
public enum Tricks
{
    None = 0,
    HiddenNumbers = 1, // some numbers are only a question mark
    NoItems = 2, // nothing in the top bar works
    BigMines = 4, // mines of 3x3 tiles that can't be destroyed
    Weeds = 8 // the grass grows back
}

// All yards of a run: 16 normal ones and 5 bosses. After the last one it goes on without an end.
public static class Levels
{
    public struct Level
    {
        public int width, height;
        public int mines; // the normal ones
        public int bigMines; // each one covers 3x3 tiles
        public string boss; // its name, or null for a normal yard
        public Tricks tricks;
        public Tricks secondTrick; // only on a high difficulty

        public bool Has(Tricks trick) => (tricks & trick) != 0;
    }

    public const int Last = 21; // the final boss
    private const float MostMines = 0.28f; // of all tiles, or it is only luck
    private const int EndlessBoss = 5; // after the final boss every fifth yard is a boss

    private static readonly int[] Bosses = { 4, 8, 12, 16, 21 };

    // To balance a level, change it here. The size comes first, then the number of mines.
    private static readonly Level[] All =
    {
        Yard(8, 8, 8), // 1
        Yard(10, 9, 13),
        Yard(12, 10, 18),
        Boss("The Fog", Tricks.HiddenNumbers, Tricks.Weeds, 12, 11, 19), // 4
        Yard(13, 11, 22),
        Yard(14, 12, 27),
        Yard(15, 12, 30),
        Boss("Raccoon Gang", Tricks.NoItems, Tricks.HiddenNumbers, 15, 13, 31), // 8
        Yard(16, 13, 35),
        Yard(17, 13, 38),
        Yard(18, 14, 44),
        Boss("The Giants", Tricks.BigMines, Tricks.NoItems, 18, 14, 20, 3), // 12
        Yard(19, 14, 47),
        Yard(20, 15, 53),
        Yard(22, 15, 60),
        Boss("Wild Weeds", Tricks.Weeds, Tricks.HiddenNumbers, 20, 14, 45), // 16
        Yard(23, 15, 64),
        Yard(24, 16, 72),
        Yard(25, 16, 78),
        Yard(26, 16, 83),
        Boss("The Old Minefield", Tricks.BigMines | Tricks.HiddenNumbers, Tricks.Weeds, 26, 16, 42, 4) // 21
    };

    // A level with everything the difficulty of this run adds to it.
    public static Level Get(int number)
    {
        Level level = number <= Last ? All[number - 1] : Endless(number - Last);

        int most = Mathf.RoundToInt(level.width * level.height * MostMines) - level.bigMines * 9;
        level.mines = Mathf.Min(Mathf.RoundToInt(level.mines * Challenges.Mines), most);
        if (Challenges.NumbersHideEverywhere) level.tricks |= Tricks.HiddenNumbers;
        if (Challenges.BossesKnowMore) level.tricks |= level.secondTrick;
        return level;
    }

    public static bool IsBoss(int number)
    {
        return number <= Last ? All[number - 1].boss != null : (number - Last) % EndlessBoss == 0;
    }

    // Yards after the final boss have the full size and always a few more mines.
    private static Level Endless(int more)
    {
        int mines = Mathf.Min(83 + 2 * more, 110);
        if (more % EndlessBoss != 0) return Yard(26, 16, mines);

        Level boss = All[Bosses[(more / EndlessBoss - 1) % Bosses.Length] - 1];
        boss.width = 26;
        boss.height = 16;
        boss.mines = boss.bigMines > 0 ? mines / 2 : mines - 10;
        return boss;
    }

    private static Level Yard(int width, int height, int mines)
    {
        return new Level { width = width, height = height, mines = mines };
    }

    private static Level Boss(string name, Tricks tricks, Tricks secondTrick, int width, int height, int mines, int bigMines = 0)
    {
        Level level = Yard(width, height, mines);
        level.boss = name;
        level.tricks = tricks;
        level.secondTrick = secondTrick;
        level.bigMines = bigMines;
        return level;
    }

    // One short sentence for every trick.
    public static List<string> Rules(Level level)
    {
        List<string> rules = new List<string>();
        if (level.Has(Tricks.HiddenNumbers)) rules.Add("Some numbers are hidden.");
        if (level.Has(Tricks.NoItems)) rules.Add("Your items don't work here.");
        if (level.Has(Tricks.BigMines)) rules.Add("Nothing breaks the giant mines.");
        if (level.Has(Tricks.Weeds)) rules.Add("The grass grows back.");
        return rules;
    }
}
