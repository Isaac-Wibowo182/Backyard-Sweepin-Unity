using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The shop after a cleared level. It opens under the top bar, so items can be sold there too.
public class Shop : MonoBehaviour
{
    private class Offer
    {
        public Item item;
        public int left; // how many are for sale
        public Image icon;
        public Button button;
        public TMP_Text price;
    }

    private const float Width = 1280f;
    private const float Height = 804f;

    private static Shop open;

    private readonly List<Offer> offers = new List<Offer>();
    private RectTransform sign;
    private RectTransform goods;
    private Button reroll;
    private int rerollPrice = 1;
    private Action next;
    private Action map;

    public static void Open(Action next, Action map)
    {
        Close();

        Sign sign = Sign.Open(HUD.Instance.transform, "Shop", Width, Height, 152f);
        sign.transform.SetAsFirstSibling(); // under the top bar

        open = sign.gameObject.AddComponent<Shop>();
        open.sign = sign.Panel;
        open.next = next;
        open.map = map;
        open.Build();
    }

    public static void Close()
    {
        if (open != null) Destroy(open.gameObject);
        open = null;
    }

    private void Build()
    {
        PixelUI.Title(sign, "SHOP", 56f, PixelUI.Gold, 0f, 30f, 600f, 60f);
        goods = PixelUI.Area(sign, "Goods", 0f, 0f, Width, Height);

        reroll = PixelUI.Button(sign, "", GameArt.Main.wood, -400f, 680f, 376f, 96f, Reroll, 28f);
        PixelUI.Button(sign, "MAP", GameArt.Main.wood, 0f, 680f, 376f, 96f, () => map());
        PixelUI.Button(sign, "NEXT LEVEL", GameArt.Main.green, 400f, 680f, 376f, 96f, () => next(), 28f);

        FillShelves();
        Run.Changed += Refresh;
    }

    private void OnDestroy()
    {
        Run.Changed -= Refresh;
        if (open == this) open = null;
    }

    // ---------- Goods ----------

    private void FillShelves()
    {
        foreach (Transform old in goods) Destroy(old.gameObject);
        offers.Clear();

        // Three different items. Passive items you already have are left out.
        List<Item> pool = Items.ForSale(ItemKind.Passive);
        pool.RemoveAll(item => Run.Has(item.id));
        pool.AddRange(Items.ForSale(ItemKind.Active));

        // First Aid takes one of the places, but only sometimes, and only when HP is missing.
        bool aid = Run.HasRoom(ItemKind.Heal) && UnityEngine.Random.value < Game.FirstAidChance;
        int aidPlace = aid ? UnityEngine.Random.Range(0, 3) : -1;

        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            Item item = i == aidPlace ? Items.Find("firstaid") : pool[UnityEngine.Random.Range(0, pool.Count)];
            pool.Remove(item);
            AddItem(item, (i - 1) * 400f);
        }

        List<Item> flags = Items.ForSale(ItemKind.Flag);
        for (int i = 0; i < flags.Count; i++) AddFlag(flags[i], (i - (flags.Count - 1) / 2f) * 600f);

        Refresh();
    }

    private void AddItem(Item item, float x)
    {
        RectTransform card = PixelUI.Slot(goods, x, 108f, 376f, 420f).rectTransform;
        Image icon = PixelUI.Icon(card, item.id, 0f, 18f, 96f);
        PixelUI.Label(card, item.name, 38f, PixelUI.Gold, 0f, 118f, 350f, 44f);
        string how = item.kind == ItemKind.Active ? "Use it once" : item.kind == ItemKind.Heal ? "Works right away" : "Always works";
        PixelUI.Label(card, how, 28f, PixelUI.Quiet, 0f, 160f, 350f, 32f);
        PixelUI.Label(card, item.text, 31f, PixelUI.Cream, 0f, 198f, 344f, 114f);
        AddOffer(card, item, 1, icon, 0f, 320f, 200f);
    }

    private void AddFlag(Item item, float x)
    {
        RectTransform card = PixelUI.Slot(goods, x, 544f, 576f, 116f).rectTransform;
        Image icon = PixelUI.Icon(card, item.id, -236f, 26f, 64f);
        PixelUI.Label(card, item.text, 28f, PixelUI.Cream, -38f, 8f, 316f, 100f);
        AddOffer(card, item, 3, icon, 200f, 16f, 150f);
    }

    private void AddOffer(RectTransform card, Item item, int left, Image icon, float x, float y, float width)
    {
        Offer offer = new Offer { item = item, left = left, icon = icon };
        offer.button = PixelUI.Button(card, "", GameArt.Main.green, x, y, width, 84f, () => Buy(offer));
        offer.price = offer.button.GetComponentInChildren<TMP_Text>();
        offers.Add(offer);
    }

    private static int PriceOf(Item item)
    {
        return Mathf.Max(1, item.price + Challenges.HigherPrice - (Run.Has("coupon") ? 1 : 0));
    }

    private void Buy(Offer offer)
    {
        if (offer.left == 0 || !Run.HasRoom(offer.item.kind) || !Run.Pay(PriceOf(offer.item)))
        {
            Refuse((RectTransform)offer.button.transform);
            return;
        }

        offer.left--;
        Run.Add(offer.item);
        AudioManager.Play("buy");

        Vector2 from = PixelUI.OnScreen(offer.icon.rectTransform);
        if (offer.item.kind == ItemKind.Heal) Hearts.Fill(from);
        else ItemBar.Welcome(offer.item, from);

        Refresh();
    }

    private void Reroll()
    {
        if (!Run.Pay(rerollPrice))
        {
            Refuse((RectTransform)reroll.transform);
            return;
        }

        rerollPrice++;
        FillShelves();
    }

    // What can be bought changes with the money and the free slots.
    private void Refresh()
    {
        foreach (Offer offer in offers)
        {
            bool room = Run.HasRoom(offer.item.kind);
            int price = PriceOf(offer.item);

            offer.price.text = offer.left == 0 ? "SOLD" : room ? $"${price}" : "FULL";
            offer.icon.color = offer.left == 0 ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
            PixelUI.SetUsable(offer.button, offer.left > 0 && room && Run.Money >= price);
        }

        reroll.GetComponentInChildren<TMP_Text>().text = $"REROLL ${rerollPrice}";
        PixelUI.SetUsable(reroll, Run.Money >= rerollPrice);
    }

    private void Refuse(RectTransform button)
    {
        AudioManager.Play("error");
        Vector2 place = button.anchoredPosition;
        StartCoroutine(GameFeel.Play(0.26f, t => button.anchoredPosition = place + Vector2.right * (Mathf.Sin(t * Mathf.PI * 6f) * 8f * (1f - t))));
    }
}
