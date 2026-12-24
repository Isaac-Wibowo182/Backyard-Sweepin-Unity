using System.Collections.Generic;
using UnityEngine;

public enum ItemKind { Active, Passive, Flag, Heal }

public class Item
{
    public const int NoTile = -1; // works right away
    public const int RowAndColumn = 99;

    public readonly string id; // the name of its picture, and how it is saved
    public readonly ItemKind kind;
    public readonly string name;
    public readonly int price;
    public readonly string text;
    public readonly int reach; // 0 is one tile, 1 is 3x3, 2 is 5x5

    public int SellPrice => Mathf.Max(1, price / 2);
    public bool NeedsTile => reach != NoTile;

    public Item(string id, ItemKind kind, string name, int price, string text, int reach = NoTile)
    {
        this.id = id;
        this.kind = kind;
        this.name = name;
        this.price = price;
        this.text = text;
        this.reach = reach;
    }
}

// Every item in the game. To balance one, change it here. What it does is in GameItems,
// and which ones have to be unlocked is in Unlocks.
public static class Items
{
    public static readonly Item[] All =
    {
        // Active items are used up.
        new Item("drill", ItemKind.Active, "Drill", 6, "Digs a whole row and column. Mines in the way are destroyed.", Item.RowAndColumn),
        new Item("dynamite", ItemKind.Active, "Dynamite", 5, "Blows up 3x3 tiles and every mine in there.", 1),
        new Item("detector", ItemKind.Active, "Metal Detector", 4, "Puts a flag on every mine in 5x5 tiles.", 2),
        new Item("magnet", ItemKind.Active, "Magnet", 5, "Pulls 3 mines out of the ground, anywhere."),
        new Item("dog", ItemKind.Active, "Good Dog", 4, "Digs up 5 safe tiles for you."),
        new Item("meteor", ItemKind.Active, "Meteor", 9, "Hits 7x7 tiles. No mine survives that.", 3),
        new Item("BlueFlag", ItemKind.Active, "Blue Flag", 5, "Marks every mine in 3x3 tiles for good, and takes wrong flags away.", 1),
        new Item("SteelBall", ItemKind.Active, "Steel Ball", 3, "Rolls out and digs up a random number."),

        // Passive items work by themselves.
        new Item("luckycoin", ItemKind.Passive, "Lucky Coin", 5, "Every coin you dig up is worth $1 more."),
        new Item("piggybank", ItemKind.Passive, "Piggy Bank", 6, "After each level: $1 for every $5 you have, up to $5."),
        new Item("hardhat", ItemKind.Passive, "Hard Hat", 6, "Saves you from one mine. Then it breaks."),
        new Item("coupon", ItemKind.Passive, "Coupon", 4, "Everything in the shop costs $1 less."),
        new Item("binoculars", ItemKind.Passive, "Binoculars", 6, "After your first dig, 2 mines get a flag."),
        new Item("goldshovel", ItemKind.Passive, "Golden Shovel", 7, "A number has a 1 in 4 chance to open a safe tile beside it."),
        new Item("scrap", ItemKind.Passive, "Scrap Dealer", 5, "$1 for every mine you destroy, up to $5 per level."),
        new Item("toolbox", ItemKind.Passive, "Toolbox", 6, "1 in 3 chance that an active item isn't used up."),
        new Item("calculator", ItemKind.Passive, "Calculator", 8, "When all mines around a number have flags, it digs up the rest."),
        new Item("cigarettes", ItemKind.Passive, "Cigarettes", 5, "$4 more after every level, but 3 more mines in it."),
        new Item("fossil", ItemKind.Passive, "Dino Fossil", 8, "Coins from the ground are worth double."),
        new Item("satellite", ItemKind.Passive, "Crashed Satellite", 7, "After your first dig, 5 mines get a flag."),
        new Item("smiley", ItemKind.Passive, "Smiley", 10, "In every level, the first mine doesn't hurt you."),

        // Works as soon as it is bought. How often the shop has it is in GameHealth.
        new Item("firstaid", ItemKind.Heal, "First Aid", 5, "Gives you 1 HP back."),

        // Flags. The normal one is free.
        new Item("flag", ItemKind.Flag, "Flag", 0, "Marks a tile, so you can't dig it by accident.", 0),
        new Item("goldflag", ItemKind.Flag, "Gold Flag", 2, "Turns a mine into $4. Wasted without a mine.", 0),
        new Item("xrayflag", ItemKind.Flag, "X-Ray Flag", 2, "Shows what is hidden under 3x3 tiles.", 1),
    };

    public static Item Find(string id)
    {
        foreach (Item item in All)
        {
            if (item.id == id) return item;
        }

        return null;
    }

    // Everything the shop can sell of one kind. Some items have to be unlocked first.
    public static List<Item> ForSale(ItemKind kind)
    {
        List<Item> found = new List<Item>();

        foreach (Item item in All)
        {
            if (item.kind == kind && item.price > 0 && Unlocks.IsOpen(item)) found.Add(item);
        }

        return found;
    }
}
