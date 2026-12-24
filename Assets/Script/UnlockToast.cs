using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A small sign under the top bar when the shop gets a new item. It never blocks the game.
public class UnlockToast : MonoBehaviour
{
    private const float Seconds = 3.5f;
    private const float Hidden = 180f; // this far up it is behind the top bar

    private readonly Queue<Item> waiting = new Queue<Item>();
    private RectTransform sign;
    private CanvasGroup group;
    private float left; // seconds until it goes away
    private float shown; // 0 to 1
    private Vector2 place;

    private void Awake()
    {
        Unlocks.Opened += waiting.Enqueue;
    }

    private void OnDestroy()
    {
        Unlocks.Opened -= waiting.Enqueue;
    }

    private void Update()
    {
        if (sign == null)
        {
            if (waiting.Count > 0) Show(waiting.Dequeue());
            return;
        }

        left -= GameFeel.Delta;
        Slide(GameFeel.Follow(shown, left > 0f ? 1f : 0f, left > 0f ? 14f : 20f));

        if (left <= 0f && shown <= 0f) Destroy(sign.gameObject);
    }

    private void Slide(float value)
    {
        shown = value;
        sign.anchoredPosition = place + Vector2.up * (GameFeel.ReducedMotion ? 0f : Hidden * (1f - shown));
        group.alpha = Mathf.Clamp01(shown * 2f);
    }

    private void Show(Item item)
    {
        Image panel = PixelUI.Panel(transform, 740f, 166f, 400f, 120f); // there is just enough room beside the score card
        panel.raycastTarget = false;
        sign = panel.rectTransform;

        // Over the shop, but it comes out from behind the top bar.
        Transform bar = transform.Find("TopBar");
        sign.SetSiblingIndex(bar != null ? bar.GetSiblingIndex() : 0);

        group = sign.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        place = sign.anchoredPosition;

        PixelUI.Icon(sign, item.id, -156f, 28f, 64f);
        PixelUI.Label(sign, "New in the shop!", 28f, PixelUI.Quiet, 38f, 18f, 300f, 36f).alignment = TextAlignmentOptions.Left;
        PixelUI.Label(sign, item.name, 32f, PixelUI.Gold, 38f, 54f, 300f, 40f).alignment = TextAlignmentOptions.Left;

        AudioManager.Play("unlock");
        left = Seconds;
        Slide(0f); // starts out of sight
    }
}
