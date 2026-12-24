using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Runs one level. Money, items and special flags are in GameItems.
public partial class Game : MonoBehaviour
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

    private Vector2Int fittedScreen;

    private Levels.Level level;
    private int width;
    private int height;
    private int mineCount;
    private Cell[,] state;
    private bool minesPlaced;
    private bool gameover;
    private bool won;
    private bool shopping;
    private bool mouseReady; // false until the click that opened this board is over
    private float boardTime;
    private Vector3Int lastDug; // the grass grows back from here
    private Vector3 cameraPlace;
    private Sign scoreCard; // at the end of a run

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
        level = Levels.Get(GameProgress.SelectedLevel);
        width = level.width;
        height = level.height;
        if (Has("cigarettes")) level.mines += CigaretteMines;
        mineCount = level.mines + level.bigMines * 9;

        state = new Cell[width, height];
        minesPlaced = false;
        gameover = false;
        won = false;
        shopping = false;
        mouseReady = false;
        Combo = 0;
        HUD.Freeze(false);
        Dugg.React(level.boss != null ? Dugg.Mood.Worried : Dugg.Mood.Calm, 3f);
        if (scoreCard != null) scoreCard.Close();
        boardTime = Time.realtimeSinceStartup;
        if (endPopup != null) endPopup.Hide(growFrom != null);

        GenerateCells();
        StartLevelItems();
        CountMinesLeft();
        BossSign.Show(level);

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
        float size = PixelGrid.Size(Mathf.Max(sizeForHeight, sizeForWidth));

        Vector3 center = transform.position + new Vector3(width / 2f, height / 2f, 0f);
        cam.orthographicSize = size;
        cameraPlace = new Vector3(center.x, center.y + (TopSpace - BottomSpace) * size, -10f);
        cam.transform.position = PixelGrid.Snap(cameraPlace, size);
        fittedSize = size;
        fittedPlace = cameraPlace;
        ResetZoom();

        fittedScreen = new Vector2Int(Screen.width, Screen.height);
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

        for (int x = Mathf.FloorToInt(c.x - halfWidth) - 1; x < c.x + halfWidth + 1f; x++)
        {
            for (int y = Mathf.FloorToInt(c.y - halfHeight) - 1; y < c.y + halfHeight + 1f; y++)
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
        PlaceBigMines(safeX, safeY);

        List<Vector2Int> free = new List<Vector2Int>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (state[x, y].type == Cell.Type.Mine) continue;

                if (Mathf.Abs(x - safeX) > 1 || Mathf.Abs(y - safeY) > 1)
                {
                    free.Add(new Vector2Int(x, y));
                }
            }
        }

        for (int i = 0; i < level.mines && free.Count > 0; i++)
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
                state[x, y].type = count > 0 ? Cell.Type.Number : Cell.Type.Empty; // it can go down to 0 again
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
        if (Screen.width != fittedScreen.x || Screen.height != fittedScreen.y) FitCamera();

        // The stopwatch runs from the first dig until the level ends.
        if (Popups.IsOpen) return; // paused while a menu is up

        if (minesPlaced && !gameover)
        {
            GameProgress.AddTime(Time.deltaTime);
            GrowWeeds();
            CoolDown();
        }

        if (SceneTransition.Busy) return; // on the way to another screen

        // The two shortcuts skip all animation, so they stay as fast as they can be.
        if (Input.GetKeyDown(KeyCode.M))
        {
            SceneManager.LoadScene("MainMapLevel");
        }

        else if (Input.GetKeyDown(KeyCode.R) && Lost)
        {
            NewGame();
        }
        else if (!mouseReady)
        {
            // The click that pressed a popup button must not also dig on the new board.
            bool pressed = Input.GetMouseButton(0) || Input.GetMouseButtonDown(0);
            mouseReady = !pressed && Time.realtimeSinceStartup - boardTime > 0.25f;
        }

        else
        {
            MoveCamera();
            if (!gameover && !HandleTouch() && !PointerOnUI) HandleMouse();
        }

        ShowReach();
    }

    private void HandleMouse()
    {
        Item hand = ItemBar.InHand;
        Vector3Int cell = CellAt(Input.mousePosition);

        if (Input.GetMouseButtonDown(1))
        {
            if (hand != null) ItemBar.Drop();
            else Flag(cell);
        }
        else if (Input.GetMouseButtonDown(0))
        {
            if (hand != null)
            {
                UseInHand(hand, cell);
            }
            else
            {
                ItemBar.Drop(); // closes an open card
                Reveal(cell);
            }
        }
    }

    // Buttons and cards lie above the board.
    private static bool PointerOnUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    private Vector3Int CellAt(Vector2 screenPoint)
    {
        return board.tilemap.WorldToCell(Camera.main.ScreenToWorldPoint(screenPoint));
    }

    private void Flag(Vector3Int p)
    {
        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed || state[p.x, p.y].blueFlag) return;

        if (!state[p.x, p.y].flaged && MinesLeft <= 0)
        {
            AudioManager.Play("error"); // there are as many flags as mines
            return;
        }

        state[p.x, p.y].flaged = !state[p.x, p.y].flaged;
        CountMinesLeft();

        AudioManager.Play(state[p.x, p.y].flaged ? "flag" : "unflag");
        int dug = Calculate();
        if (dug > 0) AfterDigging(p, dug);
        else board.Draw(state, p);
    }

    private void Reveal(Vector3Int p)
    {
        if (!IsValid(p.x, p.y) || state[p.x, p.y].revealed) return;

        if (state[p.x, p.y].blueFlag) return; // known mine

        if (state[p.x, p.y].flaged)
        {
            board.Refuse(p);
            return;
        }

        lastDug = p;

        PrepareBoard(p);

        bool hit = state[p.x, p.y].type == Cell.Type.Mine && !IsSaved(p);

        if (hit && !SurvivesHit(p))
        {
            Explode(p.x, p.y);
            board.Draw(state, p);
            GameProgress.Save();
            return;
        }

        int dug = Flood(p.x, p.y);
        dug += GoldenShovel(p);
        AfterDigging(p, dug);

        if (hit) AfterHit();
        else if (!won) AudioManager.Play(dug > 1 ? "sweep" : "dig");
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
            if (cell.money) foundMoney.Add(p);
            if (cell.heart) foundHeart = p;
            state[p.x, p.y].money = false; // grass can grow back over this tile
            state[p.x, p.y].heart = false;
            dug++;

            if (!cell.counted) dugHere++;
            state[p.x, p.y].counted = true;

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

    // The run is over: one mine goes off, all the others show up, and then they go off too.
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

        gameover = true;
        won = false;
        Combo = 0;
        AudioManager.Play("boom");
        Dugg.React(Dugg.Mood.Dizzy, Mathf.Infinity);

        // No HP left, so the run is over: back to level 1. The top bar keeps the old numbers until the next one.
        Score score = Score.Now();
        HUD.Freeze(true);
        int place = GameProgress.ResetRun();
        StartCoroutine(FinishRun(new Vector2Int(hitX, hitY), score, place));
    }

    private IEnumerator FinishRun(Vector2Int hit, Score score, int place)
    {
        yield return GameFeel.Wait(GameFeel.ReducedMotion ? 0.2f : 0.7f); // time to see where the mines were
        yield return BlowUpAll(hit);
        yield return GameFeel.Wait(GameFeel.ReducedMotion ? 0.5f : 0.4f);
        scoreCard = ScoreCard.Open(score, place, false, () => NewGame(lastDug), OpenMenu);
    }

    // One after another, away from the one that was hit.
    private IEnumerator BlowUpAll(Vector2Int hit)
    {
        List<Vector2Int> mines = Where((x, y) => state[x, y].type == Cell.Type.Mine && !state[x, y].exploded);
        mines.Sort((a, b) => Distance(a, hit).CompareTo(Distance(b, hit)));

        float seconds = GameFeel.ReducedMotion ? 0f : Mathf.Min(1f, mines.Count * 0.06f);
        float time = 0f;
        float nextBang = 0f;
        int gone = 0;

        while (gone < mines.Count)
        {
            time += GameFeel.Delta;

            while (gone < mines.Count && time >= seconds * gone / mines.Count)
            {
                Vector2Int mine = mines[gone++];
                state[mine.x, mine.y].crater = true;
                board.Put(state[mine.x, mine.y]);
                Burst(mine, 0.4f);

                if (GameFeel.ReducedMotion || time < nextBang) continue;
                nextBang = time + 0.11f; // not one sound for every mine
                AudioManager.Play("boom", 0.45f);
            }

            if (!GameFeel.ReducedMotion) ShakeCamera(0.45f + 0.1f * Mathf.Sin(time * 40f));
            yield return null;
        }

        LookFrom(cameraPlace);
    }

    private static float Distance(Vector2Int a, Vector2Int b)
    {
        return new Vector2(a.x - b.x, a.y - b.y).magnitude;
    }

    // One hard kick that dies out quickly.
    private void ShakeCamera(float t)
    {
        float strength = Camera.main.orthographicSize * 0.035f * (1f - t) * (1f - t);
        Vector3 place = cameraPlace + new Vector3(Mathf.Sin(t * 25f), Mathf.Cos(t * 20f)) * strength;
        Camera.main.transform.position = PixelGrid.Snap(place, Camera.main.orthographicSize);
    }

    private void CheckWinCondition()
    {
        foreach (Cell cell in state)
        {
            if (cell.type != Cell.Type.Mine && !cell.revealed) return;
        }

        MinesLeft = 0;
        GameProgress.Complete(GameProgress.SelectedLevel);
        if (level.boss != null) Run.CountBoss();
        ItemBar.Drop();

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

        ClearLevel();
    }

    private void CountMinesLeft()
    {
        int mines = 0;
        int flags = 0;

        foreach (Cell cell in state)
        {
            if (cell.type == Cell.Type.Mine) mines++;
            if (cell.flaged) flags++;
        }

        MinesLeft = (minesPlaced ? mines : mineCount) - flags;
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
        Run.Keep();
    }

    private void ClearLevel()
    {
        gameover = true;
        won = true;
        Combo = 0;
        AudioManager.Play("win");
        Dugg.React(Dugg.Mood.Happy, Mathf.Infinity);

        string reward = LevelReward();
        if (GameProgress.SelectedLevel == Levels.Last) StartCoroutine(Celebrate());
        else if (endPopup != null) endPopup.Show(level.boss != null, reward);
    }

    // The final boss is beaten. The player can stop here or go on without an end.
    private IEnumerator Celebrate()
    {
        Leaderboard.MarkWon(Run.Difficulty);
        Score score = Score.Now();
        int place = Leaderboard.Add(score);
        yield return GameFeel.Wait(0.8f);

        scoreCard = ScoreCard.Open(score, place, true, () =>
        {
            scoreCard.Close();
            Shop.Open(NextLevel, OpenMap);
        }, OpenMenu);

        if (!GameFeel.ReducedMotion) PixelBurst.Confetti(scoreCard.Panel, scoreCard.Panel.anchoredPosition, 0.17f);
    }

    // Button on the sign of a cleared level.
    public void Continue()
    {
        if (!won || shopping) return; // a second click while the sign is leaving

        shopping = true;
        endPopup.Hide(true);
        Shop.Open(NextLevel, OpenMap);
    }

    // Another yard, so the board changes behind the doors.
    private void NextLevel()
    {
        SceneTransition.Cover(() =>
        {
            Shop.Close();
            GameProgress.SelectedLevel++;
            NewGame();
        });
    }

    // Popup and shop button.
    public void OpenMap()
    {
        SceneTransition.Load("MainMapLevel");
    }

    private void OpenMenu()
    {
        SceneTransition.Load("MainMenu");
    }
}
