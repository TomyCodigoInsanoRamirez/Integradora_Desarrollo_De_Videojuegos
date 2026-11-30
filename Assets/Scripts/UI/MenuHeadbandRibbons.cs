using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MenuHeadbandRibbons : MaskableGraphic
{
    private static readonly Vector2 ArtSize = new Vector2(1670f, 941f);
    private static readonly Vector3[] UpperStrip =
    {
        new Vector3(1525, 495, 503), new Vector3(1535, 498, 507),
        new Vector3(1550, 501, 512), new Vector3(1570, 507, 522),
        new Vector3(1590, 515, 530), new Vector3(1610, 516, 534),
        new Vector3(1630, 512, 531), new Vector3(1650, 505, 525),
        new Vector3(1670, 504, 524)
    };
    private static readonly Vector3[] LowerStrip =
    {
        new Vector3(1525, 499, 507), new Vector3(1535, 505, 517),
        new Vector3(1550, 516, 539), new Vector3(1570, 535, 560),
        new Vector3(1590, 551, 571), new Vector3(1610, 558, 573),
        new Vector3(1630, 560, 577), new Vector3(1650, 564, 587),
        new Vector3(1670, 572, 599)
    };
    // Each section stores x and the two edges of the original fabric, starting at the knot.
    private static readonly Vector3[] LeftUpper =
    {
        new Vector3(82, 268, 279), new Vector3(72, 273, 284), new Vector3(64, 273, 289),
        new Vector3(56, 277, 292), new Vector3(48, 279, 293), new Vector3(40, 279, 295),
        new Vector3(32, 279, 295), new Vector3(24, 277, 295), new Vector3(16, 276, 293),
        new Vector3(8, 273, 292), new Vector3(0, 273, 287)
    };
    private static readonly Vector3[] LeftLower =
    {
        new Vector3(82, 277, 290), new Vector3(72, 287, 303), new Vector3(64, 292, 312),
        new Vector3(56, 294, 317), new Vector3(48, 299, 324), new Vector3(40, 306, 328),
        new Vector3(32, 311, 331), new Vector3(24, 313, 334), new Vector3(16, 309, 334),
        new Vector3(8, 309, 327), new Vector3(0, 313, 325)
    };

    private Texture artwork;
    private float windTime;
    private bool animate;

    public override Texture mainTexture => artwork != null ? artwork : base.mainTexture;

    public void Configure(Texture texture, bool useMotion)
    {
        artwork = texture;
        animate = useMotion;
        windTime = 0f;
        raycastTarget = false;
        SetAllDirty();
    }

    public void SetElapsed(float elapsed)
    {
        windTime = elapsed;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (artwork == null) return;

        DrawStrip(mesh, UpperStrip, 0.15f, 19f);
        DrawStrip(mesh, LowerStrip, 0.75f, 25f);
        DrawStrip(mesh, LeftUpper, 1.15f, 15f);
        DrawStrip(mesh, LeftLower, 1.65f, 19f);
    }

    private void DrawStrip(VertexHelper mesh, Vector3[] strip, float delay, float amplitude)
    {
        int first = mesh.currentVertCount;
        for (int i = 0; i < strip.Length; i++)
        {
            Vector3 section = strip[i];
            float distance = (section.x - strip[0].x) / (strip[strip.Length - 1].x - strip[0].x);
            float flex = Mathf.SmoothStep(0f, 1f, distance);
            float phase = windTime * 2.8f - distance * 4.7f - delay;
            float gust = Mathf.Sin(windTime * 1.17f - distance * 1.9f);
            float lift = animate ? flex * amplitude * (0.72f * Mathf.Sin(phase) + 0.28f * gust) : 0f;
            AddVertex(mesh, new Vector2(section.x, section.y), lift);
            AddVertex(mesh, new Vector2(section.x, section.z), lift);
        }

        for (int i = 0; i < strip.Length - 1; i++)
        {
            int top = first + i * 2;
            mesh.AddTriangle(top, top + 2, top + 1);
            mesh.AddTriangle(top + 2, top + 3, top + 1);
        }
    }

    private void AddVertex(VertexHelper mesh, Vector2 source, float lift)
    {
        Vector2 uv = new Vector2(source.x / ArtSize.x, 1f - source.y / ArtSize.y);
        Vector2 moved = uv + new Vector2(0f, lift / ArtSize.y);
        Rect rect = rectTransform.rect;
        mesh.AddVert(rect.min + Vector2.Scale(rect.size, moved), Color.white, uv);
    }
}
