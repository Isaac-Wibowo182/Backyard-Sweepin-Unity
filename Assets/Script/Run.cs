using System;
using System.Collections.Generic;
using UnityEngine;

// What the player has in this run: HP, money, items and special flags.
// The level and the digs of the run are in GameProgress.
public static class Run
{
    public const int PassiveSlots = 5;
    public static int ActiveSlots => Challenges.ActiveSlots;

    private const string Key = "Run";

    [Serializable]
    private class Save
    {
        public int difficulty = 1;
        public int money = 4;
        public int hurt; // HP that is missing, so a save without it starts with full HP
        public List<string> active = new List<string>();
        public List<string> passive = new List<string>();
        public int goldFlags;
        public int xrayFlags;

        // The level that is being played, so digging it twice does not pay twice.
        public int level;
        public int dugHere;
        public int coinsHere;
        public bool heart; // one is hidden there and was not found yet

        // For the score at the end.
        public string id = Guid.NewGuid().ToString("N");
        public int minesDestroyed;
        public int bosses;
        public int bestCombo;
        public int earned;
    }

    private static Save save;

    private static Save Data
    {
        get
        {
            if (save == null)
            {
                string text = PlayerPrefs.GetString(Key, "");
                save = text == "" ? new Save() : JsonUtility.FromJson<Save>(text);
                save.hurt = Mathf.Clamp(save.hurt, 0, Game.MaxHp - 1);
            }

            return save;
        }
    }

    // Something in the top bar has to be drawn again.
    public static event Action Changed;

    public static int Difficulty => Data.difficulty;
    public static int Money => Data.money;
    public static int GoldFlags => Data.goldFlags;
    public static int XrayFlags => Data.xrayFlags;

    // Starts with nothing but a few coins.
    public static void Begin(int difficulty)
    {
        save = new Save { difficulty = difficulty };
        save.money = Challenges.StartMoney;
        Store();
    }

    private static void Store()
    {
        Keep();
        Changed?.Invoke();
    }

    // Writes the save without drawing the top bar again.
    public static void Keep()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    // ---------- HP ----------

    public static int Hp => Game.MaxHp - Data.hurt;
    public static bool HeartHere => Data.heart;

    // Takes 1 HP. Returns false when none is left.
    public static bool Hurt()
    {
        Data.hurt++;
        Store();
        return Hp > 0;
    }

    // Gives 1 HP back. Returns false when none is missing.
    public static bool Heal()
    {
        if (Data.hurt == 0) return false;

        Data.hurt--;
        Store();
        return true;
    }

    // The heart in this yard was found, so it is not there again on another try.
    public static void TakeHeart() => Data.heart = false;

    // ---------- Money ----------

    public static void Earn(int amount)
    {
        Data.money += amount;
        Data.earned += amount;
        Unlocks.CountMoney(amount);
        Store();
    }

    public static bool Pay(int amount)
    {
        if (Data.money < amount) return false;

        Data.money -= amount;
        Store();
        return true;
    }

    // ---------- Items ----------

    public static List<Item> Owned(ItemKind kind)
    {
        List<Item> items = new List<Item>();
        foreach (string id in Ids(kind)) items.Add(Items.Find(id));
        items.RemoveAll(item => item == null); // it was taken out of the game
        return items;
    }

    public static bool Has(string id) => Data.passive.Contains(id);

    public static bool HasRoom(ItemKind kind)
    {
        if (kind == ItemKind.Flag) return true;
        if (kind == ItemKind.Heal) return Hp < Game.MaxHp;
        return Ids(kind).Count < (kind == ItemKind.Active ? ActiveSlots : PassiveSlots);
    }

    public static void Add(Item item)
    {
        if (item.kind == ItemKind.Heal)
        {
            Heal(); // works right away, so there is nothing to keep
            return;
        }

        if (item.id == "goldflag") Data.goldFlags++;
        else if (item.id == "xrayflag") Data.xrayFlags++;
        else Ids(item.kind).Add(item.id);

        Store();
    }

    public static void Remove(Item item)
    {
        if (item.id == "goldflag") Data.goldFlags--;
        else if (item.id == "xrayflag") Data.xrayFlags--;
        else Ids(item.kind).Remove(item.id);

        Store();
    }

    public static void Sell(Item item)
    {
        Data.money += item.SellPrice;
        Remove(item);
    }

    private static List<string> Ids(ItemKind kind) => kind == ItemKind.Active ? Data.active : Data.passive;

    // ---------- The level that is being played ----------

    // Coming back to the same yard changes nothing, so leaving it does not help.
    public static void StartLevel(int level, bool heart)
    {
        if (Data.level == level) return;

        Data.level = level;
        Data.dugHere = 0;
        Data.coinsHere = 0;
        Data.heart = heart;
        Store();
    }

    // How many of the digs on this board are new.
    public static int CountDug(int dugOnBoard)
    {
        int more = Mathf.Max(0, dugOnBoard - Data.dugHere);
        Data.dugHere += more;
        return more;
    }

    // True when this coin was not found before.
    public static bool CountCoin(int coinsOnBoard)
    {
        if (coinsOnBoard <= Data.coinsHere) return false;

        Data.coinsHere = coinsOnBoard;
        return true;
    }

    // ---------- For the score at the end ----------

    public static void CountMine() => Data.minesDestroyed++;

    public static void CountBoss()
    {
        Data.bosses++;
        Unlocks.CountBoss();
    }

    public static void CountCombo(int combo) => Data.bestCombo = Mathf.Max(Data.bestCombo, combo);

    public static Score Stats()
    {
        return new Score { run = Data.id, mines = Data.minesDestroyed, bosses = Data.bosses, combo = Data.bestCombo, money = Data.earned };
    }
}
