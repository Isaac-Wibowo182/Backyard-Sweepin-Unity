using UnityEngine;
using UnityEngine.SceneManagement;

// Put on each of the 8 level markers on the map.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class LevelNode : MonoBehaviour
{
    [Range(1, 8)] public int level = 1;

    private void Start()
    {
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();

        if (level <= GameProgress.Completed) sprite.color = Color.green;
        else if (level <= GameProgress.Unlocked) sprite.color = Color.white;
        else sprite.color = Color.gray;
    }

    private void OnMouseUpAsButton()
    {
        if (level > GameProgress.Unlocked) return;

        GameProgress.SelectedLevel = level;
        SceneManager.LoadScene("MainGameLevel");
    }
}
