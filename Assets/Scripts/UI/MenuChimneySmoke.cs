using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MenuChimneySmoke : MaskableGraphic
{
    private static readonly Vector2 ArtSize = new Vector2(1920f, 1080f);
    private static readonly Vector2 ChimneyMouth = new Vector2(1527f, 86f);
    private const int PuffCount = 10;
    private const int Segments = 12;
    private float elapsed;
    private bool forestFog;

    public void UseForestFog()
    {
        forestFog = true;
        SetVerticesDirty();
    }

    public void SetElapsed(float value)
    {
        elapsed = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (forestFog)
        {
            DrawForestFog(mesh);
            return;
        }

        float chimneyTime = elapsed * 0.63f;
        for (int puff = 0; puff < PuffCount; puff++)
        {
            float phase = puff * 2.39996f;
            float age = Mathf.Repeat(chimneyTime / 5.6f + puff / (float)PuffCount, 1f);
            float height = age * 100f;
            float wind = Mathf.Sin(chimneyTime * 0.86f + phase + height * 0.026f) * 19f * age;
            float drift = 155f * age * Mathf.Sqrt(age);
            Vector2 center = ChimneyMouth + new Vector2(drift + wind, -height);
            float radius = 16f + age * 36f;
            float fadeIn = Mathf.SmoothStep(0f, 1f, age / 0.07f);
            float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, (age - 0.32f) / 0.68f);
            float opacity = fadeIn * fadeOut * 0.92f;
            AddPuff(mesh, center, new Vector2(radius, radius * 0.77f), opacity, phase, chimneyTime);
        }
    }

    private void DrawForestFog(VertexHelper mesh)
    {
        const int wisps = 5;
        for (int wisp = 0; wisp < wisps; wisp++)
        {
            float age = Mathf.Repeat(elapsed / 16f + wisp / (float)wisps, 1f);
            float phase = wisp * 2.39996f;
            Vector2 center = new Vector2(267f + age * 175f,
                290f + wisp * 9f + Mathf.Sin(age * 4f + phase) * 7f);
            Vector2 size = new Vector2(46f + age * 49f, 13f + age * 12f);
            float opacity = Mathf.Sin(age * Mathf.PI) * 0.26f;
            AddPuff(mesh, center, size, opacity, phase, elapsed * 0.55f);
        }
    }

    private void AddPuff(VertexHelper mesh, Vector2 center, Vector2 radii, float opacity,
        float phase, float motionTime)
    {
        int first = mesh.currentVertCount;
        Color core = forestFog ? new Color(0.38f, 0.46f, 0.56f, opacity)
            : new Color(0.29f, 0.32f, 0.37f, opacity);
        AddVertex(mesh, center, core);

        for (int ring = 0; ring < 2; ring++)
        {
            float scale = ring == 0 ? 0.53f : 1f;
            Color tint = forestFog ? core : new Color(0.18f, 0.21f, 0.26f);
            tint.a = ring == 0 ? opacity * 0.76f : 0f;
            for (int segment = 0; segment < Segments; segment++)
            {
                float angle = segment * (2f * Mathf.PI / Segments);
                float edge = 1f + Mathf.Sin(angle * 3f + phase - motionTime * 0.43f) * 0.17f;
                Vector2 offset = new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                AddVertex(mesh, center + offset * (scale * edge), tint);
            }
        }

        for (int segment = 0; segment < Segments; segment++)
        {
            int inner = first + 1 + segment;
            int nextInner = first + 1 + (segment + 1) % Segments;
            int outer = inner + Segments;
            int nextOuter = nextInner + Segments;
            mesh.AddTriangle(first, inner, nextInner);
            mesh.AddTriangle(inner, outer, nextOuter);
            mesh.AddTriangle(inner, nextOuter, nextInner);
        }
    }

    private void AddVertex(VertexHelper mesh, Vector2 point, Color tint)
    {
        // Clip the plume at the mouth so smoke cannot cover the chimney front.
        float y = forestFog ? point.y : Mathf.Min(point.y, ChimneyMouth.y);
        if (forestFog)
        {
            // Fade before the foreground character and the base of the robot platform.
            tint.a *= Mathf.SmoothStep(0f, 1f, (point.x - 224f) / 45f)
                * (1f - Mathf.SmoothStep(0f, 1f, (point.x - 461f) / 38f))
                * (1f - Mathf.SmoothStep(0f, 1f, (point.y - 333f) / 23f));
        }
        Vector2 uv = new Vector2(point.x / ArtSize.x, 1f - y / ArtSize.y);
        Rect rect = rectTransform.rect;
        mesh.AddVert(rect.min + Vector2.Scale(rect.size, uv), tint, Vector2.zero);
    }
}
