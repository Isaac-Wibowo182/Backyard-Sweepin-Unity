using UnityEngine;

// Slides and fades a piece of UI into place when its screen opens. Put it on several objects
// with a slightly longer delay each time, and they follow each other like a wave.
public class SlideIn : MonoBehaviour
{
    [SerializeField] private Vector2 from = new Vector2(0f, -24f); // where it starts, seen from its place
    [SerializeField] private float delay;
    [SerializeField] private float seconds = 0.3f;
    [SerializeField] private float tooFar; // above 0 it swings a little past its place
    [SerializeField] private bool fade = true;

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 place;

    private void Start()
    {
        rect = (RectTransform)transform;
        place = rect.anchoredPosition;
        if (fade) group = gameObject.AddComponent<CanvasGroup>();
        if (GameFeel.ReducedMotion) from = Vector2.zero;

        StartCoroutine(GameFeel.Play(seconds, Pose, delay));
    }

    private void Pose(float t)
    {
        float arrived = tooFar > 0f ? GameFeel.EaseOutBack(t, tooFar) : GameFeel.EaseOut(t);
        rect.anchoredPosition = place + from * (1f - arrived);
        if (fade) group.alpha = GameFeel.EaseOut(t);
    }
}
