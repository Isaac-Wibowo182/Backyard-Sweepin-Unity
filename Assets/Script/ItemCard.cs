using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The card under a slot in the top bar: what the item does, and buttons to use or sell it.
public class ItemCard : MonoBehaviour, IPointerClickHandler
{
    private const float Width = 440f;
    private const float Border = 32f;

    private ItemBar bar;
    private RectTransform rect;
    private CanvasGroup group;
    private TMP_Text title;
    private TMP_Text text;
    private TMP_Text hint;
    private Button use;
    private Button sell;
    private float shown;
    private bool visible;
    private float hiddenAt = -1f;

    public static ItemCard Create(ItemBar bar)
    {
        Image panel = PixelUI.Panel(bar.transform, 0f, 0f, Width, 100f);
        panel.name = "Item Card";

        ItemCard card = panel.gameObject.AddComponent<ItemCard>();
        card.bar = bar;
        card.rect = panel.rectTransform;
        card.rect.pivot = new Vector2(0.5f, 1f); // it opens from the slot above it
        card.group = panel.gameObject.AddComponent<CanvasGroup>();
        card.title = PixelUI.Label(panel.transform, "", 40f, PixelUI.Gold, 0f, Border - 6f, Width - 2f * Border, 46f);
        card.text = PixelUI.Label(panel.transform, "", 32f, PixelUI.Cream, 0f, Border + 46f, Width - 2f * Border, 40f);
        card.text.alignment = TextAlignmentOptions.Top;
        card.hint = PixelUI.Label(panel.transform, "", 30f, PixelUI.Gold, 0f, 0f, Width - 2f * Border, 40f);
        card.use = PixelUI.Button(panel.transform, "USE", GameArt.Main.green, 0f, 0f, 150f, 84f, bar.UseSelected, 24f);
        card.sell = PixelUI.Button(panel.transform, "SELL", GameArt.Main.wood, 0f, 0f, 214f, 84f, bar.SellSelected, 24f);
        card.group.alpha = 0f;
        card.group.blocksRaycasts = false;
        return card;
    }

    // With buttons it can be used or sold; without, it only explains the item.
    public void Show(ItemSlot slot, bool buttons, bool canUse, string hintText)
    {
        Item item = slot.Item;
        bool canSell = buttons && item.kind != ItemKind.Flag;
        canUse = buttons && canUse;

        title.text = item.name;
        text.text = PixelUI.Numbers(item.text);
        float y = Border + 46f + text.GetPreferredValues(text.text, Width - 2f * Border, Mathf.Infinity).y + 12f;

        hint.text = hintText;
        hint.gameObject.SetActive(hintText != "");
        if (hintText != "") { Place(hint.rectTransform, 0f, y); y += 48f; }

        use.gameObject.SetActive(canUse);
        sell.gameObject.SetActive(canSell);
        sell.GetComponentInChildren<TMP_Text>().text = $"SELL ${item.SellPrice}";
        if (canUse || canSell) y += 8f;
        if (canUse) Place((RectTransform)use.transform, canSell ? -113f : 0f, y);
        if (canSell) Place((RectTransform)sell.transform, canUse ? 81f : 0f, y);
        if (canUse || canSell) y += 84f;

        rect.sizeDelta = new Vector2(Width, y + Border - 8f);

        // Below the slot, but never over the edge of the screen.
        RectTransform canvas = (RectTransform)transform.parent;
        float half = canvas.rect.width / 2f - Width / 2f - 16f;
        Vector2 place = canvas.InverseTransformPoint(slot.transform.position);
        rect.anchoredPosition = new Vector2(Mathf.Clamp(place.x - canvas.rect.center.x, -half, half), -164f);

        // Going from slot to slot is instant, only the first card opens.
        if (!visible && Time.unscaledTime - hiddenAt > 0.3f && !GameFeel.ReducedMotion) shown = 0f;
        else if (!visible) shown = 1f;

        visible = true;
        group.blocksRaycasts = buttons;
        transform.SetAsLastSibling();
        Pose();
    }

    public void Hide()
    {
        if (!visible) return;

        visible = false;
        hiddenAt = Time.unscaledTime;
        group.blocksRaycasts = false;
    }

    // True above the card and in the gap between it and its slot.
    public bool IsUnder(Vector2 screenPoint)
    {
        if (!visible) return false;

        Vector2 point = transform.InverseTransformPoint(screenPoint);
        Rect area = rect.rect;
        return point.x > area.xMin - 12f && point.x < area.xMax + 12f && point.y > area.yMin - 12f && point.y < area.yMax + 60f;
    }

    public void OnPointerClick(PointerEventData pointer)
    {
        bar.TapCard();
    }

    private static void Place(RectTransform part, float x, float y)
    {
        part.anchoredPosition = new Vector2(x, -y - part.sizeDelta.y / 2f);
    }

    private void Update()
    {
        float target = visible ? 1f : 0f;
        if (Mathf.Approximately(shown, target)) return;

        shown = GameFeel.Follow(shown, target, visible ? 26f : 40f);
        Pose();
    }

    private void Pose()
    {
        group.alpha = shown;
        transform.localScale = Vector3.one * (0.94f + 0.06f * shown);
    }
}
