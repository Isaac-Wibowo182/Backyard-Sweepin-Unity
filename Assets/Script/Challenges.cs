// What makes a run harder. The player picks a difficulty from 1 to 9 for every new run.
// Every step adds one challenge and keeps all the ones before it.
public static class Challenges
{
    public const int Steps = 9;

    // What the player reads about each step.
    public static readonly string[] Adds =
    {
        "A calm day in the yard.",
        "10% more mines.",
        "You start without money.",
        "One coin less in every yard.",
        "The shop costs $1 more.",
        "20% more mines.",
        "Every boss knows one more trick.",
        "Room for only 2 active items.",
        "Numbers can hide in every yard."
    };

    public static float Mines => Has(6) ? 1.2f : Has(2) ? 1.1f : 1f;
    public static int StartMoney => Has(3) ? 0 : 4;
    public static int FewerCoins => Has(4) ? 1 : 0;
    public static int HigherPrice => Has(5) ? 1 : 0;
    public static bool BossesKnowMore => Has(7);
    public static int ActiveSlots => Has(8) ? 2 : 3;
    public static bool NumbersHideEverywhere => Has(9);

    private static bool Has(int step) => Run.Difficulty >= step;
}
