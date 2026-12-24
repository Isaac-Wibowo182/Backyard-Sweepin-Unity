using System.Collections;
using UnityEngine;

// Dugg on the map, with his sign. When a level was cleared he hops to the next one.
public class MapWalker : MonoBehaviour
{
    private const float Pixel = 1f / 16f; // one art pixel on the map
    private static readonly Vector3 Beside = new Vector3(-1.3f, 0.45f, 0f); // seen from the marker

    private SpriteRenderer dugg;
    private SpriteRenderer sign;
    private Vector3 signPlace;
    private bool arrived;

    // From one marker to another. They can be the same.
    public static void Create(LevelNode from, LevelNode to, float delay)
    {
        MapWalker walker = new GameObject("Dugg").AddComponent<MapWalker>();
        SpriteRenderer look = to.GetComponent<SpriteRenderer>();
        walker.dugg = MakePicture("Dugg", walker.transform, "dugg_small", look);
        walker.sign = MakePicture("You are here", walker.transform, "here", look);

        walker.StartCoroutine(walker.Walk(from.transform.position, to.transform.position, delay));
    }

    private static SpriteRenderer MakePicture(string name, Transform parent, string icon, SpriteRenderer look)
    {
        SpriteRenderer picture = new GameObject(name).AddComponent<SpriteRenderer>();
        picture.transform.SetParent(parent, false);
        picture.sprite = GameArt.Icon(icon);
        picture.sharedMaterial = look.sharedMaterial;
        picture.sortingLayerID = look.sortingLayerID;
        picture.sortingOrder = look.sortingOrder + 2; // in front of the markers
        return picture;
    }

    private IEnumerator Walk(Vector3 from, Vector3 to, float delay)
    {
        dugg.transform.position = from + Beside;
        signPlace = to + new Vector3(0f, 1.6f, 0f);
        sign.transform.position = signPlace;
        sign.enabled = false;

        if (from != to && !GameFeel.ReducedMotion)
        {
            yield return GameFeel.Wait(delay);

            int hops = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / 2f));

            for (int i = 0; i < hops; i++)
            {
                Vector3 start = Vector3.Lerp(from, to, i / (float)hops) + Beside;
                Vector3 end = Vector3.Lerp(from, to, (i + 1f) / hops) + Beside;

                yield return GameFeel.Play(0.2f, t =>
                {
                    dugg.transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 9f * Pixel);
                });
            }
        }

        dugg.transform.position = to + Beside;
        sign.enabled = true;
        yield return GameFeel.Play(0.24f, t => sign.transform.localScale = Vector3.one * (0.6f + 0.4f * GameFeel.EaseOutBack(t)));
        arrived = true;
    }

    // The sign floats a little, in whole art pixels.
    private void Update()
    {
        if (!arrived || GameFeel.ReducedMotion) return;

        sign.transform.position = signPlace + Vector3.up * (Mathf.Round(Mathf.Sin(Time.time * 2.5f) * 1.4f) * Pixel);
    }
}
