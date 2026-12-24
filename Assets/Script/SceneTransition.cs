using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Two wooden barn doors. They close in front of the old screen and open on the next one.
// Needs no setup: call SceneTransition.Load("SceneName") from anywhere.
public class SceneTransition : PixelGraphic
{
    // Leaving is quicker than arriving, so a click never feels slow.
    private const float CloseSeconds = 0.28f;
    private const float OpenSeconds = 0.42f;
    private const float Pixel = 4f; // one art pixel
    private const float Plank = 24f * Pixel; // width of one plank

    private static readonly Color32 Line = new Color32(63, 38, 49, 255);
    private static readonly Color32 Wood = new Color32(143, 83, 60, 255);
    private static readonly Color32 WoodLight = new Color32(166, 98, 70, 255);
    private static readonly Color32 WoodDark = new Color32(115, 64, 50, 255);
    private static readonly Color32 Beam = new Color32(201, 123, 74, 255);
    private static readonly Color32 BeamLight = new Color32(234, 165, 108, 255);
    private static readonly Color32 BeamDark = new Color32(143, 83, 60, 255);
    private static readonly Color32 Gold = new Color32(255, 205, 92, 255);
    private static readonly Color32 GoldDark = new Color32(224, 143, 46, 255);

    private static SceneTransition doors;

    private float openness = 1f; // 0 covers everything, 1 covers nothing
    private bool covering;

    // True from the click until the next screen is there.
    public static bool Busy => doors != null && doors.covering;

    public static void Load(string scene)
    {
        Cover(() => SceneManager.LoadScene(scene));
    }

    // Covers the screen, makes the change while nobody can see it, and opens again.
    public static void Cover(Action change)
    {
        if (Busy) return; // already on the way
        if (doors == null) doors = Hang();

        doors.StopAllCoroutines();
        doors.StartCoroutine(doors.Run(change));
    }

    // One pair of doors in front of everything. It stays when scenes change.
    private static SceneTransition Hang()
    {
        GameObject front = new GameObject("Scene Transition", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(front);

        Canvas canvas = front.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        // As large as the rest of the UI, so the pixels match.
        CanvasScaler scaler = front.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        return Create<SceneTransition>(front.transform);
    }

    private IEnumerator Run(Action change)
    {
        covering = true;
        raycastTarget = true; // no more clicks on the old screen

        float start = openness;
        yield return GameFeel.Play(CloseSeconds, t => Show(Mathf.Lerp(start, 0f, GameFeel.EaseOutSoft(t))));
        AudioManager.Play("door", 0.6f);

        change();
        yield return null; // a loaded scene is there in the next frame

        covering = false;
        raycastTarget = false; // the new screen can be used while the doors still open
        yield return GameFeel.Play(OpenSeconds, t => Show(GameFeel.EaseInOutSoft(t)));
    }

    private void Show(float value)
    {
        openness = value;
        canvasRenderer.SetAlpha(GameFeel.ReducedMotion ? 1f - openness : 1f); // only fades then
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (openness >= 1f) return;

        Rect screen = rectTransform.rect;
        float slide = GameFeel.ReducedMotion ? 0f : Mathf.Round(screen.width / 2f * openness / Pixel) * Pixel;

        AddDoor(mesh, screen, screen.center.x - slide, -1f);
        AddDoor(mesh, screen, screen.center.x + slide, 1f);
    }

    // One door, from the edge where both meet to the side of the screen. The side is -1 on the left.
    private void AddDoor(VertexHelper mesh, Rect screen, float edge, float side)
    {
        float width = screen.width / 2f + Plank;
        float bottom = screen.yMin;
        float top = screen.yMax;

        Block(mesh, screen, edge, side, 0f, width, bottom, top, Wood);

        for (float x = 0f; x < width; x += Plank)
        {
            Block(mesh, screen, edge, side, x + Pixel, 3f * Pixel, bottom, top, WoodLight);
            Block(mesh, screen, edge, side, x + Plank - 3f * Pixel, 2f * Pixel, bottom, top, WoodDark);
            Block(mesh, screen, edge, side, x + Plank - Pixel, Pixel, bottom, top, Line);
        }

        // Three beams with nails hold the planks together.
        for (int i = 0; i < 3; i++)
        {
            float middle = Mathf.Round(Mathf.Lerp(bottom, top, 0.16f + 0.34f * i) / Pixel) * Pixel;
            Block(mesh, screen, edge, side, 0f, width, middle - 12f * Pixel, middle + 12f * Pixel, Line);
            Block(mesh, screen, edge, side, 0f, width, middle - 11f * Pixel, middle + 11f * Pixel, Beam);
            Block(mesh, screen, edge, side, 0f, width, middle + 8f * Pixel, middle + 11f * Pixel, BeamLight);
            Block(mesh, screen, edge, side, 0f, width, middle - 11f * Pixel, middle - 7f * Pixel, BeamDark);

            for (float x = Plank / 2f; x < width; x += Plank)
            {
                Block(mesh, screen, edge, side, x - 2f * Pixel, 3f * Pixel, middle - Pixel, middle + 2f * Pixel, Line);
            }
        }

        // The edge where the doors meet, and a handle.
        Block(mesh, screen, edge, side, 0f, 2f * Pixel, bottom, top, Line);
        float hand = Mathf.Round(Mathf.Lerp(bottom, top, 0.33f) / Pixel) * Pixel;
        Block(mesh, screen, edge, side, 7f * Pixel, 9f * Pixel, hand - 15f * Pixel, hand + 15f * Pixel, Line);
        Block(mesh, screen, edge, side, 8f * Pixel, 7f * Pixel, hand - 14f * Pixel, hand + 14f * Pixel, GoldDark);
        Block(mesh, screen, edge, side, 8f * Pixel, 4f * Pixel, hand - 12f * Pixel, hand + 14f * Pixel, Gold);
    }

    // A block on a door. The distance goes from the edge of the door to its side of the screen.
    private static void Block(VertexHelper mesh, Rect screen, float edge, float side, float distance, float width, float bottom, float top, Color32 color)
    {
        float a = edge + side * distance;
        float b = edge + side * (distance + width);
        float left = Mathf.Max(Mathf.Min(a, b), screen.xMin);
        float right = Mathf.Min(Mathf.Max(a, b), screen.xMax);
        if (left < right) AddBlock(mesh, Rect.MinMaxRect(left, bottom, right, top), color);
    }
}
