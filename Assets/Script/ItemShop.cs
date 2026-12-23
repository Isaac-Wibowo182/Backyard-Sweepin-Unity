using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Money text, the two item slots and their hover description. HUD adds it automatically.
public class ItemShop : MonoBehaviour
{
    private const int FlagPrice = 5;
    private const int BallPrice = 3;

    private TMP_Text money;
    private TMP_Text tipText;
    private RectTransform tip;
    private Game game; // null on the map
    private ItemSlot flagSlot, ballSlot, hovered;

    public void Build(TMP_Text levelText, Game current)
    {
        game = current;

        // A copy of the level text, so the font and colour match.
        money = Instantiate(levelText, levelText.transform.parent);
        money.name = "MoneyText";
        money.gameObject.SetActive(true);

        if (game == null) return;

        levelText.rectTransform.anchoredPosition += new Vector2(0f, 24f);
        money.rectTransform.anchoredPosition -= new Vector2(0f, 28f);

        flagSlot = MakeSlot("TopBar/ItemsPanel", "Items/BlueFlag", FlagPrice,
            "Blue Flag - $5\nClick a tile to mark every mine in the 3x3 around it. Right-click cancels.");
        ballSlot = MakeSlot("TopBar/FlagsPanel", "Items/SteelBall", BallPrice,
            "Steel Ball - $3\nRolls out and reveals 1 random number tile.");

        MakeTip(levelText.font);
    }

    private ItemSlot MakeSlot(string path, string art, int price, string description)
    {
        Transform panel = transform.Find(path);

        if (panel == null)
        {
            Debug.LogWarning("Item panel not found: " + path);
            return null;
        }

        ItemSlot slot = panel.gameObject.AddComponent<ItemSlot>();
        slot.Build(this, money, art, price, description);
        return slot;
    }

    public void Hover(ItemSlot slot)
    {
        hovered = slot;
    }

    public void Buy(ItemSlot slot)
    {
        if (game == null || Popups.IsOpen) return;

        bool worked = slot == flagSlot ? game.ToggleBlueFlag(slot.price) : game.UseSteelBall(slot.price);
        if (!worked) AudioManager.Play("unflag"); // not enough money, or nothing to use it on
    }

    private void MakeTip(TMP_FontAsset font)
    {
        GameObject box = new GameObject("ItemTip", typeof(RectTransform), typeof(Image));
        tip = (RectTransform)box.transform;
        tip.SetParent(transform, false);
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 1f);
        tip.pivot = new Vector2(0.5f, 1f);
        tip.sizeDelta = new Vector2(520f, 200f);

        Image image = box.GetComponent<Image>();
        image.color = new Color32(60, 36, 30, 245);
        image.raycastTarget = false;

        GameObject label = new GameObject("Text", typeof(RectTransform));
        RectTransform rect = (RectTransform)label.transform;
        rect.SetParent(tip, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(20f, 12f);
        rect.offsetMax = new Vector2(-20f, -12f);

        tipText = label.AddComponent<TextMeshProUGUI>();
        tipText.font = font;
        tipText.fontSize = 32f;
        tipText.color = Color.white;
        tipText.alignment = TextAlignmentOptions.Center;
        tipText.raycastTarget = false;
        box.SetActive(false);
    }

    private void Update()
    {
        money.text = "$" + GameProgress.Money;

        if (game == null) return;

        Refresh(flagSlot, game.FlagArmed);
        Refresh(ballSlot, false);

        bool show = hovered != null && !Popups.IsOpen;
        tip.gameObject.SetActive(show);
        if (!show) return;

        Vector3 slotPlace = transform.InverseTransformPoint(hovered.transform.position);
        tip.anchoredPosition = new Vector2(slotPlace.x, -165f);
        tip.SetAsLastSibling();
        tipText.text = game.ItemsReady ? hovered.description : hovered.description + "\n(Dig a tile first)";
    }

    private void Refresh(ItemSlot slot, bool selected)
    {
        if (slot != null) slot.Show(game.ItemsReady && GameProgress.Money >= slot.price, selected);
    }
}
