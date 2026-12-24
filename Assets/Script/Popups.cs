using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menus that open over the screen: settings, new run, leaderboard. Only one is open at a time.
// HUD adds the settings button and the Esc key to the game.
public class Popups : MonoBehaviour
{
    private static Sign sign;

    // The stopwatch and the board wait while a menu is open.
    public static bool IsOpen => sign != null;

    public static Sign Open(Transform canvas, string name, float width, float height)
    {
        Close();
        return sign = Sign.Open(canvas, name, width, height);
    }

    public void Build()
    {
        // Bottom-right corner, clear of the top bar and the board.
        Button button = PixelUI.Button(transform, "", GameArt.Main.wood, 0f, 0f, 112f, 104f, () => OpenSettings(transform, true));
        button.name = "Settings Button";
        PixelUI.Pin((RectTransform)button.transform, new Vector2(1f, 0f), -24f, 16f);
        button.transform.SetAsFirstSibling(); // behind all signs

        // The gear goes down with the button, like a text would.
        Image gear = PixelUI.Icon(button.GetComponentInChildren<TMP_Text>().transform, "scrap", 0f, 0f, 64f);
        PixelUI.Pin(gear.rectTransform, new Vector2(0.5f, 0.5f), 0f, 0f);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (IsOpen) Close();
        else OpenSettings(transform, true);
    }

    private void OnDestroy()
    {
        sign = null; // it is gone with the screen
    }

    public static void Close()
    {
        if (sign == null) return;

        PlayerPrefs.Save();
        sign.Close();
        sign = null;
    }

    public static void OpenSettings(Transform canvas, bool inGame)
    {
        if (SceneTransition.Busy) return;

        float height = inGame ? 924f : 812f;
        Open(canvas, "Settings", 960f, height);
        PixelUI.Title(sign.Panel, "SETTINGS", 56f, PixelUI.Gold, 0f, 34f, 800f, 60f);

        AddSlider("Main volume", 120f, AudioManager.Master, v => AudioManager.Master = v);
        AddSlider("Music", 211f, AudioManager.Music, v => AudioManager.Music = v);
        AddSlider("Sounds", 302f, AudioManager.Sfx, v => { AudioManager.Sfx = v; AudioManager.Play("dig"); });

        if (Application.isMobilePlatform) AddNote("Hold a finger on a tile to set a flag", 401f);
        else AddSwitch("Full screen", 393f, () => Screen.fullScreen ? "ON" : "OFF", () => Screen.fullScreen = !Screen.fullScreen);

        AddSwitch("Game speed", 484f, () => $"{GameFeel.Speed.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}x", NextSpeed);
        AddSwitch("Calm motion", 575f, () => GameFeel.ReducedMotion ? "ON" : "OFF", () => GameFeel.ReducedMotion = !GameFeel.ReducedMotion);

        if (inGame)
        {
            PixelUI.Button(sign.Panel, "NEW RUN", GameArt.Main.red, -217f, 680f, 420f, 96f, () => NewRunCard.Open(canvas), 28f);
            PixelUI.Button(sign.Panel, "MAIN MENU", GameArt.Main.wood, 217f, 680f, 420f, 96f, () => SceneTransition.Load("MainMenu"), 28f);
        }

        Button close = PixelUI.Button(sign.Panel, "CLOSE", GameArt.Main.green, 0f, height - 132f, 854f, 96f, Close);
        Sign.Select(close);
    }

    // 1, 1.5, 2 and back to 1.
    private static void NextSpeed()
    {
        GameFeel.Speed = GameFeel.Speed >= 2f ? 1f : GameFeel.Speed + 0.5f;
    }

    // ---------- Rows ----------

    private static RectTransform AddRow(string text, float y)
    {
        RectTransform row = PixelUI.Slot(sign.Panel, 0f, y, 854f, 76f).rectTransform;
        PixelUI.Label(row, text, 38f, PixelUI.Cream, -217f, 12f, 370f, 50f).alignment = TextAlignmentOptions.Left;
        return row;
    }

    private static void AddNote(string text, float y)
    {
        PixelUI.Label(sign.Panel, text, 36f, PixelUI.Quiet, 0f, y, 854f, 60f);
    }

    private static void AddSwitch(string text, float y, System.Func<string> state, System.Action change)
    {
        RectTransform row = AddRow(text, y);
        TMP_Text label = null;
        Button button = PixelUI.Button(row, state(), GameArt.Main.wood, 293f, -8f, 240f, 88f, () => { change(); label.text = state(); }, 28f);
        button.name = text + " Button";
        label = button.GetComponentInChildren<TMP_Text>();
    }

    // Ten steps, so it also works with the arrow keys.
    private static void AddSlider(string text, float y, float value, System.Action<float> change)
    {
        RectTransform row = AddRow(text, y);

        Image groove = PixelUI.Picture(row, null, 205f, 28f, 400f, 20f);
        groove.color = new Color32(63, 38, 49, 255);
        Image fill = PixelUI.Picture(groove.transform, null, 0f, 0f, 0f, 0f);
        fill.color = PixelUI.Gold;
        Image knob = PixelUI.Picture(groove.transform, GameArt.Main.wood.normal, 0f, 0f, 0f, 0f);

        PixelUI.Fill(fill.rectTransform);
        PixelUI.Fill(knob.rectTransform);
        knob.rectTransform.sizeDelta = new Vector2(44f, 36f);

        Slider slider = groove.gameObject.AddComponent<Slider>();
        slider.name = text + " Slider";
        slider.fillRect = fill.rectTransform;
        slider.handleRect = knob.rectTransform;
        slider.targetGraphic = knob;
        slider.maxValue = 10f;
        slider.wholeNumbers = true;
        slider.value = Mathf.Round(value * 10f);
        slider.onValueChanged.AddListener(v => change(v / 10f));
    }
}
