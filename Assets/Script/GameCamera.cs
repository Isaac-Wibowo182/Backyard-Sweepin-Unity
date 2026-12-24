using UnityEngine;

// The part of Game for looking around: zoom with the mouse wheel or two fingers,
// and move with WASD, the arrow keys or one finger.
public partial class Game
{
    private const float MaxZoom = 3f;
    private const float KeySpeed = 1.2f; // screens per second

    private float fittedSize; // the camera size that shows the whole board
    private Vector3 fittedPlace;
    private float zoom = 1f; // 1 shows the whole board
    private float zoomWish = 1f; // what the player asked for
    private float zoomTarget = 1f; // the next one where tiles are whole pixels
    private Vector2 zoomPoint; // stays in place on the screen while the size changes

    private void ResetZoom()
    {
        zoom = zoomTarget = zoomWish = 1f;
    }

    private void MoveCamera()
    {
        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f && !PointerOnUI) ZoomBy(Mathf.Pow(1.2f, wheel), Input.mousePosition);

        if (zoom != zoomTarget)
        {
            Camera cam = Camera.main;
            Vector3 before = cam.ScreenToWorldPoint(zoomPoint);
            zoom = GameFeel.ReducedMotion ? zoomTarget : GameFeel.Follow(zoom, zoomTarget, 18f);
            cam.orthographicSize = fittedSize / zoom;
            LookFrom(cameraPlace + before - cam.ScreenToWorldPoint(zoomPoint));
        }

        Vector2 keys = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (zoom > 1f && keys != Vector2.zero)
        {
            float step = KeySpeed * 2f * fittedSize / zoom * Time.unscaledDeltaTime;
            LookFrom(cameraPlace + (Vector3)keys * step);
        }
    }

    private void ZoomBy(float factor, Vector2 screenPoint)
    {
        zoomWish = Mathf.Clamp(zoomWish * factor, 1f, MaxZoom);
        zoomTarget = fittedSize / PixelGrid.Size(fittedSize / zoomWish);
        zoomPoint = screenPoint;
    }

    // Moves the camera, but never further than the whole board can be seen at first.
    private void LookFrom(Vector3 place)
    {
        Camera cam = Camera.main;
        float roomY = fittedSize - cam.orthographicSize;
        float roomX = roomY * cam.aspect;

        place.x = Mathf.Clamp(place.x, fittedPlace.x - roomX, fittedPlace.x + roomX);
        place.y = Mathf.Clamp(place.y, fittedPlace.y - roomY, fittedPlace.y + roomY);
        place.z = fittedPlace.z;
        cameraPlace = place;
        cam.transform.position = PixelGrid.Snap(place, cam.orthographicSize);
    }
}
