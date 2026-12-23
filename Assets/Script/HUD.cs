using TMPro;
using UnityEngine;

public class HUD : MonoBehaviour
{
    public TMP_Text dugText;
    public TMP_Text timeText;
    public TMP_Text levelText;
    public TMP_Text minesText;
    public GameObject[] gameOnly; // hidden on the map

    private Game game; // stays null on the map

    private void Start()
    {
        game = FindAnyObjectByType<Game>();
        gameObject.AddComponent<Popups>().Build(dugText.font); // Settings menu
        gameObject.AddComponent<ItemShop>().Build(levelText, game); // money and items

        foreach (GameObject item in gameOnly)
        {
            item.SetActive(game != null);
        }
    }

    private void Update()
    {
        int seconds = (int)GameProgress.TotalTime;
        dugText.text = $"Dug: {GameProgress.TotalDug}";
        timeText.text = $"Time: {seconds / 60:00}:{seconds % 60:00}";

        if (game == null) return;

        levelText.text = $"Level {GameProgress.SelectedLevel}";
        minesText.text = $"Mines: {game.MinesLeft}";
    }

    public void OpenMap()
    {
        AudioManager.Play("click");
        SceneTransition.Load("MainMapLevel");
    }

    public void OpenLevel()
    {
        AudioManager.Play("click");
        SceneTransition.Load("MainGameLevel");
    }
}