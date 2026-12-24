using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The HP of the player, on a small sign that hangs from the top bar.
// A mine breaks a heart, and healing fills one again.
public class Hearts : MonoBehaviour
{
    private const float Size = 64f;
    private const float Step = 60f; // from one heart to the next
    private const float BeatSeconds = 1.4f;

    private static readonly Color Pain = new Color32(228, 59, 68, 90);

    private static Hearts instance;

    private readonly List<Image> hearts = new List<Image>();
    private Image pain; // red, over the yard for a moment
    private Coroutine flash;
    private int full; // how many are red now

    public static void Create(Transform canvas)
    {
        Image sign = PixelUI.Panel(canvas, 0f, 0f, Game.MaxHp * Step + 36f, 104f);
        sign.name = "Hearts";
        PixelUI.Pin(sign.rectTransform, new Vector2(0f, 1f), 24f, -136f);
        sign.transform.SetAsFirstSibling(); // its top is behind the top bar

        instance = sign.gameObject.AddComponent<Hearts>();
        for (int i = 0; i < Game.MaxHp; i++)
        {
            instance.hearts.Add(PixelUI.Icon(sign.transform, "heart", (i - (Game.MaxHp - 1) / 2f) * Step, 24f, Size));
        }

        instance.pain = PixelUI.Picture(canvas, null, 0f, 0f, 0f, 0f);
        instance.pain.name = "Pain";
        instance.pain.raycastTarget = false;
        instance.pain.enabled = false;
        PixelUI.Fill(instance.pain.rectTransform).SetAsFirstSibling(); // over the yard, but behind all signs
        Refresh();
    }

    // Shows the HP of the run, without any movement.
    public static void Refresh()
    {
        if (instance != null) instance.Show(Run.Hp);
    }

    // The player just lost 1 HP at this place on the screen.
    public static void Break(Vector2 at)
    {
        if (instance == null) return;

        instance.Show(Mathf.Max(0, instance.full - 1));
        instance.StartCoroutine(instance.Crack(instance.hearts[instance.full]));
        if (instance.flash != null) instance.StopCoroutine(instance.flash);
        instance.flash = instance.StartCoroutine(instance.Flash());
        instance.StartCoroutine(instance.Lose(at));
    }

    // The player just got 1 HP. A heart flies from this place on the screen to the others.
    public static void Fill(Vector2 from, float delay = 0f)
    {
        if (instance == null) return;

        RectTransform place = instance.hearts[Run.Hp - 1].rectTransform;
        Flyer.Launch("heart", from, PixelUI.OnScreen(place), delay, () =>
        {
            if (HUD.Frozen) return; // the run ended while it was on its way

            AudioManager.Play("heal");
            Refresh();
            if (!GameFeel.ReducedMotion) instance.StartCoroutine(GameFeel.Play(0.26f, t => place.localScale = Vector3.one * (1.45f - 0.45f * GameFeel.EaseOut(t))));
        });
    }

    private void Show(int amount)
    {
        full = amount;

        for (int i = 0; i < hearts.Count; i++)
        {
            hearts[i].sprite = GameArt.Icon(i < full ? "heart" : "heart_empty");
            hearts[i].transform.localScale = Vector3.one;
        }
    }

    // The last heart beats, because the next mine ends the run.
    private void Update()
    {
        if (full != 1 || hearts.Count == 1 || HUD.Frozen || GameFeel.ReducedMotion) return;

        float beat = Mathf.Sin(Mathf.Clamp01(Time.unscaledTime % BeatSeconds / 0.3f) * Mathf.PI);
        hearts[0].transform.localScale = Vector3.one * (1f + 0.14f * beat);
    }

    // Breaks in two, shakes, and leaves an empty place.
    private IEnumerator Crack(Image heart)
    {
        Vector2 place = new Vector2((hearts.IndexOf(heart) - (hearts.Count - 1) / 2f) * Step, heart.rectTransform.anchoredPosition.y);
        heart.sprite = GameArt.Icon("heart_broken");

        yield return GameFeel.Play(0.45f, t =>
        {
            float shake = GameFeel.ReducedMotion ? 0f : Mathf.Sin(t * Mathf.PI * 8f) * 8f * (1f - t);
            heart.rectTransform.anchoredPosition = place + Vector2.right * shake;
        });

        Show(full);
    }

    private IEnumerator Flash()
    {
        pain.enabled = true;

        yield return GameFeel.Play(0.4f, t =>
        {
            Color color = Pain;
            color.a *= 1f - GameFeel.EaseOutSoft(t);
            pain.color = color;
        });

        pain.enabled = false;
    }

    // "-1" rises from the mine, so nobody has to look at the corner to know what happened.
    private IEnumerator Lose(Vector2 at)
    {
        RectTransform area = PixelUI.Area(transform.parent, "Lost HP", 0f, 0f, 160f, 64f);
        CanvasGroup group = area.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        TMP_Text text = PixelUI.Title(area, "-1", 40f, PixelUI.Cream, -36f, 0f, 88f, 64f);
        text.outlineWidth = 0.35f;
        text.outlineColor = new Color32(63, 38, 49, 255);
        PixelUI.Icon(area, "heart", 36f, 0f, 64f);

        float rise = GameFeel.ReducedMotion ? 0f : Screen.height * 0.08f;

        yield return GameFeel.Play(0.9f, t =>
        {
            area.position = at + Vector2.up * (Screen.height * 0.03f + rise * GameFeel.EaseOutSoft(t));
            group.alpha = Mathf.Clamp01((1f - t) * 3f); // stays, and is gone at the end
        });

        Destroy(area.gameObject);
    }
}
