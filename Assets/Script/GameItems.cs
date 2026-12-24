using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// The part of Game for money, items and special flags. The list of items is in Items.
public partial class Game
{
    private const int LevelMoney = 3;
    private const int BossMoney = 8;
    private const int GoldFlagMoney = 4;
    private const int MaxScrapMoney = 5;
    private const int CigaretteMoney = 4;
    private const int CigaretteMines = 3;

    private readonly List<Vector2Int> foundMoney = new List<Vector2Int>();
    private int coinsHere; // on this board
    private int dugHere;
    private int scrapMoney;
    private bool smiled; // the smiley helped in this level

    public bool CanUseItems => !gameover && !SceneTransition.Busy;
    public bool ItemsLocked => level.Has(Tricks.NoItems); // by a boss

    // True when the player owns a passive item, and no boss locks it.
    private bool Has(string item) => !ItemsLocked && Run.Has(item);

    private void StartLevelItems()
    {
        foundMoney.Clear();
        foundHeart = null;
        coinsHere = 0;
        dugHere = 0;
        scrapMoney = 0;
        comboMoney = 0;
        smiled = false;
        weedTime = 0f;
        mineGone = false;
        Run.StartLevel(GameProgress.SelectedLevel, Random.value < HeartChance);
        ItemBar.Drop();
        if (ItemBar.Instance != null) ItemBar.Instance.Refresh();
    }

    // Runs right before the first dig.
    private void PrepareBoard(Vector3Int first)
    {
        if (minesPlaced) return;

        GenerateMines(first.x, first.y);
        GenerateNumbers();
        HideMoney();
        HideHeart();
        HideNumbers(first);

        if (Has("binoculars")) { FlagMines(PickCells(2, c => c.type == Cell.Type.Mine)); ItemBar.Jump("binoculars"); }
        if (Has("satellite")) { FlagMines(PickCells(5, c => c.type == Cell.Type.Mine && !c.flaged)); ItemBar.Jump("satellite"); }
    }

    // ---------- Using items ----------

    // For items that need no tile.
    public void UseNow(Item item)
    {
        if (CanUseItems) Use(item, new Vector3Int(width / 2, height / 2, 0));
    }

    // Uses the item in the player's hand on a tile.
    private void UseInHand(Item item, Vector3Int p)
    {
        if (!IsValid(p.x, p.y))
        {
            ItemBar.Drop();
        }
        else if (item.id == "flag")
        {
            Flag(p); // stays in the hand, so a whole row can be flagged
        }
        else if (item.reach == 0 && state[p.x, p.y].revealed)
        {
            AudioManager.Play("error");
        }
        else
        {
            Use(item, p);
        }
    }

    private void Use(Item item, Vector3Int p)
    {
        if (IsWasted(item, p))
        {
            AudioManager.Play("error"); // the player keeps it
            return;
        }

        PrepareBoard(p);
        List<Vector2Int> cells = CellsFor(item, p);
        int dug = 0;

        switch (item.id)
        {
            case "drill":
                AudioManager.Play("drill");
                dug = Clear(cells);
                break;

            case "dynamite":
            case "meteor":
                AudioManager.Play("boom");
                if (!GameFeel.ReducedMotion) StartCoroutine(GameFeel.Play(0.3f, ShakeCamera));
                dug = Clear(cells);
                break;

            case "detector":
                AudioManager.Play("scan");
                FlagMines(cells);
                break;

            case "magnet":
                AudioManager.Play("power");
                dug = Clear(PickCells(3, c => c.type == Cell.Type.Mine && c.bigPart == 0));
                break;

            case "dog":
                AudioManager.Play("power");
                foreach (Vector2Int c in PickCells(5, c => c.type != Cell.Type.Mine && !c.revealed && !c.flaged)) dug += Flood(c.x, c.y);
                break;

            case "BlueFlag":
                AudioManager.Play("flag");
                foreach (Vector2Int c in cells)
                {
                    if (state[c.x, c.y].revealed) continue;

                    bool mine = state[c.x, c.y].type == Cell.Type.Mine;
                    state[c.x, c.y].blueFlag = mine;
                    state[c.x, c.y].flaged = mine; // also removes a wrong red flag
                }
                break;

            case "SteelBall":
                AudioManager.Play("sweep");
                foreach (Vector2Int c in PickCells(1, IsNumberToDig)) dug += Flood(c.x, c.y);
                break;

            case "goldflag":
                if (state[p.x, p.y].type == Cell.Type.Mine && state[p.x, p.y].bigPart == 0)
                {
                    dug = Clear(cells);
                    Earn(GoldFlagMoney, p.x, p.y);
                }
                else
                {
                    AudioManager.Play("error");
                    Look(cells); // at least it is clear now what is there
                }
                break;

            case "xrayflag":
                AudioManager.Play("scan");
                Look(cells);
                break;
        }

        ItemBar.Drop();

        if (item.kind == ItemKind.Active && Has("toolbox") && Random.value < 1f / 3f) ItemBar.Jump("toolbox");
        else Run.Remove(item);

        AfterDigging(p, dug);
    }

    private static bool IsNumberToDig(Cell c) => c.type == Cell.Type.Number && !c.revealed && !c.flaged;

    // True when a Blue Flag or a Steel Ball would do nothing.
    private bool IsWasted(Item item, Vector3Int p)
    {
        if (item.id == "BlueFlag")
        {
            // Around the very first dig there are never mines.
            return !minesPlaced || !CellsFor(item, p).Exists(c => !state[c.x, c.y].revealed && !state[c.x, c.y].blueFlag);
        }

        return item.id == "SteelBall" && minesPlaced && Where((x, y) => IsNumberToDig(state[x, y])).Count == 0;
    }

    // The tiles an item reaches when it is used on a tile.
    private List<Vector2Int> CellsFor(Item item, Vector3Int at)
    {
        return Where((x, y) =>
        {
            int dx = Mathf.Abs(x - at.x);
            int dy = Mathf.Abs(y - at.y);
            return item.reach == Item.RowAndColumn ? dx == 0 || dy == 0 : Mathf.Max(dx, dy) <= item.reach;
        });
    }

    // Shows the reach of the item in the player's hand.
    private void ShowReach()
    {
        Item item = CanUseItems && !PointerOnUI ? ItemBar.InHand : null;
        Vector3Int p = item != null ? CellAt(Input.mousePosition) : Vector3Int.zero;
        board.ShowAim(item != null && IsValid(p.x, p.y) ? CellsFor(item, p) : null);
    }

    // ---------- What items do ----------

    // Digs tiles. Mines among them are destroyed.
    private int Clear(List<Vector2Int> cells)
    {
        foreach (Vector2Int c in cells)
        {
            state[c.x, c.y].flaged = false;
            if (state[c.x, c.y].type == Cell.Type.Mine) DestroyMine(c);
        }

        GenerateNumbers();

        int dug = 0;
        foreach (Vector2Int c in cells) dug += Flood(c.x, c.y);
        return dug;
    }

    private void DestroyMine(Vector2Int c)
    {
        if (state[c.x, c.y].bigPart > 0)
        {
            FlagGiant(c); // too big, but now the player knows about it
            return;
        }

        state[c.x, c.y].type = Cell.Type.Empty;
        state[c.x, c.y].flaged = false;
        state[c.x, c.y].blueFlag = false;
        mineGone = true;
        Run.CountMine();
        Burst(c, 0.55f);

        if (Has("scrap") && scrapMoney < MaxScrapMoney)
        {
            scrapMoney++;
            ItemBar.Jump("scrap");
            Earn(1, c.x, c.y);
        }
    }

    // A flag on every mine among these tiles.
    private void FlagMines(List<Vector2Int> cells)
    {
        foreach (Vector2Int c in cells)
        {
            if (state[c.x, c.y].type == Cell.Type.Mine && !state[c.x, c.y].revealed) state[c.x, c.y].flaged = true;
        }
    }

    // Makes tiles see-through. Hidden numbers show up too.
    private void Look(List<Vector2Int> cells)
    {
        foreach (Vector2Int c in cells)
        {
            state[c.x, c.y].seen = true;
            state[c.x, c.y].hidden = false;
        }
    }

    // True when an item takes the hit instead of the player.
    private bool IsSaved(Vector3Int p)
    {
        if (Has("smiley") && !smiled)
        {
            smiled = true;
            ItemBar.Jump("smiley");
        }
        else if (Has("hardhat"))
        {
            ItemBar.Jump("hardhat");
            Run.Remove(Items.Find("hardhat"));
        }
        else
        {
            return false;
        }

        AudioManager.Play("saved");
        Dugg.React(Dugg.Mood.Worried, 2f);
        DestroyMine(new Vector2Int(p.x, p.y));
        GenerateNumbers();
        return true;
    }

    private int GoldenShovel(Vector3Int p)
    {
        if (!Has("goldshovel") || state[p.x, p.y].type != Cell.Type.Number || Random.value > 0.25f) return 0;

        List<Vector2Int> beside = PickCells(1, c => c.type != Cell.Type.Mine && !c.revealed && !c.flaged
            && Mathf.Abs(c.position.x - p.x) <= 1 && Mathf.Abs(c.position.y - p.y) <= 1);
        if (beside.Count == 0) return 0;

        ItemBar.Jump("goldshovel");
        return Flood(beside[0].x, beside[0].y);
    }

    // Digs around every number that has all its flags. Wrong flags are never a danger: then it does nothing.
    private int Calculate()
    {
        if (!Has("calculator")) return 0;

        int dug = 0;
        bool found = true;

        while (found)
        {
            found = false;

            foreach (Vector2Int c in Where((x, y) => state[x, y].revealed && !state[x, y].hidden && state[x, y].type == Cell.Type.Number))
            {
                if (!HasAllFlags(c)) continue;

                int more = 0;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++) more += Flood(c.x + dx, c.y + dy);
                }

                dug += more;
                found |= more > 0;
            }
        }

        if (dug > 0) ItemBar.Jump("calculator");
        return dug;
    }

    // True when every mine around a number has a flag, and nothing else has one.
    private bool HasAllFlags(Vector2Int c)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Cell cell = GetCell(c.x + dx, c.y + dy);
                if (cell.flaged != (cell.type == Cell.Type.Mine)) return false;
            }
        }

        return true;
    }

    // ---------- After every dig ----------

    private void AfterDigging(Vector3Int from, int dug)
    {
        if (mineGone) OpenAroundEmpty();
        mineGone = false;
        Calculate();
        GameProgress.AddDug(Run.CountDug(dugHere));

        TakeMoney(from);
        TakeHeart(from);
        CountCombo(from, dug);
        CountMinesLeft();
        CheckWinCondition();
        board.Draw(state, from);
        GameProgress.Save();
        Run.Keep();
    }

    // A number can become empty when a mine is destroyed. Then its neighbors open too.
    private void OpenAroundEmpty()
    {
        foreach (Vector2Int c in Where((x, y) => state[x, y].revealed && state[x, y].type == Cell.Type.Empty))
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++) Flood(c.x + dx, c.y + dy);
            }
        }
    }

    // ---------- Money ----------

    private void HideMoney()
    {
        int coins = Random.Range(2, 5) + GameProgress.SelectedLevel / 4 - Challenges.FewerCoins;

        foreach (Vector2Int c in PickCells(coins, c => c.type != Cell.Type.Mine)) state[c.x, c.y].money = true;
    }

    // Pays for the coins that were just dug up.
    private void TakeMoney(Vector3Int from)
    {
        int worth = 1;
        if (Has("luckycoin")) worth++;
        if (Has("fossil")) worth *= 2;

        bool any = false;

        foreach (Vector2Int c in foundMoney)
        {
            coinsHere++;
            if (!Run.CountCoin(coinsHere)) continue; // found before, on another try of this level

            any = true;
            Earn(worth, c.x, c.y, BoardMotion.DigTime(Vector3Int.Distance(from, new Vector3Int(c.x, c.y, 0))));
        }

        if (any && Has("luckycoin")) ItemBar.Jump("luckycoin");
        if (any && Has("fossil")) ItemBar.Jump("fossil");
        foundMoney.Clear();
    }

    // The money counts right away. The coin only shows where it came from.
    private void Earn(int amount, int x, int y, float delay = 0f)
    {
        Run.Earn(amount);
        if (HUD.Instance == null) return;

        Flyer.Launch("coin", OnScreen(x, y), HUD.Instance.MoneyOnScreen, delay, () =>
        {
            AudioManager.Play("coin");
            HUD.Instance.BumpMoney();
        });
    }

    // Pays for a cleared level and tells what it was for.
    private string LevelReward()
    {
        int total = level.boss != null ? BossMoney : LevelMoney;
        string text = $"+${total} for the {(level.boss != null ? "boss" : "job")}";

        if (Run.Has("piggybank") && Run.Money >= 5)
        {
            int interest = Mathf.Min(5, Run.Money / 5);
            total += interest;
            text += $"  +${interest} Piggy Bank";
            ItemBar.Jump("piggybank");
        }

        if (Run.Has("cigarettes"))
        {
            total += CigaretteMoney;
            text += $"  +${CigaretteMoney} Cigarettes";
            ItemBar.Jump("cigarettes");
        }

        if (level.boss != null && Heal(new Vector2Int(lastDug.x, lastDug.y))) text += "  +1 HP";

        Run.Earn(total);
        return text;
    }

    // ---------- Helpers ----------

    private Vector2 OnScreen(int x, int y)
    {
        return Camera.main.WorldToScreenPoint(board.tilemap.GetCellCenterWorld(new Vector3Int(x, y, 0)));
    }

    private void Burst(Vector2Int c, float power)
    {
        if (!GameFeel.ReducedMotion && endPopup != null) PixelBurst.Explosion(endPopup.transform, OnScreen(c.x, c.y), power);
    }

    private List<Vector2Int> Where(Func<int, int, bool> wanted)
    {
        List<Vector2Int> found = new List<Vector2Int>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (wanted(x, y)) found.Add(new Vector2Int(x, y));
            }
        }

        return found;
    }

    // A few random tiles of one kind.
    private List<Vector2Int> PickCells(int amount, Func<Cell, bool> wanted)
    {
        List<Vector2Int> all = Where((x, y) => wanted(state[x, y]));
        List<Vector2Int> picked = new List<Vector2Int>();

        while (picked.Count < amount && all.Count > 0)
        {
            int index = Random.Range(0, all.Count);
            picked.Add(all[index]);
            all.RemoveAt(index);
        }

        return picked;
    }
}
