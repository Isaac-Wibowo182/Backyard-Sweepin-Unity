using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Board : MonoBehaviour
{
    public Tilemap tilemap { get; private set; }

    public Tile tileUnknown;
    public Tile tileEmpty;
    public Tile tileMine;
    public Tile tileExploded;
    public Tile tileFlag;
    public Tile tileNum1;
    public Tile tileNum2;
    public Tile tileNum3;
    public Tile tileNum4;
    public Tile tileNum5;
    public Tile tileNum6;
    public Tile tileNum7;
    public Tile tileNum8;

    [Header("For the animation")]
    public Sprite flagSprite; // the flag on its own, without the grass under it

    private Tile flag; // the same flag as a tile
    private Tile blueFlag; // a mine that is known for sure
    private Tile[,] shown; // what every cell shows now
    private BoardMotion motion;
    private Tile seenMine; // see-through grass
    private Tile seenSafe;
    private Tile question; // a hidden number
    private Tile crater;
    private Tile[] bigMine;
    private Tile[] bigExploded;
    private Tile aim;
    private Tilemap aimLayer;
    private string aimed = ""; // the tiles that are marked now

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        motion = BoardMotion.Above(tilemap);
        flag = MakeTile(flagSprite);
        blueFlag = MakeTile(GameArt.Icon("BlueFlagTile"));
        seenMine = MakeTile(GameArt.Icon("seen_mine"));
        seenSafe = MakeTile(GameArt.Icon("seen_safe"));
        question = MakeTile(GameArt.Icon("hidden"));
        crater = MakeTile(GameArt.Icon("crater"));
        bigMine = MakeParts("big");
        bigExploded = MakeParts("bigx");
        aim = MakeTile(GameArt.Icon("aim"));
        aimLayer = MakeLayer("Reach", 3);
    }

    private static Tile MakeTile(Sprite sprite)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        return tile;
    }

    // The nine tiles of a giant mine.
    private static Tile[] MakeParts(string icon)
    {
        Tile[] parts = new Tile[9];
        for (int i = 0; i < parts.Length; i++) parts[i] = MakeTile(GameArt.Icon(icon + (i + 1)));
        return parts;
    }

    // Another tilemap in the same grid.
    private Tilemap MakeLayer(string layerName, int order)
    {
        GameObject layer = new GameObject(layerName);
        layer.transform.SetParent(transform.parent, false);

        Tilemap map = layer.AddComponent<Tilemap>();
        map.tileAnchor = tilemap.tileAnchor;

        TilemapRenderer look = layer.AddComponent<TilemapRenderer>();
        look.sharedMaterial = GetComponent<TilemapRenderer>().sharedMaterial;
        look.sortingLayerID = GetComponent<TilemapRenderer>().sortingLayerID;
        look.sortingOrder = order;
        return map;
    }

    // Marks the tiles an item will reach. No tiles, or null, takes the marks away.
    public void ShowAim(List<Vector2Int> cells)
    {
        string now = cells == null ? "" : string.Join(" ", cells);
        if (now == aimed) return;

        aimed = now;
        aimLayer.ClearAllTiles();
        if (cells == null) return;

        foreach (Vector2Int c in cells) aimLayer.SetTile(new Vector3Int(c.x, c.y, 0), aim);
    }

    // Shows the board. With a cell, everything that changed ripples out from there.
    // Without one, it all changes at once.
    public void Draw(Cell[,] state, Vector3Int? from = null)
    {
        int width = state.GetLength(0);
        int height = state.GetLength(1);
        bool animate = from != null && !GameFeel.ReducedMotion;

        if (!animate) motion.FinishAll();

        if (shown == null || shown.GetLength(0) != width || shown.GetLength(1) != height)
        {
            // The next level has a different size.
            motion.FinishAll();
            tilemap.ClearAllTiles();
            shown = new Tile[width, height];
        }

        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height;y++)
            {
                Cell cell = state[x, y];
                Tile before = shown[x, y];
                Tile after = GetTile(cell);

                if (after == before) continue;
                shown[x, y] = after;

                if (animate && before != null && !cell.exploded)
                {
                    Animate(cell, before, after, Vector3Int.Distance(cell.position, from.Value));
                }
                else
                {
                    motion.Finish(cell.position);
                    tilemap.SetTile(cell.position, after);
                }
            }
        }
    }

    // Picks the movement that fits the change.
    private void Animate(Cell cell, Tile before, Tile after, float distance)
    {
        Vector3Int place = cell.position;

        if (after == tileFlag)
        {
            motion.Plant(place, flag, after, distance);
        }
        else if (after == blueFlag)
        {
            motion.Grow(place, after, distance);
        }
        else if (after == tileUnknown && before != tileFlag)
        {
            motion.Grow(place, after, distance);
        }
        else if (before == tileFlag && !cell.revealed)
        {
            motion.Pull(place, flag);
            tilemap.SetTile(place, after);
        }
        else if (after == seenMine || after == seenSafe)
        {
            motion.Grow(place, after, distance);
        }
        else
        {
            if (cell.type == Cell.Type.Mine) motion.Uncover(place, before, distance);
            else motion.Dig(place, before, distance);
            tilemap.SetTile(place, after);
        }
    }

    // Shows one tile right away.
    public void Put(Cell cell)
    {
        Tile tile = GetTile(cell);
        shown[cell.position.x, cell.position.y] = tile;
        motion.Finish(cell.position);
        tilemap.SetTile(cell.position, tile);
    }

    // A click on a flag does nothing, and the flag says so.
    public void Refuse(Vector3Int cell)
    {
        if (GameFeel.ReducedMotion) return;

        motion.Refuse(cell, flag, tileFlag);
        tilemap.SetTile(cell, tileUnknown);
    }

    private Tile GetTile(Cell cell)
    {
        if(cell.revealed) {
          return GetRevealedTile(cell);
        } else if(cell.blueFlag) {
          return blueFlag;
        } else if(cell.flaged) {
          return tileFlag;
        } else if(cell.seen) {
          return cell.type == Cell.Type.Mine ? seenMine : seenSafe;
        } else {
          return tileUnknown;
        }
    }

    private Tile GetRevealedTile(Cell cell)
    {
        switch (cell.type)
        {
            case Cell.Type.Empty: return tileEmpty;
            case Cell.Type.Mine: return GetMineTile(cell);
            case Cell.Type.Number: return cell.hidden ? question : GetNumberTile(cell);
            default: return null;
        }
    }

    private Tile GetMineTile(Cell cell)
    {
        if (cell.crater) return crater;
        if (cell.bigPart > 0) return (cell.exploded ? bigExploded : bigMine)[cell.bigPart - 1];
        return cell.exploded ? tileExploded : tileMine;
    }

    private Tile GetNumberTile(Cell cell)
    {
        switch (cell.number)
        {
            case 1: return tileNum1;
            case 2: return tileNum2;
            case 3: return tileNum3;
            case 4: return tileNum4;
            case 5: return tileNum5;
            case 6: return tileNum6;
            case 7: return tileNum7;
            case 8: return tileNum8;
            default: return null;
        }
    }
}
