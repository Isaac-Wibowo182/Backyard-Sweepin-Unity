using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One place for an item in the top bar.
public class ItemSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private const float Size = 64f;

    private ItemBar bar;
    private Image icon;
    private Image empty;
    private Image selection;
    private TMP_Text count;
    private Image padlock;
    private int amount;

    public Item Item { get; private set; }
    public Vector2 OnScreen => PixelUI.OnScreen((RectTransform)transform);

    public static ItemSlot Create(ItemBar bar, RectTransform box, float x)
    {
        // The see-through picture makes the whole place clickable.
        Image area = PixelUI.Picture(box, null, x, 4f, ItemBar.SlotWidth, box.sizeDelta.y - 8f);
        area.color = Color.clear;
        area.name = "Slot";

        ItemSlot slot = area.gameObject.AddComponent<ItemSlot>();
        float top = (area.rectTransform.sizeDelta.y - Size) / 2f;
        slot.bar = bar;
        slot.empty = PixelUI.Icon(area.transform, "empty", 0f, top, Size);
        slot.selection = PixelUI.Icon(area.transform, "select", 0f, top - 8f, Size + 16f);
        slot.icon = PixelUI.Icon(area.transform, "flag", 0f, top, Size);
        slot.padlock = PixelUI.Icon(area.transform, "lock", 0f, top + 12f, 40f);
        slot.padlock.enabled = false;
        slot.count = PixelUI.Title(area.transform, "", 22f, PixelUI.Cream, 9f, top + 38f, 56f, 32f);
        slot.count.alignment = TextAlignmentOptions.Right;
        slot.count.outlineWidth = 0.35f;
        slot.count.outlineColor = new Color32(63, 38, 49, 255);
        slot.selection.enabled = false;
        slot.Show(null);
        return slot;
    }

    // A number below 0 shows no number.
    public void Show(Item item, int amount = -1)
    {
        Item = item;
        this.amount = amount;
        padlock.enabled = false;
        icon.enabled = item != null;
        empty.enabled = item == null;
        count.text = amount < 0 ? "" : amount.ToString();

        if (item == null) return;

        icon.sprite = GameArt.Icon(item.id);
        icon.color = amount == 0 ? new Color(1f, 1f, 1f, 0.35f) : Color.white; // none left
    }

    // A boss can lock items.
    public void Lock()
    {
        if (Item == null || amount == 0) return;

        padlock.enabled = true;
        icon.color = new Color(1f, 1f, 1f, 0.3f);
    }

    // Looks empty until its item has flown here and jumps.
    public void Wait()
    {
        icon.enabled = false;
        empty.enabled = true;
    }

    public void Select(bool selected)
    {
        selection.enabled = selected;
    }

    // Shows that this item just did something.
    public void Jump()
    {
        icon.enabled = Item != null;
        empty.enabled = Item == null;
        if (!isActiveAndEnabled || GameFeel.ReducedMotion) return;

        StopAllCoroutines();
        StartCoroutine(GameFeel.Play(0.36f, t =>
        {
            float up = Mathf.Sin(t * Mathf.PI);
            icon.transform.localScale = Vector3.one * (1f + 0.3f * up);
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 4f) * 10f * (1f - t));
        }));
    }

    public void OnPointerEnter(PointerEventData pointer)
    {
        if (Input.mousePresent) bar.Hover(this); // a finger does not hover
    }

    public void OnPointerExit(PointerEventData pointer)
    {
        bar.Hover(null);
    }

    public void OnPointerClick(PointerEventData pointer)
    {
        if (pointer.button == PointerEventData.InputButton.Left) bar.Click(this);
    }
}
