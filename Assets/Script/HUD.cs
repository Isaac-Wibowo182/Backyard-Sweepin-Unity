using TMPro;
using UnityEngine;

public class HUD : MonoBehaviour
{
    public TMP_Text dugText;
    public TMP_Text timeText;
    public TMP_Text moneyText;
    public RectTransform moneyIcon;
    public TMP_Text levelText;
    public TMP_Text minesText;
    public GameObject[] gameOnly; // hidden on the map

    private Game game; // stays null on the map
    private float bump; // extra size of the money, right after it changed
    private int minesShown = int.MinValue;

    public static HUD Instance { get; private set; }

    // After a lost run the old numbers stay, so the player can still look at them.
    public static bool Frozen { get; private set; }

    public static void Freeze(bool frozen)
    {
        Frozen = frozen;
        if (frozen) return;

        if (ItemBar.Instance != null) ItemBar.Instance.Refresh();
        Hearts.Refresh();
    }

    // Where coins fly to.
    public Vector2 MoneyOnScreen => PixelUI.OnScreen(moneyIcon);

    private void Awake()
    {
        Instance = this;
        Frozen = false;
    }

    private void Start()
    {
        game = FindAnyObjectByType<Game>();
        gameObject.AddComponent<Popups>().Build(); // Settings menu
        gameObject.AddComponent<UnlockToast>();
        Hearts.Create(transform);

        if (game != null)
        {
            Dugg.Create(transform);
            ComboMeter.Create(transform, game);
        }

        foreach (GameObject item in gameOnly)
        {
            item.SetActive(game != null);
        }
    }

    private void Update()
    {
        if (bump > 0f)
        {
            bump = GameFeel.Follow(bump, 0f, 14f);
            if (bump < 0.005f) bump = 0f;
            moneyIcon.localScale = Vector3.one * (1f + bump);
        }

        if (Frozen) return;

        dugText.text = $"{GameProgress.TotalDug}";
        timeText.text = Score.Clock(GameProgress.TotalTime);
        moneyText.text = $"${Run.Money}";

        if (game == null) return;

        levelText.text = $"LV {GameProgress.SelectedLevel}\n<size=60%>DIFF {Run.Difficulty}</size>";
        if (game.MinesLeft != minesShown) minesText.text = PixelUI.Numbers($"Mines: {minesShown = game.MinesLeft}");
    }

    // A coin just arrived.
    public void BumpMoney()
    {
        if (!GameFeel.ReducedMotion) bump = 0.35f;
    }

    public void OpenMap()
    {
        AudioManager.Play("click");
        SceneTransition.Load("MainMapLevel");
    }

    public void OpenLevel()
    {
        AudioManager.Play("click");
        GameProgress.SelectedLevel = GameProgress.Unlocked;
        SceneTransition.Load("MainGameLevel");
    }
}
