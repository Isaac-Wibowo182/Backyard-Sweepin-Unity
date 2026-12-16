using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Game : MonoBehaviour
{
    public Board board;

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
    }

    private void Start()
    {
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

        GenerateCells();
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

    // Zooms out far enough to show the whole board, with room for the text on top.
    private void FitCamera()
    {
        Camera cam = Camera.main;
        float sizeForHeight = height / 2f + 1.5f;
        float sizeForWidth = (width / 2f + 0.5f) / cam.aspect;

        cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
        cam.transform.position = new Vector3(width / 2f, height / 2f, -10f);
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
        if (Input.GetKeyDown(KeyCode.M))
        {
            SceneManager.LoadScene("MainMapLevel");
        }
        else if (Input.GetKeyDown(KeyCode.R))
        {
            NewGame();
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
        }
        else
        {
            Flood(p.x, p.y);
            CheckWinCondition();
        }

        board.Draw(state);
    }

    // Reveals a cell; empty cells also open their neighbors. Uses a stack instead of recursion.
    private void Flood(int startX, int startY)
    {
        Stack<Vector2Int> pending = new Stack<Vector2Int>();
        pending.Push(new Vector2Int(startX, startY));

        while (pending.Count > 0)
        {
            Vector2Int p = pending.Pop();

            if (!IsValid(p.x, p.y)) continue;

            Cell cell = state[p.x, p.y];

            if (cell.revealed || cell.flaged || cell.type == Cell.Type.Mine) continue;

            state[p.x, p.y].revealed = true;

            if (cell.type != Cell.Type.Empty) continue;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    pending.Push(new Vector2Int(p.x + dx, p.y + dy));
                }
            }
        }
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

    // Temporary UI until you build a Canvas.
    private void OnGUI()
    {
        if (state == null) return;

        int flags = 0;
        foreach (Cell cell in state)
        {
            if (cell.flaged) flags++;
        }

        int font = Mathf.Max(14, Screen.height / 30);
        GUI.skin.label.fontSize = font;
        GUI.skin.button.fontSize = font;

        GUI.Label(new Rect(10, 5, Screen.width, font * 2),
            $"Level {GameProgress.SelectedLevel}   Mines left: {mineCount - flags}   [R] Restart  [M] Map");

        if (!gameover) return;

        float w = font * 12;
        float h = font * 2.5f;
        float x = (Screen.width - w) / 2f;
        float y = Screen.height / 2f - h;
        bool hasNext = won && GameProgress.SelectedLevel < GameProgress.Levels.Length;
        string label = won ? (hasNext ? "You win! Next level" : "All levels clear!") : "Boom! Try again";

        if (GUI.Button(new Rect(x, y, w, h), label))
        {
            if (hasNext) GameProgress.SelectedLevel++;

            if (won && !hasNext) SceneManager.LoadScene("MainMapLevel");
            else NewGame();
        }

        if (GUI.Button(new Rect(x, y + h + 10, w, h), "Back to map"))
        {
            SceneManager.LoadScene("MainMapLevel");
        }
    }
}