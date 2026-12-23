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
    private Tile blueFlag; // made from Resources/Items/BlueFlagTile
    private Tile[,] shown; // what every cell shows now
    private BoardMotion motion;

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        motion = BoardMotion.Above(tilemap);
        flag = ScriptableObject.CreateInstance<Tile>();
        flag.sprite = flagSprite;

        Texture2D art = Resources.Load<Texture2D>("Items/BlueFlagTile");
        blueFlag = ScriptableObject.CreateInstance<Tile>();
        blueFlag.sprite = art == null ? tileFlag.sprite : Sprite.Create(art,
            new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f), art.width);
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
        else if (after == tileUnknown && before != tileFlag)
        {
            motion.Grow(place, after, distance);
        }
        else if (after == tileUnknown)
        {
            motion.Pull(place, flag);
            tilemap.SetTile(place, after);
        }
        else
        {
            if (cell.type == Cell.Type.Mine) motion.Uncover(place, before, distance);
            else motion.Dig(place, before, distance);
            tilemap.SetTile(place, after);
        }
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
        } else {
          return tileUnknown;
        }
    }

    private Tile GetRevealedTile(Cell cell)
    {
        switch (cell.type)
        {
            case Cell.Type.Empty: return tileEmpty;
            case Cell.Type.Mine: return cell.exploded ? tileExploded : tileMine;
            case Cell.Type.Number: return GetNumberTile(cell);
            default: return null;
        }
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
