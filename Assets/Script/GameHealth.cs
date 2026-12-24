using UnityEngine;

// The part of Game for HP: what a mine costs, and where the player gets hearts back.
// The numbers to balance it are all here. Only the price of First Aid is in Items.
public partial class Game
{
    public const int MaxHp = 3;
    public const float FirstAidChance = 0.4f; // that the shop sells it, every time its shelves are filled
    private const float HeartChance = 0.25f; // that a yard hides a heart
    // Every boss also gives 1 HP back, see LevelReward.

    private Vector2Int? foundHeart;

    // A mine costs 1 HP and is gone after that. Returns false when it was the last HP.
    private bool SurvivesHit(Vector3Int p)
    {
        bool alive = Run.Hurt();
        Hearts.Break(OnScreen(p.x, p.y));
        if (!alive) return false;

        Combo = 0;
        if (state[p.x, p.y].bigPart > 0) Burst(new Vector2Int(p.x, p.y), 0.8f); // it blows up, but it stays there
        DestroyMine(new Vector2Int(p.x, p.y));
        GenerateNumbers();
        return true;
    }

    // After the digging: the player feels it, and maybe help is near.
    private void AfterHit()
    {
        HideHeart();
        AudioManager.Play("boom", 0.6f);
        AudioManager.Play("hurt");
        if (!won) Dugg.React(Dugg.Mood.Dizzy, 1.6f);
        if (!GameFeel.ReducedMotion) StartCoroutine(GameFeel.Play(0.3f, ShakeCamera));
    }

    // One part of a giant mine shows where all of it is.
    private void FlagGiant(Vector2Int p)
    {
        int part = state[p.x, p.y].bigPart - 1; // counted from the bottom left

        for (int i = 0; i < 9; i++)
        {
            state[p.x - part % 3 + i % 3, p.y - part / 3 + i / 3].flaged = true;
        }
    }

    // In some yards a heart lies under a tile, but only when the player can use it.
    private void HideHeart()
    {
        if (!Run.HeartHere || Run.Hp == MaxHp || Where((x, y) => state[x, y].heart).Count > 0) return;

        foreach (Vector2Int c in PickCells(1, c => c.type != Cell.Type.Mine && !c.revealed && !c.flaged))
        {
            state[c.x, c.y].heart = true;
        }
    }

    // Gives the heart that was just dug up to the player.
    private void TakeHeart(Vector3Int from)
    {
        if (foundHeart == null) return;

        Vector2Int c = foundHeart.Value;
        foundHeart = null;
        Run.TakeHeart(); // there is only one in every yard
        Heal(c, BoardMotion.DigTime(Vector3Int.Distance(from, new Vector3Int(c.x, c.y, 0))));
    }

    // The HP counts right away. The heart only shows where it came from.
    private bool Heal(Vector2Int c, float delay = 0f)
    {
        if (!Run.Heal()) return false;

        Hearts.Fill(OnScreen(c.x, c.y), delay);
        return true;
    }
}
