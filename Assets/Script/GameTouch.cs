using UnityEngine;
using UnityEngine.EventSystems;

// The part of Game for fingers: tap to dig, hold to set a flag, one finger moves
// the board when it is zoomed in, and two fingers zoom.
public partial class Game
{
    private const float HoldSeconds = 0.35f;
    private const float TapInches = 0.12f; // a finger is never completely still

    private Vector2 fingerStart;
    private float fingerTime;
    private bool fingerUsed; // it moved, set a flag, or began on a button
    private float pinch; // distance between two fingers, or 0

    // True when fingers were handled in this frame. The mouse is not looked at then.
    private bool HandleTouch()
    {
        if (Input.touchCount == 0)
        {
            pinch = 0f;
            return false;
        }

        if (Input.touchCount > 1)
        {
            Pinch(Input.GetTouch(0), Input.GetTouch(1));
            return true;
        }

        pinch = 0f;
        Touch finger = Input.GetTouch(0);

        switch (finger.phase)
        {
            case TouchPhase.Began:
                fingerStart = finger.position;
                fingerTime = 0f;
                fingerUsed = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(finger.fingerId);
                break;

            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                fingerTime += Time.unscaledDeltaTime;
                if (!fingerUsed) Drag(finger);
                if (!fingerUsed && fingerTime >= HoldSeconds && ItemBar.InHand == null) Hold(finger);
                else if (fingerUsed && zoom > 1f && ItemBar.InHand == null) LookFrom(cameraPlace - ToWorld(finger.deltaPosition));
                break;

            case TouchPhase.Ended:
                if (!fingerUsed) Tap(finger.position);
                break;
        }

        return true;
    }

    // With an item in the hand, a finger can slide to the right tile first.
    private void Drag(Touch finger)
    {
        if (ItemBar.InHand != null) return;

        float inches = Vector2.Distance(finger.position, fingerStart) / Mathf.Max(Screen.dpi, 96f);
        if (inches > TapInches) fingerUsed = true;
    }

    private void Hold(Touch finger)
    {
        fingerUsed = true;
        Flag(CellAt(finger.position));
    }

    private void Tap(Vector2 place)
    {
        Item hand = ItemBar.InHand;
        if (hand != null) UseInHand(hand, CellAt(place));
        else Reveal(CellAt(place));
    }

    private void Pinch(Touch one, Touch two)
    {
        fingerUsed = true; // lifting one of them is not a tap

        float distance = Vector2.Distance(one.position, two.position);
        Vector2 middle = (one.position + two.position) / 2f;

        if (pinch > 0f && distance > 0f)
        {
            ZoomBy(distance / pinch, middle);
            LookFrom(cameraPlace - ToWorld((one.deltaPosition + two.deltaPosition) / 2f));
        }

        pinch = distance;
    }

    private static Vector3 ToWorld(Vector2 pixels)
    {
        return (Vector3)pixels * (2f * Camera.main.orthographicSize / Screen.height);
    }
}
