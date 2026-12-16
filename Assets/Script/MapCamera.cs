using UnityEngine;

// Put on the Main Camera of MainMapLevel. Scrolls left and right.
[RequireComponent(typeof(Camera))]
public class MapCamera : MonoBehaviour
{
    public float mapWidth = 64f;
    public float keySpeed = 12f;
    public float wheelStep = 2f;

    private Camera cam;

    private void Start()
    {
        cam = GetComponent<Camera>();

        // Start at the newest unlocked level (node x positions from the map design).
        float[] nodeX = { 4.5f, 11.5f, 19.5f, 27.5f, 36.5f, 44.5f, 52.5f, 60.5f };
        SetX(nodeX[GameProgress.Unlocked - 1]);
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
        position.x = Mathf.Clamp(x, half, Mathf.Max(half, mapWidth - half));
        transform.position = position;
    }
}
