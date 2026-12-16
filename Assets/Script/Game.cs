using UnityEngine;

public class Game : MonoBehaviour
{
    public int width = 16;
    public int height = 16;
    public int mineCount = 32;

    public Board board;
    private Cell[,] state;
    private bool gameover;

    private void OnValidate()
    {
        mineCount = Mathf.Clamp(mineCount, 0, width*height);
    }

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
        state = new Cell[width, height];
        gameover = false;

        GenerateCells();
        GenerateMines();
        GenerateNumbers();

        Camera.main.transform.position = new Vector3(width / 2f, height / 2f, -10f);
        board.Draw(state);
    }

    private void GenerateCells()
    {
        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height; y++)
            {
                Cell cell = new Cell();
                cell.position = new Vector3Int(x, y, 0);
                cell.type = Cell.Type.Empty;
                state[x, y] = cell;
            }
        }
    }

    private void GenerateMines()
    {
        for(int i=0; i<mineCount; i++)
        {
            int x = Random.Range(0, width);
            int y = Random.Range(0, height);

            while(state[x, y].type == Cell.Type.Mine)
            {
                x++;

                if(x >= width)
                {
                    x = 0;
                    y++;

                    if(y >= height)
                    {
                        y = 0;
                    }
                }
            }

            state[x, y].type = Cell.Type.Mine;
            //state[x, y].revealed = true;
        }
    }

    private void GenerateNumbers()
    {
        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height; y++)
            {
                Cell cell = state[x, y];

                if(cell.type == Cell.Type.Mine)
                {
                    continue;
                }

                cell.number = CountMines(x, y);

                if(cell.number > 0)
                {
                    cell.type = Cell.Type.Number;
                }
                
                state[x, y] = cell;
                //cell.revealed = true;
            }
        }
    }

    private int CountMines(int cellX, int cellY)
    {
        int count = 0;

        for(int adjacentX = -1; adjacentX <= 1; adjacentX++)
        {
            for(int adjacentY = -1; adjacentY <= 1; adjacentY++)
            {
                if(adjacentX == 0 && adjacentY == 0)
                {
                    continue;
                }

                int x = cellX + adjacentX;
                int y = cellY + adjacentY;            

                if(GetCell(x, y).type == Cell.Type.Mine)
                {
                    count++; 
                }
            }
        }

        return count;
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.R))
        {
            NewGame();
        }

        if(!gameover)
        {
            if(Input.GetMouseButtonDown(1))
            {
                Flag();
            } else if(Input.GetMouseButtonDown(0))
            {
                Reveal();
            }
        }
        
    }

    private void Flag()
    {
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPosition = board.tilemap.WorldToCell(worldPosition);
        Cell cell = GetCell(cellPosition.x, cellPosition.y);

        if(cell.type == Cell.Type.Invalid || cell.revealed)
        {
            return;
        }

        cell.flaged = !cell.flaged;
        state[cellPosition.x, cellPosition.y] = cell;
        board.Draw(state);
    }

    private void Reveal()
    {
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPosition = board.tilemap.WorldToCell(worldPosition);
        Cell cell = GetCell(cellPosition.x, cellPosition.y);

        if(cell.type == Cell.Type.Invalid || cell.revealed || cell.flaged)
        {
            return;
        }

        switch(cell.type)
        {
            case Cell.Type.Empty:
                Flood(cellPosition.x, cellPosition.y);
                CheckWinCondition();
                break;
            case Cell.Type.Mine:
                Explode(cell);
                break;
            default:
                cell.revealed = true;
                state[cellPosition.x, cellPosition.y] = cell;
                break;
        }
        
        board.Draw(state);

        if (!gameover)
        {
            CheckWinCondition();
        }
    }

    private void Flood(int cellX, int cellY)
    {
        if (!isValid(cellX, cellY)) return;

        Cell cell = state[cellX, cellY];

        if (cell.revealed || cell.flaged || cell.type == Cell.Type.Mine)
        {
            return;
        }

        state[cellX, cellY].revealed = true;

        if (state[cellX, cellY].type == Cell.Type.Empty)
        {
            for(int adjacentX = -1; adjacentX <= 1; adjacentX++)
            {
                for(int adjacentY = -1; adjacentY <= 1; adjacentY++)
                {
                    if (adjacentX == 0 && adjacentY == 0) continue;

                    Flood(cellX + adjacentX, cellY + adjacentY);
                }
            }
        }
    }

    private void Explode(Cell cell)
    {
        Debug.Log("Game Over!");
        gameover = true;

        cell.revealed = true;
        cell.exploded = true;
        state[cell.position.x, cell.position.y] = cell;

        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height; y++)
            {
                cell = state[x, y];

                if(cell.type == Cell.Type.Mine)
                {
                    cell.revealed = true;
                    state[x, y] = cell;
                }
            }
        }
    }

    private void CheckWinCondition()
    {
        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height; y++)
            {
                Cell cell = state[x, y];

                if(cell.type != Cell.Type.Mine && !cell.revealed)
                {
                    return;
                }
            }
        }

        Debug.Log("You Win!");
        gameover = true;

        for(int x=0; x<width; x++)
        {
            for(int y=0; y<height; y++)
            {
                Cell cell = state[x, y];

                if(cell.type == Cell.Type.Mine)
                {
                    cell.flaged = true;
                    state[x, y] = cell;
               }
            }
        }
    }

    private Cell GetCell(int x, int y)
    {
        if(isValid(x, y))
        {
            return state[x, y];
        } else {
            return new Cell();
        }
    }

    private bool isValid(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }
}