using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One item panel in the top bar: icon, price, click to buy, hover to read.
public class ItemSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public int price;
    public string description;

    private ItemShop shop;
    private RawImage icon;
    private TMP_Text label;

    public void Build(ItemShop owner, TMP_Text style, string art, int cost, string text)
    {
        shop = owner;
        price = cost;
        description = text;

        // The panel must catch the mouse.
        Graphic background = GetComponent<Graphic>();
        if (background == null)
        {
            background = gameObject.AddComponent<Image>();
            background.color = Color.clear;
        }
        background.raycastTarget = true;

        GameObject picture = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
        Place((RectTransform)picture.transform, -60f, new Vector2(80f, 80f));
        icon = picture.GetComponent<RawImage>();
        Texture2D texture = Resources.Load<Texture2D>(art);
        if (texture != null) texture.filterMode = FilterMode.Point;
        icon.texture = texture;
        icon.raycastTarget = false;

        label = Instantiate(style, transform);
        label.gameObject.SetActive(true);
        label.text = "$" + price;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        Place(label.rectTransform, 60f, new Vector2(120f, 80f));
    }

    private void Place(RectTransform rect, float x, Vector2 size)
    {
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = size;
    }

    // Faded when it can't be used, bigger while the blue flag is waiting for a tile.
    public void Show(bool usable, bool selected)
    {
        Color tint = usable || selected ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        icon.color = tint;
        label.alpha = tint.a;
        icon.transform.localScale = Vector3.one * (selected ? 1.25f : 1f);
    }

    public void OnPointerEnter(PointerEventData data) => shop.Hover(this);
    public void OnPointerExit(PointerEventData data) => shop.Hover(null);

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) shop.Buy(this);
    }
}
