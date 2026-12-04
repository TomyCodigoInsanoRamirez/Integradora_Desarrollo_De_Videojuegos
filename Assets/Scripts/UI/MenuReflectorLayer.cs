using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MenuReflectorLayer : MaskableGraphic
{
    public enum Layer { Beam, Wall, WallLight, Robot }

    private static readonly Vector2 ArtSize = new Vector2(1920f, 1080f);
    private static readonly float[] BeamDistances = { 0f, 18f, 105f, 220f, 370f };
    private static readonly float[] BeamOpacity = { 0.68f, 0.53f, 0.31f, 0.14f, 0f };
    private static readonly float[] WallOffsets = { -44f, -16f, 0f, 16f, 44f };
    private static readonly float[] WallOpacity = { 0f, 0.67f, 1f, 0.67f, 0f };
    private static readonly float[] WallDepths = { 0f, 6f, 30f };
    private static readonly Vector2[] LowerRobotSilhouette =
    {
        new Vector2(372, 343), new Vector2(391, 343), new Vector2(396, 376), new Vector2(367, 376),
        new Vector2(355, 357), new Vector2(405, 355), new Vector2(401, 393), new Vector2(357, 394),
        new Vector2(352, 363), new Vector2(366, 361), new Vector2(363, 399), new Vector2(344, 397),
        new Vector2(397, 362), new Vector2(414, 364), new Vector2(426, 399), new Vector2(405, 402),
        new Vector2(366, 389), new Vector2(384, 390), new Vector2(377, 426), new Vector2(356, 425),
        new Vector2(385, 389), new Vector2(399, 386), new Vector2(413, 425), new Vector2(389, 425)
    };
    private static readonly Vector2[] RobotHead =
    {
        new Vector2(1726, 339), new Vector2(1748, 337),
        new Vector2(1755, 354), new Vector2(1722, 355)
    };
    private static readonly Vector2[] RobotBody =
    {
        new Vector2(1720, 350), new Vector2(1758, 349),
        new Vector2(1752, 390), new Vector2(1724, 391)
    };
    private static readonly Vector2[] RobotLeftArm =
    {
        new Vector2(1717, 351), new Vector2(1731, 353),
        new Vector2(1722, 383), new Vector2(1706, 378)
    };
    private static readonly Vector2[] RobotRightArm =
    {
        new Vector2(1750, 351), new Vector2(1761, 350),
        new Vector2(1770, 388), new Vector2(1757, 389)
    };
    private static readonly Vector2[] RobotLeftLeg =
    {
        new Vector2(1724, 384), new Vector2(1739, 390),
        new Vector2(1730, 418), new Vector2(1716, 418)
    };
    private static readonly Vector2[] RobotRightLeg =
    {
        new Vector2(1741, 385), new Vector2(1752, 382),
        new Vector2(1760, 421), new Vector2(1744, 419)
    };

    private Layer kind;
    private Texture plate;
    private float angle = 0.64f;
    private bool upperLeft;
    private Vector2 Origin => upperLeft ? new Vector2(534f, 225f) : new Vector2(1569f, 279f);
    private float WallSlope => upperLeft ? 0.14f : 0.112f;
    private float WallStart => upperLeft ? 340f : 1510f;
    private float WallEnd => upperLeft ? 436f : 1920f;

    public override Texture mainTexture => plate != null ? plate : base.mainTexture;

    public void Configure(Layer layer, Texture background, bool isUpperLeft)
    {
        kind = layer;
        upperLeft = isUpperLeft;
        angle = upperLeft ? 2.48f : 0.64f;
        plate = layer == Layer.Wall || layer == Layer.Robot ? background : null;
        raycastTarget = false;
        SetAllDirty();
    }

    public void SetAim(float aimAngle)
    {
        angle = aimAngle;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        switch (kind)
        {
            case Layer.Beam:
                DrawBeam(mesh);
                break;
            case Layer.Wall:
                AddQuad(mesh, new Vector2(WallStart, WallY(WallStart)), new Vector2(WallEnd, WallY(WallEnd)),
                    new Vector2(WallEnd, 565f), new Vector2(WallStart, 565f));
                break;
            case Layer.WallLight:
                DrawWallLight(mesh);
                break;
            case Layer.Robot:
                if (upperLeft)
                {
                    for (int i = 0; i < LowerRobotSilhouette.Length; i += 4)
                        AddQuad(mesh, LowerRobotSilhouette[i], LowerRobotSilhouette[i + 1],
                            LowerRobotSilhouette[i + 2], LowerRobotSilhouette[i + 3]);
                    break;
                }

                AddQuad(mesh, RobotHead[0], RobotHead[1], RobotHead[2], RobotHead[3]);
                AddQuad(mesh, RobotBody[0], RobotBody[1], RobotBody[2], RobotBody[3]);
                AddQuad(mesh, RobotLeftArm[0], RobotLeftArm[1], RobotLeftArm[2], RobotLeftArm[3]);
                AddQuad(mesh, RobotRightArm[0], RobotRightArm[1], RobotRightArm[2], RobotRightArm[3]);
                AddQuad(mesh, RobotLeftLeg[0], RobotLeftLeg[1], RobotLeftLeg[2], RobotLeftLeg[3]);
                AddQuad(mesh, RobotRightLeg[0], RobotRightLeg[1], RobotRightLeg[2], RobotRightLeg[3]);
                break;
        }
    }

    private void DrawBeam(VertexHelper mesh)
    {
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 across = new Vector2(-direction.y, direction.x);
        Color light = new Color(0.62f, 0.71f, 0.86f);
        for (int row = 0; row < BeamDistances.Length; row++)
        {
            float distance = BeamDistances[row];
            Vector2 center = Origin + direction * distance;
            float width = 3f + distance * 0.12f;
            for (int column = 0; column < 5; column++)
            {
                float offset = (column - 2) * 0.5f;
                light.a = (1f - offset * offset) * BeamOpacity[row];
                AddVertex(mesh, center + across * (width * offset), light);
            }
        }
        AddGridTriangles(mesh, BeamDistances.Length);
    }

    private void DrawWallLight(VertexHelper mesh)
    {
        float hitX = Origin.x + (WallY(Origin.x) - Origin.y) / (Mathf.Tan(angle) - WallSlope);
        Color light = new Color(0.52f, 0.61f, 0.75f);
        for (int row = 0; row < WallDepths.Length; row++)
        {
            for (int column = 0; column < WallOffsets.Length; column++)
            {
                float x = hitX + WallOffsets[column];
                light.a = WallOpacity[column] * (row == 1 ? 0.15f : 0f);
                float clippedX = Mathf.Clamp(x, WallStart, WallEnd);
                AddVertex(mesh, new Vector2(clippedX, WallY(clippedX) + WallDepths[row]), light);
            }
        }
        AddGridTriangles(mesh, WallDepths.Length);
    }

    private float WallY(float x) => upperLeft ? 415f + (x - 340f) * WallSlope
        : 389f + (x - Origin.x) * WallSlope;

    private void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int first = mesh.currentVertCount;
        AddVertex(mesh, a, Color.white);
        AddVertex(mesh, b, Color.white);
        AddVertex(mesh, c, Color.white);
        AddVertex(mesh, d, Color.white);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private void AddVertex(VertexHelper mesh, Vector2 point, Color tint)
    {
        Rect rect = rectTransform.rect;
        Vector2 uv = new Vector2(point.x / ArtSize.x, 1f - point.y / ArtSize.y);
        Vector2 position = rect.min + Vector2.Scale(rect.size, uv);
        mesh.AddVert(position, tint, uv);
    }

    private static void AddGridTriangles(VertexHelper mesh, int rows)
    {
        for (int row = 0; row < rows - 1; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                int first = row * 5 + column;
                mesh.AddTriangle(first, first + 1, first + 5);
                mesh.AddTriangle(first + 1, first + 6, first + 5);
            }
        }
    }
}
