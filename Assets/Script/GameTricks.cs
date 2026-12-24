using System.Collections.Generic;
using UnityEngine;

// The part of Game for what bosses do to their yard. Which boss does what is in Levels.
public partial class Game
{
    private const float WeedSeconds = 5f; // a tile grows back this often
    private const float HiddenShare = 0.25f;
    private const float HiddenShareNormal = 0.08f; // in a yard without a boss, on the highest difficulty

    private float weedTime;
    private bool mineGone; // a mine was destroyed, so the numbers around it changed

    // Mines of 3x3 tiles. They never touch each other or the first click.
    private void PlaceBigMines(int safeX, int safeY)
    {
        List<Vector2Int> middles = Where((x, y) => x > 0 && y > 0 && x < width - 1 && y < height - 1
            && Mathf.Max(Mathf.Abs(x - safeX), Mathf.Abs(y - safeY)) > 2);

        for (int i = 0; i < level.bigMines && middles.Count > 0; i++)
        {
            Vector2Int middle = middles[Random.Range(0, middles.Count)];
            middles.RemoveAll(p => Mathf.Max(Mathf.Abs(p.x - middle.x), Mathf.Abs(p.y - middle.y)) < 4);

            for (int part = 0; part < 9; part++)
            {
                int x = middle.x + part % 3 - 1;
                int y = middle.y + part / 3 - 1;
                state[x, y].type = Cell.Type.Mine;
                state[x, y].bigPart = part + 1;
            }
        }
    }

    // Some numbers are only a question mark. Around the first click everything can be read.
    private void HideNumbers(Vector3Int first)
    {
        if (!level.Has(Tricks.HiddenNumbers)) return;

        float share = level.boss != null ? HiddenShare : HiddenShareNormal;

        foreach (Vector2Int c in Where((x, y) => Mathf.Max(Mathf.Abs(x - first.x), Mathf.Abs(y - first.y)) > 2))
        {
            if (Random.value < share) state[c.x, c.y].hidden = true;
        }
    }

    // Grass creeps over a number that lies next to other grass.
    private void GrowWeeds()
    {
        if (!level.Has(Tricks.Weeds)) return;

        weedTime += Time.deltaTime;
        if (weedTime < WeedSeconds) return;

        weedTime = 0f;
        List<Vector2Int> found = PickCells(1, c => c.revealed && c.type == Cell.Type.Number && HasGrassBeside(c.position));
        if (found.Count == 0) return;

        Vector2Int tile = found[0];
        state[tile.x, tile.y].revealed = false;
        AudioManager.Play("grow");
        board.Draw(state, new Vector3Int(tile.x, tile.y, 0));
    }

    private bool HasGrassBeside(Vector3Int p)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (IsValid(p.x + dx, p.y + dy) && !state[p.x + dx, p.y + dy].revealed) return true;
            }
        }

        return false;
    }
}
