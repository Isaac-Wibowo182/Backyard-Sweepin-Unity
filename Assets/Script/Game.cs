using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class Game : MonoBehaviour
{
    public Board board;
    public Tilemap background; // drag Grid > Tilemap here

    [Header("Garden around the board")]
    public Tilemap decoration; // drag Grid > Decoration here
    public SpriteRenderer frame;
    public TileBase tuftTile;
    public TileBase flowerTile;
    public TileBase[] propTiles; // bushes, small trees, mushrooms

    [Header("End of level")]
    public EndLevelPopup endPopup;

    // Share of the screen height kept free for the HUD.
    private const float TopSpace = 0.15f;
    private const float BottomSpace = 0.12f;

    public int MinesLeft { get; private set; }
    public bool Lost => gameover && !won;
    public bool ItemsReady => minesPlaced && !gameover; // mines exist after the first dig
    public bool FlagArmed { get; private set; } // Blue Flag chosen, waiting for a tile
    private int flagPrice;

    private float fittedAspect;

    private int width;
    private int height;
    private int mineCount;
    private Cell[,] state;
    private bool minesPlaced;
    private bool gameover;
    private bool won;
    private bool mouseReady; // false until the click that opened this board is over
    private float boardTime;
    private Vector3Int lastDug; // the grass grows back from here
    private Vector3 cameraPlace;

    private void Awake()
    {
        board = GetComponentInChildren<Board>();
        board.GetComponent<TilemapRenderer>().sortingOrder = 1; // above the grass
    }

    private void Start()
    {
        if (background == null)
        {
            GameObject grass = GameObject.Find("Grid/Tilemap");
            if (grass != null) background = grass.GetComponent<Tilemap>();
        }

        NewGame();
    }

    // With a cell, the grass grows back from there. Without one, the new board is there at once.
    private void NewGame(Vector3Int? growFrom = null)
    {
        StopAllCoroutines(); // the camera may still shake
        GameProgress.Level level = GameProgress.Levels[GameProgress.SelectedLevel - 1];
        width = level.width;
        height = level.height;
        mineCount = level.mines;

        state = new Cell[width, height];
        minesPlaced = false;
        FlagArmed = false;
        gameover = false;
        won = false;
        mouseReady = false;
        boardTime = Time.realtimeSinceStartup;
        if (endPopup != null) endPopup.Hide(growFrom != null);

        GenerateCells();
        MinesLeft = mineCount;

        // Center the board on (0, 0), where the background is painted.
        transform.position = new Vector3(-(width / 2), -(height / 2), 0f);
        FitCamera();

        board.Draw(state, growFrom);
    }

    private void GenerateCells()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                state[x, y] = new Cell
                {
                    position = new Vector3Int(x, y, 0),
                    type = Cell.Type.Empty
                };
            }
        }
    }

    // Fits the board into the space between the top bar and the mine counter.
    private void FitCamera()
    {
        Camera cam = Camera.main;
        float freeShare = 1f - TopSpace - BottomSpace;
        float sizeForHeight = (height + 0.5f) / (2f * freeShare);
        float sizeForWidth = (width / 2f + 0.5f) / cam.aspect;
        float size = Mathf.Max(sizeForHeight, sizeForWidth);

        Vector3 center = transform.position + new Vector3(width / 2f, height / 2f, 0f);
        cam.orthographicSize = size;
        cameraPlace = new Vector3(center.x, center.y + (TopSpace - BottomSpace) * size, -10f);
        cam.transform.position = cameraPlace;

        fittedAspect = cam.aspect;
        FillBackground(cam);

        if (frame != null)
        {
            frame.transform.position = center;
            frame.size = new Vector2(width + 0.5f, height + 0.5f);
        }
    }

    // Repeats the grass tile so no empty color shows around large boards.
    private void FillBackground(Camera cam)
    {
        if (background == null) return;

        TileBase grass = background.GetTile(Vector3Int.zero);
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 c = cam.transform.position;
        float left = transform.position.x - 1f;
        float right = transform.position.x + width + 1f;

        if (decoration != null) decoration.ClearAllTiles();

        for (int x = Mathf.FloorToInt(c.x - halfWidth); x < c.x + halfWidth; x++)
        {
            for (int y = Mathf.FloorToInt(c.y - halfHeight); y < c.y + halfHeight; y++)
            {
                Vector3Int p = new Vector3Int(x, y, 0);
                int roll = Roll(x, y);
                TileBase tile = grass;

                if (roll >= 97 && flowerTile != null) tile = flowerTile;
                else if (roll >= 78 && tuftTile != null) tile = tuftTile;

                background.SetTile(p, tile);

                // Props only stand beside the board, never on it.
                bool beside = x < left || x >= right;

                if (beside && decoration != null && propTiles.Length > 0 && Roll(x + 500, y) < 9)
                {
                    decoration.SetTile(p, propTiles[Roll(x, y + 500) % propTiles.Length]);
                }
            }
        }
    }

    // Number from 0 to 99 that is always the same for a cell, so the garden never flickers.
    private static int Roll(int x, int y)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0x7fffffff) % 100;
        }
    }

    // Runs on the first reveal, so the first click and its neighbors are always safe.
    private void GenerateMines(int safeX, int safeY)
    {
        List<Vector2Int> free = new List<Vector2Int>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (Mathf.Abs(x - safeX) > 1 || Mathf.Abs(y - safeY) > 1)
                {
                    free.Add(new Vector2Int(x, y));
                }
            }
        }

        for (int i = 0; i < mineCount && free.Count > 0; i++)
        {
            int index = Random.Range(0, free.Count);
            Vector2Int p = free[index];
            free.RemoveAt(index);
            state[p.x, p.y].type = Cell.Type.Mine;
        }

        minesPlaced = true;
    }

    private void GenerateNumbers()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (state[x, y].type == Cell.Type.Mine) continue;

                int count = CountMines(x, y);
                state[x, y].number = count;

                if (count > 0)
                {
                    state[x, y].type = Cell.Type.Number;
                }
            }
        }
    }

    private int CountMines(int cellX, int cellY)
    {
        int count = 0;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                if (GetCell(cellX + dx, cellY + dy).type == Cell.Type.Mine)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private void Update()
    {
        if (Camera.main.aspect != fittedAspect) FitCamera();

        // The stopwatch runs from the first dig until the level ends.
        if (Popups.IsOpen) return; // paused while a menu is up

        if (minesPlaced && !gameover)
        {
            GameProgress.AddTime(Time.deltaTime);
        }

        if (SceneTransition.Busy) return; // on the way to another screen

        // The two shortcuts skip all animation, so they stay as fast as they can be.
        if (Input.GetKeyDown(KeyCode.M))
        {
            SceneManager.LoadScene("MainMapLevel");
        }

        else if (Input.GetKeyDown(KeyCode.R))
        {
            NewGame();
        }
        else if (!mouseReady)
        {
            // The click that pressed a popup button must not also dig on the new board.
            bool pressed = Input.GetMouseButton(0) || Input.GetMouseButtonDown(0);
            mouseReady = !pressed && Time.realtimeSinceStartup - boardTime > 0.25f;
        }

        else if (!gameover && FlagArmed)
        {
            if (Input.GetMouseButtonDown(1)) FlagArmed = false; // cancel, nothing is spent
            else if (Input.GetMouseButtonDown(0)) PlaceBlueFlag();
        }

        else if (!gameover)
        {
            if (Input.GetMouseButtonDown(1))
            {
                Flag();
            }
            else if (Input.GetMouseButtonDown(0))
            {
                Reveal();
            }
        }
    }

    private Vector3Int MouseCell()
    {
        Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        return board.tilemap.WorldToCell(world);
    }

    private void Flag()
    {
        Vector3Int p = MouseCell();

        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed || state[p.x, p.y].blueFlag) return;

        state[p.x, p.y].flaged = !state[p.x, p.y].flaged;
        MinesLeft += state[p.x, p.y].flaged ? -1 : 1;

        AudioManager.Play(state[p.x, p.y].flaged ? "flag" : "unflag");
        board.Draw(state, p);
    }

    private void Reveal()
    {
        Vector3Int p = MouseCell();

        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed) return;

        if (state[p.x, p.y].blueFlag) return; // known mine

        if (state[p.x, p.y].flaged)
        {
            board.Refuse(p);
            return;
        }

        lastDug = p;

        if (!minesPlaced)
        {
            GenerateMines(p.x, p.y);
            GenerateNumbers();
        }

        if (state[p.x, p.y].type == Cell.Type.Mine)
        {
            Explode(p.x, p.y);
        }
        else
        {
            int dug = Flood(p.x, p.y);
            GameProgress.AddDug(dug);
            CheckWinCondition();

            if (!won) AudioManager.Play(dug > 1 ? "sweep" : "dig");
        }

        board.Draw(state, p);
        GameProgress.Save();
    }

    // ---------- Items ----------

    public bool ToggleBlueFlag(int price)
    {
        if (FlagArmed)
        {
            FlagArmed = false;
            return true;
        }

        if (!CanUseItem() || GameProgress.Money < price) return false;

        flagPrice = price;
        FlagArmed = true;
        AudioManager.Play("click");
        return true;
    }

    private bool CanUseItem() => ItemsReady && !SceneTransition.Busy;

    // Money is taken only when the flag lands on a tile that still hides something.
    private void PlaceBlueFlag()
    {
        Vector3Int p = MouseCell();
        if (!IsValid(p.x, p.y)) return;

        bool hidden = false;

        for (int x = p.x - 1; x <= p.x + 1; x++)
        {
            for (int y = p.y - 1; y <= p.y + 1; y++)
            {
                if (IsValid(x, y) && !state[x, y].revealed && !state[x, y].blueFlag) hidden = true;
            }
        }

        if (!hidden || !GameProgress.TrySpend(flagPrice)) return;

        for (int x = p.x - 1; x <= p.x + 1; x++)
        {
            for (int y = p.y - 1; y <= p.y + 1; y++)
            {
                if (!IsValid(x, y) || state[x, y].revealed) continue;

                bool mine = state[x, y].type == Cell.Type.Mine;
                state[x, y].blueFlag = mine;
                state[x, y].flaged = mine; // also removes a wrong red flag
            }
        }

        MinesLeft = mineCount;
        foreach (Cell cell in state)
        {
            if (cell.flaged) MinesLeft--;
        }

        FlagArmed = false;
        AudioManager.Play("flag");
        board.Draw(state, p);
    }

    public bool UseSteelBall(int price)
    {
        if (!CanUseItem()) return false;

        List<Vector3Int> numbers = new List<Vector3Int>();

        foreach (Cell cell in state)
        {
            if (cell.type == Cell.Type.Number && !cell.revealed && !cell.flaged) numbers.Add(cell.position);
        }

        if (numbers.Count == 0 || !GameProgress.TrySpend(price)) return false;

        FlagArmed = false;
        Vector3Int p = numbers[Random.Range(0, numbers.Count)];
        lastDug = p;
        GameProgress.AddDug(Flood(p.x, p.y));
        CheckWinCondition();
        board.Draw(state, p);
        GameProgress.Save();
        return true;
    }

    // Reveals a cell; empty cells also open their neighbors. Uses a stack instead of recursion.
    private int Flood(int startX, int startY)
    {
        int dug = 0;
        Stack<Vector2Int> pending = new Stack<Vector2Int>();
        pending.Push(new Vector2Int(startX, startY));

        while (pending.Count > 0)
        {
            Vector2Int p = pending.Pop();

            if (!IsValid(p.x, p.y)) continue;

            Cell cell = state[p.x, p.y];

            if (cell.revealed || cell.flaged || cell.type == Cell.Type.Mine) continue;

            state[p.x, p.y].revealed = true;
            dug++;

            if (cell.type != Cell.Type.Empty) continue;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    pending.Push(new Vector2Int(p.x + dx, p.y + dy));
                }
            }
        }

        return dug;
    }

    private void Explode(int hitX, int hitY)
    {
        state[hitX, hitY].exploded = true;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (state[x, y].type == Cell.Type.Mine)
                {
                    state[x, y].revealed = true;
                }
            }
        }

        if (!GameFeel.ReducedMotion)
        {
            Vector3 hit = board.tilemap.GetCellCenterWorld(new Vector3Int(hitX, hitY, 0));
            if (endPopup != null) PixelBurst.Explosion(endPopup.transform, Camera.main.WorldToScreenPoint(hit));
            StartCoroutine(GameFeel.Play(0.3f, ShakeCamera));
        }

        GameProgress.ResetRun(); // a mine ends the run: back to level 1
        EndLevel(false);
    }

    // One hard kick that dies out quickly.
    private void ShakeCamera(float t)
    {
        float strength = Camera.main.orthographicSize * 0.035f * (1f - t) * (1f - t);
        Camera.main.transform.position = cameraPlace + new Vector3(Mathf.Sin(t * 25f), Mathf.Cos(t * 20f)) * strength;
    }

    private void CheckWinCondition()
    {
        foreach (Cell cell in state)
        {
            if (cell.type != Cell.Type.Mine && !cell.revealed) return;
        }

        MinesLeft = 0;
        GameProgress.Complete(GameProgress.SelectedLevel);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (state[x, y].type == Cell.Type.Mine)
                {
                    state[x, y].flaged = true;
                }
            }
        }

        EndLevel(true);
    }

    private Cell GetCell(int x, int y)
    {
        return IsValid(x, y) ? state[x, y] : new Cell();
    }

    private bool IsValid(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    private void OnDisable()
    {
        GameProgress.Save(); // keeps the time when leaving the level
    }

    private bool HasNextLevel => won && GameProgress.SelectedLevel < GameProgress.Levels.Length;

    private void EndLevel(bool win)
    {
        gameover = true;
        won = win;
        AudioManager.Play(won ? "win" : "boom");
        if (endPopup != null) endPopup.Show(won, HasNextLevel);
    }

    // Popup button: next level after a win, same level again after a loss.
    public void Continue()
    {
        if (!gameover) return; // a second click while the popup is leaving

        AudioManager.Play("click");

        if (HasNextLevel)
        {
            // Another yard, so the board changes behind the curtain.
            SceneTransition.Cover(() =>
            {
                GameProgress.SelectedLevel++;
                NewGame();
            });
        }
        else
        {
            NewGame(lastDug);
        }

    }

    // Popup button.
    public void OpenMap()
    {
        AudioManager.Play("click");
        SceneTransition.Load("MainMapLevel");
    }

    // In Play mode: right-click the Game component to see the end screens without playing.
    [ContextMenu("Preview win screen")]
    private void PreviewWin() => EndLevel(true);

    [ContextMenu("Preview lose screen")]
    private void PreviewLose() => EndLevel(false);
}