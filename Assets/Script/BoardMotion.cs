using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Moves single tiles on a layer above the board. This is only decoration: the game already knows
// the new state, so the player never has to wait for an animation.
[RequireComponent(typeof(Tilemap), typeof(TilemapRenderer))]
public class BoardMotion : MonoBehaviour
{
    private class Move
    {
        public Vector3Int cell;
        public Tile tile; // the tile that moves
        public Tile after; // goes on the board at the end, or null when the board is already right
        public float time; // below 0 while it waits for its turn
        public float seconds;
        public Func<float, Matrix4x4> pose;
        public bool visible;
    }

    private readonly Dictionary<Vector3Int, Move> moves = new Dictionary<Vector3Int, Move>();
    private readonly List<Vector3Int> finished = new List<Vector3Int>();
    private Tilemap board;
    private Tilemap layer;

    // Puts the layer on top of the board.
    public static BoardMotion Above(Tilemap board)
    {
        GameObject top = new GameObject("Moving Tiles");
        top.transform.SetParent(board.transform.parent, false); // in the same grid as the board

        BoardMotion motion = top.AddComponent<BoardMotion>();
        motion.board = board;
        motion.layer = motion.GetComponent<Tilemap>();
        motion.layer.tileAnchor = board.tileAnchor;

        TilemapRenderer below = board.GetComponent<TilemapRenderer>();
        TilemapRenderer above = motion.GetComponent<TilemapRenderer>();
        above.sharedMaterial = below.sharedMaterial;
        above.sortingLayerID = below.sortingLayerID;
        above.sortingOrder = 2; // Game puts the board on 1
        return motion;
    }

    // The old tile shrinks away from what was under it. Very short, because players dig all the
    // time and want to read the number.
    public void Dig(Vector3Int cell, Tile old, float distance)
    {
        Leave(cell, old, 0.11f, Wait(distance, 0.022f, 0.2f), t =>
        {
            float gone = 1f - (1f - t) * (1f - t);
            return Pose(0f, 2f * gone, 1f - 0.8f * gone);
        });
    }

    // When a tile at this distance is open, so a coin does not jump out of the grass.
    public static float DigTime(float distance) => Wait(distance, 0.022f, 0.2f) + 0.08f;

    // After an explosion the other mines show up one after another, away from the blast.
    public void Uncover(Vector3Int cell, Tile old, float distance)
    {
        Leave(cell, old, 0.11f, Wait(distance, 0.045f, 0.45f), t => Pose(0f, 0f, 1f - 0.8f * (1f - (1f - t) * (1f - t))));
    }

    // Grass grows back over an old board. It starts when the sign in front of it is going away.
    public void Grow(Vector3Int cell, Tile grass, float distance)
    {
        Arrive(cell, grass, grass, 0.18f, 0.06f + Wait(distance, 0.025f, 0.26f), t => Pose(0f, 0f, 0.35f + 0.65f * GameFeel.EaseOutBack(t)));
    }

    // A flag drops into the grass.
    public void Plant(Vector3Int cell, Tile flag, Tile after, float distance)
    {
        Arrive(cell, flag, after, 0.14f, Wait(distance, 0.04f, 0.45f), t =>
        {
            float down = GameFeel.EaseOut(t);
            return Pose(0f, 6f * (1f - down), 0.6f + 0.4f * down);
        });
    }

    // A flag that is taken away tips over, falls down and is gone. The tile can be used all the time.
    public void Pull(Vector3Int cell, Tile flag)
    {
        Leave(cell, flag, 0.34f, 0f, t =>
        {
            float size = Mathf.Min(1f, (1f - t) * 3f + 0.2f); // only near the end
            return Pose(5f * t, 20f * t - 42f * t * t, size, -100f * t);
        });
    }

    // The flag shakes its head: this tile is protected.
    public void Refuse(Vector3Int cell, Tile flag, Tile after)
    {
        Arrive(cell, flag, after, 0.26f, 0f, t => Pose(Mathf.Sin(t * Mathf.PI * 6f) * 2f * (1f - t), 0f, 1f));
    }

    // Ends the movement of one tile, so the board shows its real tile there.
    public void Finish(Vector3Int cell)
    {
        Move move;
        if (!moves.TryGetValue(cell, out move)) return;

        if (move.after != null) board.SetTile(cell, move.after);
        layer.SetTile(cell, null);
        moves.Remove(cell);
    }

    // The same for every tile.
    public void FinishAll()
    {
        finished.Clear();
        finished.AddRange(moves.Keys);
        foreach (Vector3Int cell in finished) Finish(cell);
    }

    // The board already shows the new tile, and the old one lies on top until its turn comes.
    private void Leave(Vector3Int cell, Tile old, float seconds, float wait, Func<float, Matrix4x4> pose)
    {
        Finish(cell);
        Move move = new Move { cell = cell, tile = old, seconds = seconds, time = -wait, pose = pose };
        moves.Add(cell, move);
        Place(move);
    }

    // The board keeps its old tile until the new one has arrived.
    private void Arrive(Vector3Int cell, Tile tile, Tile after, float seconds, float wait, Func<float, Matrix4x4> pose)
    {
        Finish(cell);
        Move move = new Move { cell = cell, tile = tile, after = after, seconds = seconds, time = -wait, pose = pose };
        moves.Add(cell, move);
        if (wait <= 0f) Place(move);
    }

    // After Update, so a click already moves something in the same frame.
    private void LateUpdate()
    {
        if (moves.Count == 0) return;

        finished.Clear();

        foreach (Move move in moves.Values)
        {
            move.time += GameFeel.Delta;
            if (move.time < 0f) continue;

            if (!move.visible) Place(move);
            layer.SetTransformMatrix(move.cell, move.pose(Mathf.Clamp01(move.time / move.seconds)));

            if (move.time >= move.seconds) finished.Add(move.cell);
        }

        foreach (Vector3Int cell in finished) Finish(cell);
    }

    private void Place(Move move)
    {
        layer.SetTile(move.cell, move.tile);
        layer.SetTransformMatrix(move.cell, move.pose(0f));
        move.visible = true;
    }

    // Tiles further from the click wait longer, but never longer than the limit.
    private static float Wait(float distance, float perTile, float limit)
    {
        return limit * (1f - Mathf.Exp(-distance * perTile / limit));
    }

    // A tile that is moved by some art pixels and has another size.
    private static Matrix4x4 Pose(float x, float y, float size, float turn = 0f)
    {
        return Matrix4x4.TRS(new Vector3(x, y, 0f) / 16f, Quaternion.Euler(0f, 0f, turn), new Vector3(size, size, 1f));
    }
}
