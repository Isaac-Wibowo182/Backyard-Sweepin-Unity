using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

// On the Main Camera of MainMapLevel. Starts at the left edge and scrolls left/right.
[RequireComponent(typeof(Camera))]
public class MapCamera : MonoBehaviour
{
    public float keySpeed = 12f;
    public float wheelStep = 2f;

    private const float TopSpace = 0.15f; // share of the screen behind the top bar

    private Camera cam;
    private float left = float.MaxValue;
    private float right = float.MinValue;
    private float target; // where the camera is going
    private float x; // where it is
    private float glide; // its speed right now
    private float ground; // the lower edge of the map
    private float height;
    private int fittedHeight; // of the screen
    private float smooth = 0.08f; // seconds to get there

    private void Awake()
    {
        MapStreets.Build(); // before the map is measured
    }

    private void Start()
    {
        cam = GetComponent<Camera>();
        float bottom = float.MaxValue;
        float top = float.MinValue;

        // Measure the painted map, so any map size works.
        foreach (Tilemap map in FindObjectsByType<Tilemap>())
        {
            if (map.GetUsedTilesCount() == 0) continue;

            map.CompressBounds();
            Vector3 min = map.transform.TransformPoint(map.localBounds.min);
            Vector3 max = map.transform.TransformPoint(map.localBounds.max);

            left = Mathf.Min(left, min.x);
            right = Mathf.Max(right, max.x);
            bottom = Mathf.Min(bottom, min.y);
            top = Mathf.Max(top, max.y);
        }

        height = top - bottom;
        ground = bottom;
        Fit();

        // Come back to the level that was played last.
        int seen = GameProgress.SeenOnMap < 0 ? GameProgress.Completed : GameProgress.SeenOnMap;
        bool isNew = GameProgress.Completed > seen;
        LevelNode next = FindNode(GameProgress.Unlocked);
        LevelNode last = isNew ? FindNode(GameProgress.Completed) : next;

        SetX(target = Limit(last.transform.position.x));
        MapWalker.Create(last, next, 1.1f); // after the markers turned over

        if (isNew) StartCoroutine(Follow(next));
    }

    // One marker stands for everything after the last level.
    private static LevelNode FindNode(int level)
    {
        level = Mathf.Min(level, Levels.Last + 1);

        foreach (LevelNode node in FindObjectsByType<LevelNode>())
        {
            if (node.level == level) return node;
        }

        return null;
    }

    // Goes along when Dugg hops to the next level.
    private IEnumerator Follow(LevelNode next)
    {
        yield return GameFeel.Wait(1.1f);

        smooth = GameFeel.ReducedMotion ? 0f : 0.35f;
        target = Limit(next.transform.position.x);
    }

    // Leaves room above the map for the top bar.
    private void Fit()
    {
        fittedHeight = Screen.height;
        cam.orthographicSize = PixelGrid.Size(height / (2f * (1f - TopSpace)));
        SetX(target = Limit(target));
    }

    private void Update()
    {
        if (Screen.height != fittedHeight) Fit();

        float move = Input.GetAxisRaw("Horizontal") * keySpeed * Time.deltaTime;
        move -= Input.mouseScrollDelta.y * wheelStep;
        if (move != 0f) smooth = 0.08f; // the player takes over
        target = Limit(target + move);

        // Glides to its target, so one click of the mouse wheel is not a jump.
        SetX(Mathf.SmoothDamp(x, target, ref glide, smooth));
    }

    private float Limit(float x)
    {
        float half = cam.orthographicSize * cam.aspect;
        return Mathf.Clamp(x, left + half, Mathf.Max(left + half, right - half));
    }

    private void SetX(float value)
    {
        x = value;
        transform.position = PixelGrid.Snap(new Vector3(x, ground + cam.orthographicSize, -10f), cam.orthographicSize);
    }
}
