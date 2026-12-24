using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A wooden sign that drops in over the screen, with a dark layer behind it that catches all clicks.
// Put the content on its Panel.
public class Sign : MonoBehaviour
{
    private Image shade;
    private CanvasGroup group;
    private Vector2 place;
    private float lowered; // 0 is above the screen, 1 is in its place
    private bool leaving;

    public RectTransform Panel { get; private set; }

    // Without a top, the sign hangs in the middle of the screen.
    public static Sign Open(Transform canvas, string name, float width, float height, float top = -1f, float delay = 0f)
    {
        RectTransform area = PixelUI.Fill(PixelUI.Area(canvas, name, 0f, 0f, 0f, 0f));
        Sign sign = area.gameObject.AddComponent<Sign>();
        sign.group = area.gameObject.AddComponent<CanvasGroup>();
        sign.shade = PixelUI.Picture(area, null, 0f, 0f, 0f, 0f);
        PixelUI.Fill(sign.shade.rectTransform);

        sign.Panel = PixelUI.Panel(area, 0f, Mathf.Max(0f, top), width, height).rectTransform;
        if (top < 0f) PixelUI.Pin(sign.Panel, new Vector2(0.5f, 0.5f), 0f, 0f);
        sign.place = sign.Panel.anchoredPosition;

        sign.Lower(0f);
        sign.StartCoroutine(GameFeel.Play(GameFeel.ReducedMotion ? 0.15f : 0.36f, t => sign.Lower(GameFeel.EaseOutBack(t, 0.6f)), delay));
        return sign;
    }

    // Leaves the way it came, but quicker. Clicks go through it from now on.
    public void Close(Action gone = null)
    {
        if (leaving) return;

        leaving = true;
        group.blocksRaycasts = false;
        StopAllCoroutines();
        StartCoroutine(PullUp(gone));
    }

    // Lets Enter work right away.
    public static void Select(Button button)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private IEnumerator PullUp(Action gone)
    {
        float start = lowered;
        yield return GameFeel.Play(0.2f, t => Lower(Mathf.Lerp(start, 0f, GameFeel.EaseOutSoft(t))));

        gone?.Invoke();
        Destroy(gameObject);
    }

    private void Lower(float value)
    {
        lowered = value;

        // Just far enough to be out of sight above the screen.
        float screen = ((RectTransform)transform).rect.height;
        float height = Panel.anchorMin.y > 0.9f ? -place.y + Panel.rect.height / 2f : screen / 2f + Panel.rect.height / 2f - place.y;
        Panel.anchoredPosition = place + Vector2.up * (GameFeel.ReducedMotion ? 0f : (height + 20f) * (1f - lowered));

        if (GameFeel.ReducedMotion) group.alpha = Mathf.Clamp01(lowered);

        Color color = PixelUI.Shade;
        color.a *= Mathf.Clamp01(lowered);
        shade.color = color;
    }
}
