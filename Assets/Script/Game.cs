using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class Game : MonoBehaviour
{
    public Board board;
    public Tilemap background; // drag Grid > Tilemap here

    // Share of the screen height kept free for the HUD.
    private const float TopSpace = 0.15f;
    private const float BottomSpace = 0.12f;

    public int MinesLeft { get; private set; }
    public bool Lost => gameover && !won;

    private int levelDug;
    private float levelTime;
    private int endDug;
    private float endTime;
    private int endLevel;
    private int endCleared;

    private float fittedAspect;

    private int width;
    private int height;
    private int mineCount;
    private Cell[,] state;
    private bool minesPlaced;
    private bool gameover;
    private bool won;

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

    private void NewGame()
    {
        GameProgress.Level level = GameProgress.Levels[GameProgress.SelectedLevel - 1];
        width = level.width;
        height = level.height;
        mineCount = level.mines;

        state = new Cell[width, height];
        minesPlaced = false;
        gameover = false;
        won = false;
        levelDug = 0;
        levelTime = 0f;

        GenerateCells();
        MinesLeft = mineCount;

        // Center the board on (0, 0), where the background is painted.
        transform.position = new Vector3(-(width / 2), -(height / 2), 0f);
        FitCamera();

        board.tilemap.ClearAllTiles(); // the next level has a different size
        board.Draw(state);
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
        cam.transform.position = new Vector3(center.x, center.y + (TopSpace - BottomSpace) * size, -10f);

        fittedAspect = cam.aspect;
        FillBackground(cam);
    }

    // Repeats the grass tile so no empty color shows around large boards.
    private void FillBackground(Camera cam)
    {
        if (background == null) return;

        TileBase grass = background.GetTile(Vector3Int.zero);
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 c = cam.transform.position;

        for (int x = Mathf.FloorToInt(c.x - halfWidth); x < c.x + halfWidth; x++)
        {
            for (int y = Mathf.FloorToInt(c.y - halfHeight); y < c.y + halfHeight; y++)
            {
                background.SetTile(new Vector3Int(x, y, 0), grass);
            }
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
            levelTime += Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            SceneManager.LoadScene("MainMapLevel");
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

        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed) return;

        state[p.x, p.y].flaged = !state[p.x, p.y].flaged;
        MinesLeft += state[p.x, p.y].flaged ? -1 : 1;
        AudioManager.Play(state[p.x, p.y].flaged ? "flag" : "unflag");
        board.Draw(state);
    }

    private void Reveal()
    {
        Vector3Int p = MouseCell();

        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed || state[p.x, p.y].flaged) return;

        if (!minesPlaced)
        {
            GenerateMines(p.x, p.y);
            GenerateNumbers();
        }

        if (state[p.x, p.y].type == Cell.Type.Mine)
        {
            Explode(p.x, p.y);
            EndLevel();
        }
        else
        {
            int dug = Flood(p.x, p.y);
            levelDug += dug;
            GameProgress.AddDug(dug);
            CheckWinCondition();

            if (won) EndLevel();
            else AudioManager.Play(dug > 1 ? "sweep" : "dig");
        }

        board.Draw(state);
        GameProgress.Save();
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
        gameover = true;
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
    }

    private void CheckWinCondition()
    {
        foreach (Cell cell in state)
        {
            if (cell.type != Cell.Type.Mine && !cell.revealed) return;
        }

        gameover = true;
        won = true;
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

    // Stores the numbers for the card. A loss wipes the run straight away.
    private void EndLevel()
    {
        endDug = GameProgress.TotalDug;
        endTime = GameProgress.TotalTime;
        endLevel = GameProgress.SelectedLevel;
        endCleared = GameProgress.Completed;

        if (!won) GameProgress.ResetRun();

        AudioManager.Play(won ? "win" : "boom");
        Invoke(nameof(ShowResult), 1f); // short pause to see the board
    }

    private void ShowResult()
    {
        Popups popups = FindObjectOfType<Popups>();
        if (popups == null) return;

        System.Action toMap = () => SceneManager.LoadScene("MainMapLevel");
        System.Action toMenu = () => SceneManager.LoadScene("MainMenu");
        System.Action newRun = Popups.StartNewRun;

        if (!won)
        {
            popups.ShowResult("GAME OVER", Popups.Red, new[]
            {
                ("Total dug", endDug.ToString(), Popups.Blue),
                ("Total time", Clock(endTime), Popups.Orange),
                ("Level reached", endLevel.ToString(), Popups.Orange),
                ("Levels cleared", endCleared.ToString(), Popups.Green),
            }, board.tileMine.sprite, new[]
            {
                ("New Run", Popups.Red, newRun),
                ("Main Menu", Popups.Red, toMenu),
            });
            return;
        }

        bool hasNext = endLevel < GameProgress.Levels.Length;
        System.Action next = () =>
        {
            GameProgress.SelectedLevel = endLevel + 1;
            SceneManager.LoadScene("MainGameLevel");
        };

        popups.ShowResult(hasNext ? "YOU WIN!" : "RUN COMPLETE!", Popups.Orange, new[]
        {
            ("Level", endLevel.ToString(), Popups.Orange),
            ("Dug this level", levelDug.ToString(), Popups.Blue),
            ("Total dug", endDug.ToString(), Popups.Blue),
            ("Level time", Clock(levelTime), Popups.Green),
            ("Total time", Clock(endTime), Popups.Green),
        }, null, new[]
        {
            (hasNext ? "Next Level" : "New Run", Popups.Red, hasNext ? next : newRun),
            (hasNext ? "Return to Map" : "Main Menu", Popups.Blue, hasNext ? toMap : toMenu),
        });
    }

    private static string Clock(float time)
    {
        int seconds = (int)time;
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
}