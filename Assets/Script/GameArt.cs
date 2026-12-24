using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// All pictures and fonts for the screens that are made in code.
// Change them in the Inspector: Assets/Resources/GameArt.
[CreateAssetMenu(menuName = "Backyard Sweepin/Game Art")]
public class GameArt : ScriptableObject
{
    [Serializable]
    public struct ButtonLook
    {
        public Sprite normal;
        public Sprite hover;
        public Sprite pressed;
        public Color text;
    }

    [Header("Buttons")]
    public ButtonLook green;
    public ButtonLook wood;
    public ButtonLook red;

    [Header("Boxes")]
    public Sprite panel; // the wooden sign
    public Sprite slot; // a dark box in the wood

    [Header("Text")]
    public TMP_FontAsset font;
    public TMP_FontAsset titleFont;

    [Header("Pictures, found by their name")]
    public Sprite[] icons;

    private static GameArt art;
    private static Dictionary<string, Sprite> found; // the icons by name

    public static GameArt Main
    {
        get
        {
            if (art == null) art = Resources.Load<GameArt>("GameArt");
            return art;
        }
    }

    public static Sprite Icon(string name)
    {
        if (found == null)
        {
            found = new Dictionary<string, Sprite>();
            foreach (Sprite icon in Main.icons) if (icon != null) found[icon.name] = icon;
        }

        Sprite sprite;
        if (found.TryGetValue(name, out sprite) && sprite != null) return sprite;

        // Pictures can also just lie in Assets/Resources/Items.
        Texture2D picture = Resources.Load<Texture2D>("Items/" + name);
        if (picture != null)
        {
            picture.filterMode = FilterMode.Point; // sharp pixels
            sprite = Sprite.Create(picture, new Rect(0f, 0f, picture.width, picture.height), new Vector2(0.5f, 0.5f), picture.width);
            sprite.name = name;
            return found[name] = sprite;
        }

        Debug.LogError($"GameArt has no picture called '{name}'.", Main);
        return null;
    }
}
