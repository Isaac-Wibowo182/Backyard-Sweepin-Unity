using UnityEngine;
using UnityEngine.Tilemaps;

// The painted map is one street with 8 markers. This adds more of the same street, until there is
// a place for every level. Every second one is mirrored, so the road goes on without a gap.
// To change the map, paint the first street in the scene. The others follow by themselves.
public static class MapStreets
{
    private const int Streets = 3;
    private const int Markers = 8; // in one street

    public static void Build()
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>();
        LevelNode[] nodes = Object.FindObjectsByType<LevelNode>();
        int left = int.MaxValue;
        int right = int.MinValue;

        foreach (Tilemap map in maps)
        {
            map.CompressBounds();
            left = Mathf.Min(left, map.cellBounds.xMin);
            right = Mathf.Max(right, map.cellBounds.xMax);
        }

        int width = right - left;

        for (int street = 1; street < Streets; street++)
        {
            bool mirrored = street % 2 == 1;
            foreach (Tilemap map in maps) Repeat(map, left, width, street, mirrored);

            foreach (LevelNode node in nodes)
            {
                // A mirrored street is walked from its last marker to its first.
                int level = street * Markers + (mirrored ? Markers + 1 - node.level : node.level);
                if (level > Levels.Last + 1) continue; // one marker for everything after the last level

                Vector3 place = node.transform.position;
                place.x = mirrored ? 2f * left + (street + 1) * width - place.x : place.x + street * width;

                LevelNode copy = Object.Instantiate(node, place, Quaternion.identity);
                copy.level = level;
                copy.name = "Level" + level;
                copy.PickPictures();
            }
        }

        foreach (LevelNode node in nodes) node.PickPictures();
    }

    private static void Repeat(Tilemap map, int left, int width, int street, bool mirrored)
    {
        foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            if (cell.x >= left + width) continue; // a street that was just added

            TileBase tile = map.GetTile(cell);
            if (tile == null) continue;

            int across = cell.x - left;
            Vector3Int copy = new Vector3Int(left + street * width + (mirrored ? width - 1 - across : across), cell.y, cell.z);
            map.SetTile(copy, tile);

            if (!mirrored) continue;
            map.SetTileFlags(copy, TileFlags.None);
            map.SetTransformMatrix(copy, Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)));
        }
    }
}
