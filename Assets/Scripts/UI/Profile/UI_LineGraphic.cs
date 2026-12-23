using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws a line through a list of points together with horizontal and vertical grid lines, all as a single mesh.
/// <br/>All positions are normalized (0-1) within the rect of this element.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UI_LineGraphic : MaskableGraphic
{
    [Header("Style")]
    public float LineWidth = 2.5f;
    public float GridLineWidth = 1f;
    public Color GridColor = new Color(0.33f, 0.33f, 0.33f);

    [Header("Content (example content in the editor, replaced at runtime)")]
    public List<Vector2> Points = new List<Vector2>();
    public List<float> HorizontalGridLines = new List<float>();
    public List<float> VerticalGridLines = new List<float>();

    public void SetContent(List<Vector2> points, List<float> horizontalGridLines, List<float> verticalGridLines)
    {
        Points = points;
        HorizontalGridLines = horizontalGridLines;
        VerticalGridLines = verticalGridLines;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();

        foreach (float y in HorizontalGridLines) AddLine(vh, ToLocal(rect, new Vector2(0, y)), ToLocal(rect, new Vector2(1, y)), GridLineWidth, GridColor);
        foreach (float x in VerticalGridLines) AddLine(vh, ToLocal(rect, new Vector2(x, 0)), ToLocal(rect, new Vector2(x, 1)), GridLineWidth, GridColor);

        for (int i = 1; i < Points.Count; i++)
        {
            Vector2 from = ToLocal(rect, Points[i - 1]);
            Vector2 to = ToLocal(rect, Points[i]);
            Vector2 overlap = (to - from).normalized * LineWidth * 0.25f; // Closes the gaps at the corners between segments
            AddLine(vh, from - overlap, to + overlap, LineWidth, color);
        }
    }

    private static Vector2 ToLocal(Rect rect, Vector2 normalized) => new Vector2(rect.xMin + normalized.x * rect.width, rect.yMin + normalized.y * rect.height);

    private static void AddLine(VertexHelper vh, Vector2 from, Vector2 to, float width, Color32 color)
    {
        Vector2 dir = (to - from).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * width * 0.5f;

        int start = vh.currentVertCount;
        vh.AddVert(from - normal, color, Vector2.zero);
        vh.AddVert(from + normal, color, Vector2.zero);
        vh.AddVert(to + normal, color, Vector2.zero);
        vh.AddVert(to - normal, color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
