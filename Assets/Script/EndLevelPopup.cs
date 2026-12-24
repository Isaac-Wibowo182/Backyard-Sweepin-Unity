using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The wooden sign shown when a level is cleared. The end of a run has its own one: ScoreCard.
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
    [SerializeField] private Color winColor = Color.yellow;
    [SerializeField] private float delay = 0.8f; // time to see the board first

    [Header("Movement")]
    [SerializeField] private RectTransform sign; // the wooden panel
    [SerializeField] private Image shade; // the dark layer behind it

    private Vector2 signPlace;
    private Color shadeColor;
    private float lowered; // 0 is above the screen, 1 is in its place

    private void Awake()
    {
        signPlace = sign.anchoredPosition;
        shadeColor = shade.color;

        // Fills the room between the title and the button. A long text gets smaller, so it never runs into them.
        message.rectTransform.sizeDelta = new Vector2(message.rectTransform.sizeDelta.x, 116f);
        message.rectTransform.anchoredPosition += Vector2.down * 14f;
        message.fontSizeMax = message.fontSize;
        message.fontSizeMin = 18f;
        message.enableAutoSizing = true;

        // Everything goes through the shop, so its button is alone in the middle.
        RectTransform button = (RectTransform)continueButton.transform;
        button.anchoredPosition = new Vector2(0f, button.anchoredPosition.y);
        continueButton.onClick.AddListener(() => { AudioManager.Play("click"); game.Continue(); });
        mapButton.gameObject.SetActive(false);
    }

    // The reward tells what the money is for.
    public void Show(bool boss, string reward)
    {
        Hide();
        StartCoroutine(ShowAfterDelay(boss, reward));
    }

    public void Hide(bool animate = false)
    {
        StopAllCoroutines();
        if (animate && content.activeSelf) StartCoroutine(PullUp());
        else content.SetActive(false);
    }

    private IEnumerator ShowAfterDelay(bool boss, string reward)
    {
        yield return GameFeel.Wait(delay);

        icon.sprite = winIcon;
        title.color = winColor;
        title.text = boss ? "BOSS BEATEN!" : "LEVEL CLEAR!";
        message.text = PixelUI.Numbers($"Level {GameProgress.SelectedLevel} is swept clean.\n<color=#FFCD5C>{reward}</color>");
        continueLabel.text = "SHOP";
        content.SetActive(true);
        Lower(0f);

        Sign.Select(continueButton); // so Enter works right away
        if (!GameFeel.ReducedMotion) PixelBurst.Confetti(sign, signPlace, 0.17f); // when the sign lands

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
