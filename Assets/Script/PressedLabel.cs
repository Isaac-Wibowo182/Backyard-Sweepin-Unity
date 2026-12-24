using UnityEngine;
using UnityEngine.UI;

// Put on a button whose pressed picture is lower than its normal one,
// so the text goes down together with the button. The button also squeezes a little.
[RequireComponent(typeof(Button))]
public class PressedLabel : MonoBehaviour
{
    [SerializeField] private RectTransform label;
    [SerializeField] private float drop = 8f; // the pressed picture is 2 art pixels (8 units) lower
    [SerializeField] private float squeeze = 0.97f; // size while it is held, 1 for no squeeze

    private Button button;
    private Vector2 restPosition;
    private float size = 1f;

    // Fills in the label when the component is added in the editor.
    private void Reset()
    {
        if (transform.childCount > 0) label = transform.GetChild(0) as RectTransform;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        if (label == null) label = (RectTransform)transform.GetChild(0); // a button made in code
        restPosition = label.anchoredPosition;
    }

    // Follows the picture itself, so mouse, touch and keyboard presses all match.
    private void LateUpdate()
    {
        bool pressed = button.image.overrideSprite == button.spriteState.pressedSprite;
        label.anchoredPosition = pressed ? restPosition + Vector2.down * drop : restPosition;

        // Down is quicker than up. Letting go halfway just turns it around.
        float target = pressed ? squeeze : 1f;
        if (Mathf.Approximately(size, target)) return;

        size = GameFeel.Follow(size, target, pressed ? 40f : 22f);
        transform.localScale = new Vector3(size, size, 1f);
    }

    private void OnDisable()
    {
        label.anchoredPosition = restPosition;
        size = 1f;
        transform.localScale = Vector3.one;
    }
}
