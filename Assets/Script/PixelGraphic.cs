using UnityEngine;
using UnityEngine.UI;

// UI that is drawn from plain blocks of color instead of pictures.
[RequireComponent(typeof(CanvasRenderer))]
public abstract class PixelGraphic : MaskableGraphic
{
    // Makes one that covers its whole parent and lets clicks through.
    protected static T Create<T>(Transform parent) where T : PixelGraphic
    {
        T graphic = new GameObject(typeof(T).Name).AddComponent<T>();
        graphic.raycastTarget = false;

        RectTransform rect = graphic.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return graphic;
    }

    protected static void AddBlock(VertexHelper mesh, Rect area, Color32 blockColor)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(area.xMin, area.yMin), blockColor, Vector4.zero);
        mesh.AddVert(new Vector3(area.xMin, area.yMax), blockColor, Vector4.zero);
        mesh.AddVert(new Vector3(area.xMax, area.yMax), blockColor, Vector4.zero);
        mesh.AddVert(new Vector3(area.xMax, area.yMin), blockColor, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
