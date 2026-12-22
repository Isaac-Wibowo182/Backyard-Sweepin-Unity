using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The wooden sign shown when a level is won or lost.
public class EndLevelPopup : MonoBehaviour
{
    [SerializeField] private Game game;
    [SerializeField] private GameObject content; // everything that is shown and hidden
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text message;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private Button mapButton;

    [Header("Look")]
    [SerializeField] private Sprite winIcon;
    [SerializeField] private Sprite loseIcon;
    [SerializeField] private Color winColor = Color.yellow;
    [SerializeField] private Color loseColor = Color.red;
    [SerializeField] private float delay = 0.8f; // time to see the board first

    [Header("Movement")]
    [SerializeField] private RectTransform sign; // the wooden panel
    [SerializeField] private Image shade; // the dark layer behind it

    private RectTransform mapRect;
    private Vector2 mapPosition; // place beside the continue button
    private Vector2 signPlace;
    private Color shadeColor;
    private float lowered; // 0 is above the screen, 1 is in its place

    private void Awake()
    {
        signPlace = sign.anchoredPosition;
        shadeColor = shade.color;
        mapRect = (RectTransform)mapButton.transform;
        mapPosition = mapRect.anchoredPosition;

        continueButton.onClick.AddListener(game.Continue);
        mapButton.onClick.AddListener(game.OpenMap);
    }

    public void Show(bool won, bool hasNext)
    {
        Hide();
        StartCoroutine(ShowAfterDelay(won, hasNext));
    }

    public void Hide(bool animate = false)
    {
        StopAllCoroutines();
        if (animate && content.activeSelf) StartCoroutine(PullUp());
        else content.SetActive(false);
    }

    private IEnumerator ShowAfterDelay(bool won, bool hasNext)
    {
        yield return new WaitForSeconds(delay);

        bool allClear = won && !hasNext;

        icon.sprite = won ? winIcon : loseIcon;
        title.color = won ? winColor : loseColor;
        title.text = allClear ? "ALL CLEAR!" : won ? "LEVEL CLEAR!" : "BOOM!";
        message.text = allClear ? "Every backyard is swept clean."
            : won ? $"Level {GameProgress.SelectedLevel} is swept clean."
            : "You dug up a mine.";
        continueLabel.text = won ? "NEXT LEVEL" : "TRY AGAIN";

        // After the last level there is only the map left to go to.
        continueButton.gameObject.SetActive(!allClear);
        mapRect.anchoredPosition = allClear ? new Vector2(0f, mapPosition.y) : mapPosition;
        content.SetActive(true);
        Lower(0f);

        // Lets Enter and the arrow keys work right away.
        Button first = allClear ? mapButton : continueButton;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);

        if (won && !GameFeel.ReducedMotion) PixelBurst.Confetti(sign, signPlace, 0.17f); // when the sign lands

        // The sign drops in with everything on it, so the buttons can be used right away.
        yield return GameFeel.Play(0.38f, t => Lower(GameFeel.EaseOutBack(t, 0.7f)));
    }

    // Leaves the way it came, but quicker.
    private IEnumerator PullUp()
    {
        float start = lowered;
        yield return GameFeel.Play(0.2f, t => Lower(Mathf.Lerp(start, 0f, GameFeel.EaseOutSoft(t))));
        content.SetActive(false);
    }

    private void Lower(float value)
    {
        lowered = value;

        // Just far enough to be out of sight above the screen.
        float height = ((RectTransform)content.transform).rect.height / 2f + sign.rect.height / 2f - signPlace.y;
        sign.anchoredPosition = signPlace + Vector2.up * (GameFeel.ReducedMotion ? 0f : height * (1f - lowered));

        Color color = shadeColor;
        color.a *= Mathf.Clamp01(lowered);
        shade.color = color;
    }
}
