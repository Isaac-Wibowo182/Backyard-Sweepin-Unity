using UnityEngine;

// The part of Game for combos: digs that follow each other quickly.
public partial class Game
{
    private const float ComboSeconds = 4f; // time for the next dig
    private const int ComboPay = 10; // every tenth dig in a row pays $1
    private const int MaxComboMoney = 3; // in one level

    private float comboTime;
    private int comboMoney;

    public int Combo { get; private set; }
    public float ComboLeft => Combo > 0 ? comboTime / ComboSeconds : 0f; // from 1 to 0

    // One click counts once, however many tiles it opens.
    private void CountCombo(Vector3Int at, int dug)
    {
        if (dug == 0) return;

        Combo++;
        comboTime = ComboSeconds;
        Run.CountCombo(Combo);

        if (Combo % ComboPay == 0)
        {
            AudioManager.Play("combo");

            if (comboMoney < MaxComboMoney)
            {
                comboMoney++;
                Earn(1, at.x, at.y);
            }
        }

        if (Combo >= 10 || dug >= 35) Dugg.React(Dugg.Mood.Wow);
        else if (Combo >= 5 || dug >= 15) Dugg.React(Dugg.Mood.Happy);
    }

    private void CoolDown()
    {
        if (Combo == 0) return;

        comboTime -= Time.deltaTime;
        if (comboTime <= 0f) Combo = 0;
    }
}
