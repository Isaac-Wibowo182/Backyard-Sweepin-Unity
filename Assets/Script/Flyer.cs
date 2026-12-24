using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// A picture that flies over the screen, such as a coin to the money counter.
public class Flyer : MonoBehaviour
{
    // Both places are in screen pixels.
    public static void Launch(string icon, Vector2 from, Vector2 to, float delay, Action arrived = null)
    {
        if (HUD.Instance == null || GameFeel.ReducedMotion)
        {
            arrived?.Invoke();
            return;
        }

        Image image = PixelUI.Icon(HUD.Instance.transform, icon, 0f, 0f, 64f);
        image.transform.position = from;
        image.gameObject.AddComponent<Flyer>().StartCoroutine(Fly(image, icon, from, to, delay, arrived));
    }

    private static IEnumerator Fly(Image image, string icon, Vector2 from, Vector2 to, float delay, Action arrived)
    {
        image.enabled = false;
        float hop = Screen.height * 0.07f;

        // Jumps out of the ground, then goes to its place.
        yield return GameFeel.Play(0.2f, t =>
        {
            image.enabled = true;
            float up = GameFeel.EaseOut(t);
            image.transform.position = from + Vector2.up * (hop * up);
            image.transform.localScale = Vector3.one * (0.5f + 0.5f * up);
        }, delay);

        from += Vector2.up * hop;
        bool turns = icon == "coin";

        yield return GameFeel.Play(0.34f, t =>
        {
            float way = GameFeel.EaseInOut(t);
            image.transform.position = Vector2.Lerp(from, to, way);
            if (turns) image.transform.localScale = new Vector3(Mathf.Abs(Mathf.Cos(t * Mathf.PI * 2f)), 1f, 1f);
        });

        arrived?.Invoke();
        Destroy(image.gameObject);
    }
}
