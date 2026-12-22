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
        SetX(left);
    }

    private void Update()
    {
        float move = Input.GetAxisRaw("Horizontal") * keySpeed * Time.deltaTime;
        move -= Input.mouseScrollDelta.y * wheelStep;
        SetX(transform.position.x + move);
    }

    private void SetX(float x)
    {
        float half = cam.orthographicSize * cam.aspect;
        Vector3 position = transform.position;
        position.x = Mathf.Clamp(x, left + half, Mathf.Max(left + half, right - half));
        transform.position = position;
    }
}