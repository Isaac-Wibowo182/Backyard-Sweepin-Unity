using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the settings menu and the end-of-level cards in code. HUD adds it automatically.
public class Popups : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    public static readonly Color Red = new Color32(254, 95, 85, 255);
    public static readonly Color Blue = new Color32(0, 157, 255, 255);
    public static readonly Color Orange = new Color32(253, 162, 0, 255);
    public static readonly Color Green = new Color32(80, 200, 130, 255);
    private static readonly Color Slate = new Color32(58, 70, 73, 255);
    private static readonly Color Dark = new Color32(30, 42, 45, 255);
    private static readonly Color Grey = new Color32(150, 160, 175, 255);

    private const float Width = 800f;

    private TMP_FontAsset font;
    private Sprite rounded;
    private GameObject overlay;
    private bool showingResult;

    public void Build(TMP_FontAsset hudFont)
    {
        font = hudFont;
        rounded = MakeRoundedSprite();

        // Bottom-right corner, clear of the top bar and the board.
        RectTransform button = MakeButton(transform, "Settings", Slate, OpenSettings);
        button.anchorMin = button.anchorMax = button.pivot = new Vector2(1f, 0f);
        button.anchoredPosition = new Vector2(-30f, 20f);
        button.sizeDelta = new Vector2(260f, 90f);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || showingResult) return;

        if (IsOpen) Close();
        else OpenSettings();
    }

    private void OnDestroy()
    {
        IsOpen = false;
    }

    private void Close()
    {
        if (overlay != null) Destroy(overlay);

        IsOpen = false;
        showingResult = false;
        PlayerPrefs.Save();
    }

    private void OpenSettings()
    {
        if (showingResult) return;

        RectTransform card = MakeCard("SETTINGS", Color.white, 750f);
        AddSlider(card, "Main", 180f, AudioManager.Master, v => AudioManager.Master = v);
        AddSlider(card, "Music", 260f, AudioManager.Music, v => AudioManager.Music = v);
        AddSlider(card, "SFX", 340f, AudioManager.Sfx, v => AudioManager.Sfx = v);

        TMP_Text newGameLabel = null;
        bool confirm = false;
        RectTransform newGame = AddWideButton(card, "New Game", Red, 440f, () =>
        {
            if (confirm) { StartNewRun(); return; }
            confirm = true; // a second click is needed, so a run is never lost by accident
            newGameLabel.text = "Click again to reset";
        });
        newGameLabel = newGame.GetComponentInChildren<TMP_Text>();

        AddWideButton(card, "Main Menu", Orange, 540f, () => SceneManager.LoadScene("MainMenu"));
        AddWideButton(card, "Close", Blue, 640f, Close);
    }

    // The Balatro-style card shown when a level ends.
    public void ShowResult(string title, Color titleColor, (string label, string value, Color color)[] rows,
        Sprite icon, (string label, Color color, Action action)[] buttons)
    {
        float height = 180f + rows.Length * 80f + (icon != null ? 130f : 0f) + buttons.Length * 100f + 20f;
        RectTransform card = MakeCard(title, titleColor, height);
        showingResult = true;
        float y = 170f;

        foreach (var row in rows)
        {
            RectTransform pill = Box(card, Grey, 0f, y, Width - 80f, 70f);
            Label(pill, row.label, 40f, Color.white, -170f, 0f, 340f);
            RectTransform valueBox = Box(pill, Dark, 180f, 7f, 330f, 56f);
            Label(valueBox, row.value, 40f, row.color, 0f, 0f, 320f);
            y += 80f;
        }

        if (icon != null)
        {
            RectTransform box = Box(card, Dark, 0f, y, Width - 80f, 120f);
            Label(box, "Defeated by", 40f, Color.white, -140f, 0f, 340f);
            Image image = Box(box, Color.white, 180f, 12f, 96f, 96f).GetComponent<Image>();
            image.sprite = icon;
            image.type = Image.Type.Simple;
            y += 130f;
        }

        y += 10f;

        foreach (var button in buttons)
        {
            AddWideButton(card, button.label, button.color, y, button.action);
            y += 100f;
        }
    }

    public static void StartNewRun()
    {
        GameProgress.ResetRun();
        SceneManager.LoadScene("MainGameLevel");
    }

    // ---------- Building blocks ----------

    private RectTransform MakeCard(string title, Color titleColor, float height)
    {
        Close();
        IsOpen = true;

        // Dims the screen and blocks clicks on anything behind it.
        overlay = new GameObject("Popup", typeof(RectTransform), typeof(Image));
        RectTransform dim = (RectTransform)overlay.transform;
        dim.SetParent(transform, false);
        Stretch(dim);
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        RectTransform border = Box(dim, Grey, 0f, 0f, Width + 12f, height + 12f);
        border.anchorMin = border.anchorMax = border.pivot = new Vector2(0.5f, 0.5f);
        border.anchoredPosition = Vector2.zero;

        RectTransform card = Box(border, Slate, 0f, 6f, Width, height);
        Label(card, title, 100f, titleColor, 0f, 0f, Width);
        ((RectTransform)card.GetChild(0)).sizeDelta = new Vector2(Width, 160f);
        return card;
    }

    // x is measured from the parent's center, y downward from its top.
    private RectTransform Box(Transform parent, Color color, float x, float y, float width, float height)
    {
        GameObject go = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(Shadow));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);

        Image image = go.GetComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        go.GetComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
        return rect;
    }

    private void Label(RectTransform parent, string text, float size, Color color, float x, float y, float width)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, parent.sizeDelta.y);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private RectTransform MakeButton(Transform parent, string text, Color color, Action action)
    {
        RectTransform rect = Box(parent, color, 0f, 0f, 500f, 85f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(() => { AudioManager.Play("click"); action(); });

        Label(rect, text, 44f, Color.white, 0f, 0f, 500f);
        Stretch((RectTransform)rect.GetChild(0));
        return rect;
    }

    private RectTransform AddWideButton(RectTransform card, string text, Color color, float y, Action action)
    {
        RectTransform rect = MakeButton(card, text, color, action);
        rect.anchoredPosition = new Vector2(0f, -y);
        rect.sizeDelta = new Vector2(Width - 160f, 85f);
        return rect;
    }

    private void AddSlider(RectTransform card, string name, float y, float value, Action<float> onChange)
    {
        RectTransform row = Box(card, Dark, 0f, y, Width - 80f, 70f);
        Label(row, name, 40f, Color.white, -250f, 0f, 180f);

        RectTransform track = Box(row, Grey, 80f, 23f, 420f, 24f);
        RectTransform fill = Box(track, Red, 0f, 0f, 0f, 0f);
        RectTransform handle = Box(track, Color.white, 0f, 0f, 0f, 0f);
        Stretch(fill);
        Stretch(handle);
        handle.sizeDelta = new Vector2(30f, 30f);

        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.value = value;
        slider.onValueChanged.AddListener(v => onChange(v));
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Sprite MakeRoundedSprite()
    {
        const int size = 32, radius = 10;
        Texture2D texture = new Texture2D(size, size) { filterMode = FilterMode.Point };

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                texture.SetPixel(x, y, dx * dx + dy * dy <= radius * radius ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.one * radius);
    }
}
