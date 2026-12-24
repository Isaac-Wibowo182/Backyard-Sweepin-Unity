using UnityEngine;
using UnityEngine.UI;

// Shows a few pictures one after another, over and over.
[RequireComponent(typeof(Image))]
public class FlipBook : MonoBehaviour
{
    private const float PerSecond = 8f;

    private Image image;
    private Sprite[] pages;

    public void Show(params string[] icons)
    {
        image = GetComponent<Image>();
        pages = new Sprite[icons.Length];
        for (int i = 0; i < icons.Length; i++) pages[i] = GameArt.Icon(icons[i]);
        image.sprite = pages[0];
    }

    private void Update()
    {
        if (pages == null || GameFeel.ReducedMotion) return;

        image.sprite = pages[(int)(Time.unscaledTime * PerSecond) % pages.Length];
    }
}
