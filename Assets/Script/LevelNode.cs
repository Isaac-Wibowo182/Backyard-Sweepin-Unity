using System.Collections;
using UnityEngine;

// Put on each of the 8 level markers on the map. MapStreets makes copies of them for the other levels.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class LevelNode : MonoBehaviour
{
    private const float Pixel = 1f / 16f; // one art pixel on the map

    public int level = 1;

    [Header("Look for each state")]
    public Sprite lockedSprite;
    public Sprite openSprite;
    public Sprite completedSprite;

    private SpriteRenderer coin; // the picture, which moves while the area to click stays in place
    private bool hovered;
    private bool pressed;
    private float lift; // these three are in art pixels
    private float hop;
    private float shake;

    // The last marker stands for everything that comes after the last level.
    private bool Endless => level > Levels.Last;

    // Only the next level can be played. A clean yard stays clean.
    private bool Playable => Endless ? GameProgress.Completed >= Levels.Last : level == GameProgress.Unlocked;

    // Bosses have their own look.
    public void PickPictures()
    {
        lockedSprite = GameArt.Icon(!Endless && Levels.IsBoss(level) ? "LevelLockedFinal" : "LevelLocked");
        openSprite = GameArt.Icon(Endless ? "LevelEndless" : "LevelOpen" + level);
        completedSprite = Endless ? openSprite : GameArt.Icon("LevelDone" + level);
    }

    private void Start()
    {
        coin = MakeCoin();

        // Start with what the player saw last time. What is new turns over in front of them.
        int seen = GameProgress.SeenOnMap < 0 ? GameProgress.Completed : GameProgress.SeenOnMap;
        coin.sprite = LookAfter(seen);

        if (LookAfter(GameProgress.Completed) != coin.sprite)
        {
            // The completed level goes first, and that opens the next one. In a new run they all turn back.
            bool backwards = seen > GameProgress.Completed;
            float wait = backwards ? 0.08f * Mathf.Min(seen + 1 - level, 6) : level > GameProgress.Completed ? 0.3f : 0f;
            StartCoroutine(TurnOver(0.45f + wait));
        }
        else if (Playable)
        {
            StartCoroutine(Invite());
        }
    }

    private void OnDestroy()
    {
        GameProgress.SeenOnMap = GameProgress.Completed;
    }

    // The picture for this level when a number of levels are completed.
    private Sprite LookAfter(int completed)
    {
        if (level <= completed) return completedSprite;
        return level == completed + 1 ? openSprite : lockedSprite;
    }

    private SpriteRenderer MakeCoin()
    {
        SpriteRenderer marker = GetComponent<SpriteRenderer>();
        SpriteRenderer copy = new GameObject("Coin").AddComponent<SpriteRenderer>();
        copy.transform.SetParent(transform, false);
        copy.sharedMaterial = marker.sharedMaterial;
        copy.sortingLayerID = marker.sortingLayerID;
        copy.sortingOrder = marker.sortingOrder;
        marker.enabled = false;
        return copy;
    }

    private void Update()
    {
        // Lifts towards the mouse and goes down when it is pressed.
        lift = GameFeel.Follow(lift, pressed ? -1f : hovered ? 2f : 0f, 28f);
        coin.transform.localPosition = new Vector3(shake, lift + hop, 0f) * Pixel;
    }

    // Tosses the marker like a coin, so it lands on its new side.
    private IEnumerator TurnOver(float delay)
    {
        Sprite side = LookAfter(GameProgress.Completed);

        yield return GameFeel.Play(GameFeel.ReducedMotion ? 0f : 0.45f, t =>
        {
            float turn = GameFeel.EaseInOut(t);
            if (turn > 0.5f) coin.sprite = side;
            coin.transform.localScale = new Vector3(Mathf.Abs(Mathf.Cos(turn * Mathf.PI)), 1f, 1f);
            hop = Mathf.Sin(t * Mathf.PI) * 8f;
        }, delay);

        if (level > GameProgress.Completed) yield return Invite();
    }

    // Now and then the next level hops, so it is easy to find on the map.
    private IEnumerator Invite()
    {
        yield return new WaitForSeconds(2.5f);

        while (!GameFeel.ReducedMotion)
        {
            if (!hovered) yield return GameFeel.Play(0.5f, t => hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (5f - 3f * t));
            yield return new WaitForSeconds(5f);
        }
    }

    private void OnMouseEnter()
    {
        hovered = Playable && Input.mousePresent; // a finger does not hover
    }

    private void OnMouseExit()
    {
        hovered = false;
        pressed = false;
    }

    private void OnMouseDown()
    {
        if (Playable) pressed = true;
        else StartCoroutine(GameFeel.Play(0.28f, t => shake = Mathf.Sin(t * Mathf.PI * 6f) * 2f * (1f - t))); // a short "no"
    }

    private void OnMouseUp()
    {
        pressed = false;
    }

    private void OnMouseUpAsButton()
    {
        if (Popups.IsOpen || !Playable || SceneTransition.Busy) return;

        AudioManager.Play("click");

        GameProgress.SelectedLevel = GameProgress.Unlocked;
        SceneTransition.Load("MainGameLevel");
    }
}
