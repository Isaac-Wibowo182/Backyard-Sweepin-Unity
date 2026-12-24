using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds UI in the wooden pixel style of the game. One art pixel is 4 units.
// Every part is placed by the center of its parent (x) and the distance from its top (y).
public static class PixelUI
{
    public static readonly Color Cream = new Color32(255, 241, 214, 255);
    public static readonly Color Gold = new Color32(255, 205, 92, 255);
    public static readonly Color Red = new Color32(255, 135, 120, 255);
    public static readonly Color Quiet = new Color32(214, 168, 134, 255); // less important text
    public static readonly Color Shade = new Color32(24, 15, 23, 150); // over the game behind a sign

    private static readonly Regex Number = new Regex(@"\$?\d+(?:[:.,x/]\d+)*%?(?![^<]*>)"); // but not inside of a tag

    public static RectTransform Area(Transform parent, string name, float x, float y, float width, float height)
    {
        RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, -y - height / 2f);
        return rect;
    }

    // Moves a part to a corner, an edge or the middle of its parent. (0, 0) is the bottom left, (1, 1) the top right.
    public static void Pin(RectTransform rect, Vector2 corner, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = new Vector2(x, y);
    }

    // Fills its whole parent.
    public static RectTransform Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static Image Picture(Transform parent, Sprite sprite, float x, float y, float width, float height)
    {
        Image image = Area(parent, sprite != null ? sprite.name : "Picture", x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        return image;
    }

    public static Image Panel(Transform parent, float x, float y, float width, float height)
    {
        return Picture(parent, GameArt.Main.panel, x, y, width, height);
    }

    public static Image Slot(Transform parent, float x, float y, float width, float height)
    {
        return Picture(parent, GameArt.Main.slot, x, y, width, height);
    }

    public static Image Icon(Transform parent, string icon, float x, float y, float size)
    {
        Image image = Picture(parent, GameArt.Icon(icon), x, y, size, size);
        image.raycastTarget = false;
        return image;
    }

    public static TMP_Text Label(Transform parent, string text, float size, Color color, float x, float y, float width, float height)
    {
        TextMeshProUGUI label = Area(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = GameArt.Main.font;
        label.text = Numbers(text);
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    public static TMP_Text Title(Transform parent, string text, float size, Color color, float x, float y, float width, float height)
    {
        TMP_Text label = Label(parent, "", size, color, x, y, width, height);
        label.font = GameArt.Main.titleFont;
        label.text = text;
        return label;
    }

    // In the text font a 5 looks like an S. Numbers get the font of the titles, where they are clear.
    public static string Numbers(string text)
    {
        TMP_FontAsset clear = GameArt.Main.titleFont;
        MaterialReferenceManager.AddFontAsset(clear); // so the tag finds it
        return Number.Replace(text, "<font=\"" + clear.name + "\"><size=68%>$0</size></font>");
    }

    public static Button Button(Transform parent, string text, GameArt.ButtonLook look, float x, float y, float width, float height, Action action, float size = 32f)
    {
        Image image = Picture(parent, look.normal, x, y, width, height);
        image.name = text + " Button";

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState { highlightedSprite = look.hover, pressedSprite = look.pressed, selectedSprite = look.hover };

        // The front of the button is a bit higher than its middle.
        TMP_Text label = Title(image.transform, text, size, look.text, 0f, 0f, width, height);
        Fill(label.rectTransform).anchoredPosition = new Vector2(0f, 8f);

        image.gameObject.AddComponent<PressedLabel>();
        button.onClick.AddListener(() => { AudioManager.Play("click"); action(); });
        return button;
    }

    // Gives a button other wood, for example because it is switched on.
    public static void SetLook(Button button, GameArt.ButtonLook look)
    {
        button.image.sprite = look.normal;
        button.spriteState = new SpriteState { highlightedSprite = look.hover, pressedSprite = look.pressed, selectedSprite = look.hover };
        button.GetComponentInChildren<TMP_Text>().color = look.text;
    }

    // A button that can't be used now is darker. It still reacts to a click, so it can say no.
    public static void SetUsable(Button button, bool usable)
    {
        button.image.color = usable ? Color.white : new Color(0.62f, 0.56f, 0.56f, 1f);
        button.GetComponentInChildren<TMP_Text>().alpha = usable ? 1f : 0.55f;
    }

    // The same place on the screen, for a canvas that covers the whole screen.
    public static Vector2 OnScreen(RectTransform rect)
    {
        return rect.TransformPoint(rect.rect.center);
    }
}
