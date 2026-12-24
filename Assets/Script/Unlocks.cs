using System;
using UnityEngine;

// Items that the player has to earn before the shop sells them. The goals count over all runs.
public static class Unlocks
{
    public enum Goal { DigsInOneRun, Digs, Money, Bosses }

    public class Unlock
    {
        public readonly Item item;
        public readonly Goal goal;
        public readonly int amount;

        public Unlock(string item, Goal goal, int amount)
        {
            this.item = Items.Find(item);
            this.goal = goal;
            this.amount = amount;
        }

        public int Done => Mathf.Min(Count(goal), amount);
        public bool IsOpen => Count(goal) >= amount;

        public string Text
        {
            get
            {
                switch (goal)
                {
                    case Goal.DigsInOneRun: return $"Dig {amount:#,0} tiles in one run";
                    case Goal.Digs: return $"Dig {amount:#,0} tiles in all your runs";
                    case Goal.Money: return $"Earn ${amount:#,0} in all your runs";
                    default: return $"Beat {amount} bosses";
                }
            }
        }
    }

    public static readonly Unlock[] All =
    {
        new Unlock("calculator", Goal.DigsInOneRun, 100),
        new Unlock("cigarettes", Goal.DigsInOneRun, 500),
        new Unlock("fossil", Goal.DigsInOneRun, 1000),
        new Unlock("satellite", Goal.Money, 500),
        new Unlock("smiley", Goal.Bosses, 10),
        new Unlock("meteor", Goal.Digs, 1000000)
    };

    // The shop just got a new item.
    public static event Action<Item> Opened;

    // Items that are not on the list can always be bought.
    public static bool IsOpen(Item item)
    {
        foreach (Unlock unlock in All)
        {
            if (unlock.item == item) return unlock.IsOpen;
        }

        return true;
    }

    public static void CountDigs(int more, int inThisRun)
    {
        Raise(Goal.Digs, Count(Goal.Digs) + more);
        Raise(Goal.DigsInOneRun, inThisRun);
    }

    public static void CountMoney(int more) => Raise(Goal.Money, Count(Goal.Money) + more);
    public static void CountBoss() => Raise(Goal.Bosses, Count(Goal.Bosses) + 1);

    private static int Count(Goal goal) => PlayerPrefs.GetInt("Goal" + goal, 0);

    private static void Raise(Goal goal, int to)
    {
        int before = Count(goal);
        if (to <= before) return;

        PlayerPrefs.SetInt("Goal" + goal, to);

        foreach (Unlock unlock in All)
        {
            if (unlock.goal == goal && before < unlock.amount && to >= unlock.amount) Opened?.Invoke(unlock.item);
        }
    }
}
