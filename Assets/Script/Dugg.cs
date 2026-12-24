using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Dugg in the corner of the screen. His face shows how it is going.
public class Dugg : MonoBehaviour
{
    public enum Mood { Calm, Happy, Wow, Worried, Dizzy }

    private const float Height = 160f;

    private static Dugg instance;

    private Image image;
    private RectTransform rect;
    private Mood mood;
    private float moodLeft; // seconds until he is calm again
    private float nextBlink = 2f;
    private Vector2 place;

    public static void Create(Transform canvas)
    {
        Image image = PixelUI.Icon(canvas, "dugg", 0f, 0f, Height);
        image.name = "Dugg";
        image.rectTransform.sizeDelta = new Vector2(Height * 1.1f, Height); // the picture has 44 x 40 pixels
        PixelUI.Pin(image.rectTransform, Vector2.zero, 16f, 0f);
        image.transform.SetAsFirstSibling();

        instance = image.gameObject.AddComponent<Dugg>();
        instance.image = image;
        instance.rect = image.rectTransform;
        instance.place = image.rectTransform.anchoredPosition;
    }

    // Dizzy stays until the next run. Everything else is over after a moment.
    public static void React(Mood mood, float seconds = 1.4f)
    {
        if (instance == null) return;

        bool isNew = mood != instance.mood;
        instance.mood = mood;
        instance.moodLeft = mood == Mood.Dizzy ? Mathf.Infinity : seconds;
        instance.Draw();

        if (isNew && mood != Mood.Calm && !GameFeel.ReducedMotion)
        {
            instance.StopAllCoroutines();
            instance.StartCoroutine(instance.Hop(mood == Mood.Wow ? 28f : 16f));
        }
    }

    private void Update()
    {
        if (mood != Mood.Calm)
        {
            moodLeft -= Time.deltaTime;
            if (moodLeft <= 0f) mood = Mood.Calm;
        }

        Draw();
    }

    private void Draw()
    {
        image.sprite = GameArt.Icon(Face());
    }

    private string Face()
    {
        switch (mood)
        {
            case Mood.Happy: return "dugg_happy";
            case Mood.Wow: return "dugg_wow";
            case Mood.Worried: return "dugg_worried";
            case Mood.Dizzy: return GameFeel.ReducedMotion || Time.time * 4f % 2f < 1f ? "dugg_dizzy1" : "dugg_dizzy2";
        }

        // Blinks now and then.
        if (Time.time > nextBlink + 0.12f) nextBlink = Time.time + Random.Range(2f, 5f);
        return Time.time > nextBlink ? "dugg_blink" : "dugg";
    }

    private IEnumerator Hop(float height)
    {
        yield return GameFeel.Play(0.28f, t => rect.anchoredPosition = place + Vector2.up * (Mathf.Sin(t * Mathf.PI) * height));
    }
}
