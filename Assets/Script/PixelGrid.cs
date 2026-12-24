using UnityEngine;

// Keeps the tiles on whole screen pixels. Otherwise thin lines show up between them.
public static class PixelGrid
{
    // The same camera size or a little more, so that a tile is a whole number of pixels wide.
    public static float Size(float size)
    {
        float tile = Mathf.Max(1f, Mathf.Floor(Screen.height / (2f * size) + 0.001f));
        return Screen.height / (2f * tile);
    }

    // The nearest place for the camera where the edges of the tiles lie between two pixels.
    public static Vector3 Snap(Vector3 place, float size)
    {
        float tile = Screen.height / (2f * size);
        place.x = Snap(place.x, tile, Screen.width / 2f);
        place.y = Snap(place.y, tile, Screen.height / 2f);
        return place;
    }

    private static float Snap(float place, float tile, float middle)
    {
        return (Mathf.Round(place * tile - middle) + middle) / tile;
    }
}
