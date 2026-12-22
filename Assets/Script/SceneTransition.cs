using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// A round curtain with a blocky edge. It closes on the thing that was clicked and opens on the
// next screen. Needs no setup: call SceneTransition.Load("SceneName") from anywhere.
public class SceneTransition : PixelGraphic
{
    // Leaving is quicker than arriving, so a click never feels slow.
    private const float CloseSeconds = 0.26f;
    private const float OpenSeconds = 0.36f;
    private const float Rows = 90f; // blocks from the bottom to the top of the screen

    private static SceneTransition curtain;

    private Vector2 center; // of the hole, in screen pixels
    private float openness = 1f; // 0 covers everything, 1 covers nothing
    private bool covering;

    // The next screen can set this in Start to open on something. Otherwise it opens in the middle.
    public static Vector2? OpenOn { get; set; }

    // True from the click until the next screen is there.
    public static bool Busy => curtain != null && curtain.covering;

    public static void Load(string scene, Vector2? closeOn = null)
    {
        Cover(() => SceneManager.LoadScene(scene), closeOn);
    }

    // Covers the screen, makes the change while nobody can see it, and opens again.
    public static void Cover(Action change, Vector2? closeOn = null)
    {
        if (Busy) return; // already on the way
        if (curtain == null) curtain = Hang();

        curtain.StopAllCoroutines();
        curtain.StartCoroutine(curtain.Run(change, closeOn ?? SelectedButton()));
    }

    // One curtain in front of everything that stays when scenes change.
    private static SceneTransition Hang()
    {
        GameObject front = new GameObject("Scene Transition", typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(front);

        Canvas canvas = front.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        SceneTransition made = Create<SceneTransition>(front.transform);
        made.color = new Color32(63, 38, 49, 255); // the dark outline color of the game
        return made;
    }

    private IEnumerator Run(Action change, Vector2 closeOn)
    {
        covering = true;
        raycastTarget = true; // no more clicks on the old screen
        center = closeOn;
        OpenOn = null;

        float start = openness;
        yield return GameFeel.Play(CloseSeconds, t => Show(Mathf.Lerp(start, 0f, GameFeel.EaseOutSoft(t))));

        change();
        yield return null; // a loaded scene is there in the next frame

        covering = false;
        raycastTarget = false; // the new screen can be used while the curtain still opens
        center = OpenOn ?? new Vector2(Screen.width, Screen.height) / 2f;
        yield return GameFeel.Play(OpenSeconds, t => Show(GameFeel.EaseOutSoft(t)));
    }

    private void Show(float value)
    {
        openness = value;
        canvasRenderer.SetAlpha(GameFeel.ReducedMotion ? 1f - openness : 1f); // only fades then
        SetVerticesDirty();
    }

    // Middle of the button that was just used, with the mouse or with Enter.
    private static Vector2 SelectedButton()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        RectTransform button = selected != null ? selected.transform as RectTransform : null;

        if (button == null) return new Vector2(Screen.width, Screen.height) / 2f;
        return button.TransformPoint(button.rect.center);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (openness >= 1f) return;

        Rect screen = rectTransform.rect;
        Vector2 hole = center + screen.min;
        float block = screen.height / Rows;

        // Fully open means that the hole reaches the corner that is furthest away.
        float reachX = Mathf.Max(hole.x - screen.xMin, screen.xMax - hole.x);
        float reachY = Mathf.Max(hole.y - screen.yMin, screen.yMax - hole.y);
        float radius = GameFeel.ReducedMotion ? 0f : new Vector2(reachX, reachY).magnitude * openness;

        for (float y = screen.yMin; y < screen.yMax; y += block)
        {
            float fromCenter = y + block / 2f - hole.y;
            float square = radius * radius - fromCenter * fromCenter;

            // Half the width of the hole in this row, in whole blocks.
            float half = square > 0f ? Mathf.Round(Mathf.Sqrt(square) / block) * block : 0f;

            if (hole.x - half > screen.xMin) AddBlock(mesh, Rect.MinMaxRect(screen.xMin, y, hole.x - half, y + block), color);
            if (hole.x + half < screen.xMax) AddBlock(mesh, Rect.MinMaxRect(hole.x + half, y, screen.xMax, y + block), color);
        }
    }
}
