using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Next to Dugg: how many digs followed each other, and how much time is left for the next one.
// The longer the combo, the bigger the fire.
public class ComboMeter : MonoBehaviour
{
    private const int From = 3; // smaller ones are not worth a fire
    private const float BarWidth = 240f;

    private Game game;
    private CanvasGroup group;
    private RectTransform fire;
    private TMP_Text text;
    private RectTransform bar;
    private int shownCombo;
    private float heat; // 0 to 1
    private float bump;

    public bool Burning => shownCombo >= From;

    public static ComboMeter Create(Transform canvas, Game game)
    {
        RectTransform area = PixelUI.Area(canvas, "Combo", 0f, 0f, 320f, 120f);
        PixelUI.Pin(area, Vector2.zero, 200f, 8f);
        area.SetAsFirstSibling(); // behind all signs

        ComboMeter meter = area.gameObject.AddComponent<ComboMeter>();
        meter.game = game;
        meter.group = area.gameObject.AddComponent<CanvasGroup>();
        meter.group.alpha = 0f;
        meter.group.blocksRaycasts = false;

        Image flames = PixelUI.Icon(area, "fire1", 0f, 0f, 128f);
        flames.gameObject.AddComponent<FlipBook>().Show("fire1", "fire2", "fire3");
        meter.fire = flames.rectTransform;
        PixelUI.Pin(meter.fire, Vector2.zero, 64f, 26f);
        meter.fire.pivot = new Vector2(0.5f, 0f); // it grows upwards

        meter.text = PixelUI.Title(area, "", 48f, PixelUI.Cream, 62f, 40f, 190f, 56f);
        meter.text.alignment = TextAlignmentOptions.Left;
        meter.text.outlineWidth = 0.35f;
        meter.text.outlineColor = new Color32(63, 38, 49, 255);

        PixelUI.Picture(area, null, -28f, 98f, BarWidth + 8f, 20f).color = new Color32(63, 38, 49, 255);
        Image left = PixelUI.Picture(area, null, -28f, 102f, BarWidth, 12f);
        left.color = PixelUI.Gold;
        meter.bar = left.rectTransform;
        meter.bar.pivot = new Vector2(0f, 0.5f);
        meter.bar.anchoredPosition = new Vector2(-28f - BarWidth / 2f, meter.bar.anchoredPosition.y);
        return meter;
    }

    private void Update()
    {
        if (game.Combo > shownCombo && !GameFeel.ReducedMotion) bump = 0.25f;
        shownCombo = game.Combo;

        // The last number stays while the fire goes out.
        if (Burning) text.text = $"x{shownCombo}";

        group.alpha = GameFeel.Follow(group.alpha, Burning ? 1f : 0f, Burning ? 30f : 12f);
        if (group.alpha <= 0f) return;

        heat = GameFeel.Follow(heat, Burning ? Mathf.Clamp01(shownCombo / 15f) : 0f, 8f);
        bump = GameFeel.Follow(bump, 0f, 14f);

        float size = Mathf.Round((0.6f + 0.55f * heat) * 32f) / 32f; // in whole art pixels
        fire.localScale = new Vector3(size, size, 1f);
        text.transform.localScale = Vector3.one * (1f + bump);
        bar.sizeDelta = new Vector2(Mathf.Ceil(BarWidth * game.ComboLeft / 4f) * 4f, bar.sizeDelta.y);
    }
}
