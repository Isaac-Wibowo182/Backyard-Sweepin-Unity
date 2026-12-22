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
    private float glide; // its speed right now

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

        // Leave room above the map for the top bar.
        cam.orthographicSize = (top - bottom) / (2f * (1f - TopSpace));
        transform.position = new Vector3(left, bottom + cam.orthographicSize, -10f);
        target = Limit(left);
        SetX(target);

        // Come back to the level that was played last, and let the curtain open there too.
        foreach (LevelNode node in FindObjectsByType<LevelNode>())
        {
            if (node.level != GameProgress.SelectedLevel) continue;

            target = Limit(node.transform.position.x);
            SetX(target);
            SceneTransition.OpenOn = cam.WorldToScreenPoint(node.transform.position);
        }
    }

    private void Update()
    {
        float move = Input.GetAxisRaw("Horizontal") * keySpeed * Time.deltaTime;
        move -= Input.mouseScrollDelta.y * wheelStep;
        target = Limit(target + move);

        // Glides to its target, so one click of the mouse wheel is not a jump.
        SetX(Mathf.SmoothDamp(transform.position.x, target, ref glide, 0.08f));
    }

    private float Limit(float x)
    {
        float half = cam.orthographicSize * cam.aspect;
        return Mathf.Clamp(x, left + half, Mathf.Max(left + half, right - half));
    }

    private void SetX(float x)
    {
        Vector3 position = transform.position;
        position.x = x;
        transform.position = position;
    }
}