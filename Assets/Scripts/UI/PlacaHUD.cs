using UnityEngine;
using UnityEngine.UI;

// Chapa del instrumento. Las coordenadas parten de la esquina superior izquierda.
public class PlacaHUD : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float w = r.width;
        Color32 borde = new Color32(96, 106, 122, 255);
        Color32 acero = new Color32(48, 56, 69, 255);
        Color32 sombra = new Color32(12, 16, 23, 250);
        Color32 rojo = new Color32(211, 47, 59, 255);

        // La placa superior termina en bisel; la inferior se repliega bajo los indicadores.
        Tira(vh, r, 0, 0, w - 9, w, 0, 9, borde);
        Tira(vh, r, 0, 0, w, w, 9, 37, acero);
        Tira(vh, r, 0, 0, w, w - 15, 37, 52, borde);
        Tira(vh, r, 0, 0, w - 10, w - 2, 2, 10, sombra);
        Tira(vh, r, 0, 0, w - 2, w - 2, 10, 36, sombra);
        Tira(vh, r, 0, 0, w - 2, w - 16, 36, 50, sombra);
        Tira(vh, r, 0, 0, w - 23, w - 23, 52, 106, sombra);
        Tira(vh, r, 0, 0, w - 23, w - 33, 106, 116, acero);
        Tira(vh, r, 0, 0, w - 33, w - 37, 116, 120, borde);
        Tira(vh, r, 33, 30, 69, 66, 0, 3, rojo);
        for (int i = 0; i < 3; i++)
        {
            float x = w - 43 + i * 9;
            Tira(vh, r, x, x - 5, x + 4, x - 1, 13, 23, acero);
        }
    }

    private static void Tira(VertexHelper vh, Rect r, float izqArriba, float izqAbajo,
        float derArriba, float derAbajo, float arriba, float abajo, Color32 color)
    {
        int n = vh.currentVertCount;
        vh.AddVert(new Vector3(r.xMin + izqArriba, r.yMax - arriba), color, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin + derArriba, r.yMax - arriba), color, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin + derAbajo, r.yMax - abajo), color, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin + izqAbajo, r.yMax - abajo), color, Vector2.zero);
        vh.AddTriangle(n, n + 1, n + 2);
        vh.AddTriangle(n, n + 2, n + 3);
    }
}