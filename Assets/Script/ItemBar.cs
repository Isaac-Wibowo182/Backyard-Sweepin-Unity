using System.Collections.Generic;
using UnityEngine;

// The boxes in the top bar for passive items, active items and flags.
public class ItemBar : MonoBehaviour
{
    public const float SlotWidth = 72f;

    [SerializeField] private RectTransform passiveBox;
    [SerializeField] private RectTransform activeBox;
    [SerializeField] private RectTransform flagBox;

    private readonly List<ItemSlot> passive = new List<ItemSlot>();
    private readonly List<ItemSlot> active = new List<ItemSlot>();
    private readonly List<ItemSlot> flags = new List<ItemSlot>();
    private ItemCard card;
    private ItemSlot selected; // clicked, so its card has buttons
    private ItemSlot hovered;
    private Game game; // stays null on the map
    private int flagsLeft = -1;
    private bool cardShut; // the player moved away from the card, but still holds the item

    public static ItemBar Instance { get; private set; }

    // The item that works on the next tile that is clicked.
    public static Item InHand
    {
        get
        {
            if (Instance == null || Instance.selected == null) return null;

            Item item = Instance.selected.Item;
            if (item == null || item.kind == ItemKind.Passive || !item.NeedsTile) return null;
            return Instance.IsLocked(item) ? null : item;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        game = FindAnyObjectByType<Game>();
        AddSlots(passive, passiveBox, Run.PassiveSlots);
        AddSlots(active, activeBox, Run.ActiveSlots);
        AddSlots(flags, flagBox, 3);
        card = ItemCard.Create(this);

        Run.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        Run.Changed -= Refresh;
    }

    private void AddSlots(List<ItemSlot> slots, RectTransform box, int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            slots.Add(ItemSlot.Create(this, box, (i - (amount - 1) / 2f) * SlotWidth));
        }
    }

    private void Update()
    {
        ShutCard();

        // The normal flags change with every click on the board.
        int left = game != null ? Mathf.Max(0, game.MinesLeft) : -1;
        if (left == flagsLeft) return;

        flagsLeft = left;
        flags[0].Show(Items.Find("flag"), left);
    }

    // Draws every slot again.
    public void Refresh()
    {
        if (card == null || HUD.Frozen) return; // not ready yet, or the run is over

        Fill(passive, Run.Owned(ItemKind.Passive));
        Fill(active, Run.Owned(ItemKind.Active));
        flags[0].Show(Items.Find("flag"), flagsLeft);
        flags[1].Show(Items.Find("goldflag"), Run.GoldFlags);
        flags[2].Show(Items.Find("xrayflag"), Run.XrayFlags);

        foreach (List<ItemSlot> slots in new[] { passive, active, flags })
        {
            foreach (ItemSlot slot in slots)
            {
                if (slot.Item != null && IsLocked(slot.Item)) slot.Lock();
            }
        }
    }

    // Some bosses lock everything but the normal flag.
    private bool IsLocked(Item item)
    {
        return game != null && game.ItemsLocked && item.id != "flag";
    }

    private static void Fill(List<ItemSlot> slots, List<Item> items)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Show(i < items.Count ? items[i] : null);
        }
    }

    // ---------- Mouse ----------

    public void Hover(ItemSlot slot)
    {
        hovered = slot;
        if (slot != null && slot == selected) cardShut = false;
        if (selected == null || slot == selected) ShowCard();
    }

    // The card goes away when the mouse leaves it, so it never hides tiles. The item stays in the hand.
    private void ShutCard()
    {
        if (selected == null || cardShut || !Input.mousePresent || hovered == selected || card.IsUnder(Input.mousePosition)) return;

        if (InHand == null)
        {
            Drop();
            return;
        }

        cardShut = true;
        ShowCard();
    }

    public void Click(ItemSlot slot)
    {
        if (HUD.Frozen) return; // these items are gone already

        bool same = slot == selected;
        Drop();
        if (same || slot.Item == null) return;

        AudioManager.Play("click");
        selected = slot;
        cardShut = false;
        slot.Select(true);
        ShowCard();
    }

    // A finger can't move away from the card, but it can tap it.
    public void TapCard()
    {
        if (InHand == null) Drop();
        else cardShut = true;

        ShowCard();
    }

    // Puts the selected item back.
    public static void Drop()
    {
        if (Instance == null || Instance.selected == null) return;

        Instance.selected.Select(false);
        Instance.selected = null;
        Instance.ShowCard();
    }

    private void ShowCard()
    {
        ItemSlot slot = selected != null ? selected : hovered;

        if (slot == null || slot.Item == null || (selected != null && cardShut))
        {
            card.Hide();
            return;
        }

        bool locked = IsLocked(slot.Item);
        bool canUse = game != null && game.CanUseItems && slot.Item.kind == ItemKind.Active && !locked;
        string hint = locked ? "Locked by the boss" : "";
        if (selected != null && InHand != null && game != null && game.CanUseItems) hint = "Now pick a tile";

        card.Show(slot, selected != null, canUse && !slot.Item.NeedsTile, hint);
    }

    // ---------- Buttons on the card ----------

    public void UseSelected()
    {
        Item item = selected != null ? selected.Item : null;
        Drop();
        if (item != null && game != null) game.UseNow(item);
    }

    public void SellSelected()
    {
        if (selected == null) return;

        Item item = selected.Item;
        Vector2 from = selected.OnScreen;
        Drop();
        Run.Sell(item);
        AudioManager.Play("sell");
        Flyer.Launch("coin", from, HUD.Instance.MoneyOnScreen, 0f, HUD.Instance.BumpMoney);
    }

    // ---------- For the game and the shop ----------

    // Shows which item did something.
    public static void Jump(string id)
    {
        ItemSlot slot = Instance != null ? Instance.SlotOf(id) : null;
        if (slot != null) slot.Jump();
    }

    // Lets a new item fly into its slot.
    public static void Welcome(Item item, Vector2 from)
    {
        ItemSlot slot = Instance.SlotOf(item.id);
        if (slot == null) return;

        if (item.kind != ItemKind.Flag) slot.Wait();
        Flyer.Launch(item.id, from, slot.OnScreen, 0f, slot.Jump);
    }

    private ItemSlot SlotOf(string id)
    {
        ItemSlot found = null;

        foreach (List<ItemSlot> slots in new[] { passive, active, flags })
        {
            foreach (ItemSlot slot in slots)
            {
                if (slot.Item != null && slot.Item.id == id) found = slot; // the newest one
            }
        }

        return found;
    }
}
