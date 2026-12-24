using UnityEngine;
using UnityEngine.UI;

// Square bits that burst out, slow down in the air and fall. Every burst cleans itself up.
public class PixelBurst : PixelGraphic
{
    private struct Bit
    {
        public Vector2 start;
        public Vector2 speed;
        public Color32 color;
        public float size;
        public float delay;
        public float life;
        public float spin; // above 0 it turns like a piece of paper
    }

    private const float Pixel = 4f; // one art pixel on our 1920 x 1080 screens

    private static readonly Color32 Flash = new Color32(255, 241, 214, 255);

    private static readonly Color32[] DirtColors =
    {
        new Color32(234, 165, 108, 255), // dirt
        new Color32(190, 112, 72, 255),
        new Color32(90, 168, 74, 255), // grass
        new Color32(63, 38, 49, 255), // bits of the mine
        new Color32(255, 205, 92, 255), // sparks
        new Color32(228, 59, 68, 255)
    };

    private static readonly Color32[] PartyColors =
    {
        new Color32(255, 205, 92, 255),
        new Color32(228, 59, 68, 255),
        new Color32(99, 171, 63, 255),
        new Color32(63, 127, 224, 255),
        new Color32(255, 241, 214, 255)
    };

    private Bit[] bits;
    private float gravity;
    private float drag; // how quickly the air stops a bit
    private float time = 1f / 60f; // the very first picture is already a burst, not a dot

    // Dirt and sparks that are thrown out of the ground. Less power is a smaller blast.
    public static void Explosion(Transform canvas, Vector2 screenPoint, float power = 1f)
    {
        PixelBurst burst = Create<PixelBurst>(canvas);
        burst.gravity = 3000f;
        burst.drag = 6f;
        burst.bits = new Bit[Mathf.RoundToInt(48 * power)];

        Vector2 ground;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(burst.rectTransform, screenPoint, null, out ground);

        for (int i = 0; i < burst.bits.Length; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;

            burst.bits[i] = new Bit
            {
                start = ground,
                speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(500f, 2300f) * power + Vector2.up * 400f,
                color = DirtColors[i % DirtColors.Length],
                size = Random.Range(4, 9) * Pixel,
                life = Random.Range(0.4f, 0.8f)
            };
        }

        // One short flash on top.
        burst.bits[burst.bits.Length - 1] = new Bit { start = ground, color = Flash, size = 30f * Pixel * power, life = 0.09f };
    }

    // Paper that shoots up from behind both sides of a sign and flutters down.
    public static void Confetti(RectTransform sign, Vector2 signPlace, float delay)
    {
        PixelBurst burst = Create<PixelBurst>(sign.parent);
        burst.transform.SetAsFirstSibling(); // behind the sign
        burst.gravity = 1500f;
        burst.drag = 4f;
        burst.bits = new Bit[90];

        Vector2 corner = sign.rect.size / 2f;

        for (int i = 0; i < burst.bits.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;

            burst.bits[i] = new Bit
            {
                start = signPlace + new Vector2(side * corner.x * Random.Range(0.6f, 0.95f), corner.y * Random.Range(0.3f, 0.85f)),
                speed = new Vector2(side * Random.Range(-100f, 2000f), Random.Range(600f, 1700f)),
                color = PartyColors[i % PartyColors.Length],
                size = Random.Range(4, 8) * Pixel,
                delay = delay + Random.Range(0f, 0.08f),
                life = Random.Range(1.2f, 2.1f),
                spin = Random.Range(6f, 14f)
            };
        }
    }

    private void Update()
    {
        time += GameFeel.Delta;
        SetVerticesDirty();

        foreach (Bit bit in bits)
        {
            if (time < bit.delay + bit.life) return;
        }

        Destroy(gameObject); // the last bit is gone
    }

    // The sign can be closed while the bits still fly.
    protected override void OnDisable()
    {
        base.OnDisable();
        Destroy(gameObject);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (bits == null) return;

        foreach (Bit bit in bits)
        {
            float age = time - bit.delay;
            if (age < 0f || age >= bit.life) continue;

            // The air slows a bit down, so it bursts out fast and then falls at an even speed.
            float flown = (1f - Mathf.Exp(-drag * age)) / drag;
            Vector2 place = bit.start + bit.speed * flown + Vector2.down * (gravity / drag * (age - flown));

            float shrink = Mathf.Min(1f, (1f - age / bit.life) * 2.5f); // only near the end
            float height = Mathf.Max(Pixel, Snap(bit.size * shrink));
            float width = Mathf.Max(Pixel, Snap(height * Mathf.Abs(Mathf.Cos(bit.spin * age))));

            AddBlock(mesh, new Rect(Snap(place.x - width / 2f), Snap(place.y - height / 2f), width, height), bit.color);
        }
    }

    // Keeps the bits on the same grid as the rest of the pixel art.
    private static float Snap(float value)
    {
        return Mathf.Round(value / Pixel) * Pixel;
    }
}
