using UnityEngine;

public struct Cell
{
    public enum Type
    {
        Invalid,
        Empty,
        Mine,
        Number,
    }

    public Vector3Int position;
    public Type type;
    public int number;
    public bool revealed;
    public bool flaged;
    public bool blueFlag; // a mine confirmed by the Blue Flag item, always flaged too
    public bool exploded; // the player dug here
    public bool crater; // went off after that
    public bool money; // a coin is hidden here
    public bool heart; // 1 HP is hidden here
    public bool seen; // an x-ray flag shows what is under the grass
    public bool counted; // was dug before, so it does not count again when grass grew over it
    public bool hidden; // a boss shows a question mark instead of the number
    public int bigPart; // 1 to 9 for the parts of a giant mine, from the bottom left
}
