using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// Graph showing the development of an elo rating. The x axis goes by match (all matches have the same distance), with labels where a new season starts.
/// <br/>The first child of each label container is used as template, the others are example content and get removed.
/// </summary>
public class UI_EloGraph : MonoBehaviour
{
    [Header("Elements")]
    public UI_LineGraphic Graphic;
    public SimpleTooltipTarget Tooltip;
    public RectTransform SeasonLabelContainer;
    public RectTransform EloLabelContainer;
    [Tooltip("Shown instead of the graph if there are no matches.")]
    public TextMeshProUGUI NoDataText;

    private const int MAX_ELO_LABELS = 6;
    private const float MIN_SEASON_LABEL_DISTANCE = 32f; // Labels that would be closer than this to the previous one are skipped
    private static readonly int[] ELO_STEPS = { 10, 20, 50, 100, 200, 500, 1000, 2000, 5000 };

    private List<EloGraphPoint> Points;

    /// <summary>
    /// Shows the given points, which need to be in chronological order.
    /// </summary>
    public void Init(List<EloGraphPoint> points)
    {
        Points = points;
        bool hasData = points.Count > 1;
        NoDataText.gameObject.SetActive(!hasData);
        Graphic.gameObject.SetActive(hasData);
        SeasonLabelContainer.gameObject.SetActive(hasData);
        EloLabelContainer.gameObject.SetActive(hasData);
        if (!hasData) return;

        // Elo axis: a multiple of the smallest step that doesn't need too many labels
        int min = points.Min(p => p.Elo);
        int max = points.Max(p => p.Elo);
        int step = ELO_STEPS.First(s => s == ELO_STEPS.Last() || Mathf.CeilToInt(max / (float)s) - Mathf.FloorToInt(min / (float)s) < MAX_ELO_LABELS);
        int axisMin = Mathf.FloorToInt(min / (float)step) * step;
        int axisMax = Mathf.CeilToInt(max / (float)step) * step;
        if (axisMin == axisMax) axisMax += step;

        List<float> eloLines = new List<float>();
        List<string> eloLabels = new List<string>();
        for (int elo = axisMin; elo <= axisMax; elo += step)
        {
            eloLines.Add(Mathf.InverseLerp(axisMin, axisMax, elo));
            eloLabels.Add(elo.ToString());
        }
        ShowLabels(EloLabelContainer, eloLines.Select(y => new Vector2(0, y)).ToList(), eloLabels);

        // Match axis: a line at the first match of each season
        List<float> seasonLines = new List<float>();
        List<Vector2> seasonLabelPositions = new List<Vector2>();
        List<string> seasonLabels = new List<string>();
        float width = SeasonLabelContainer.rect.width;
        for (int i = 0; i < points.Count; i++)
        {
            if (i > 0 && points[i].Season == points[i - 1].Season) continue;

            float x = GetX(i);
            seasonLines.Add(x);
            if (seasonLabelPositions.Count > 0 && (x - seasonLabelPositions.Last().x) * width < MIN_SEASON_LABEL_DISTANCE) continue;
            seasonLabelPositions.Add(new Vector2(x, 0));
            seasonLabels.Add($"S{points[i].Season}");
        }
        ShowLabels(SeasonLabelContainer, seasonLabelPositions, seasonLabels);

        Graphic.SetContent(points.Select((p, i) => new Vector2(GetX(i), Mathf.InverseLerp(axisMin, axisMax, p.Elo))).ToList(), eloLines, seasonLines);
        Tooltip.Init(GetTooltipText);
    }

    private float GetX(int index) => index / (float)(Points.Count - 1);

    /// <summary>
    /// Shows a label at each of the given positions, which are normalized (0-1) within the container.
    /// </summary>
    private void ShowLabels(RectTransform container, List<Vector2> positions, List<string> texts)
    {
        HelperFunctions.DestroyAllChildredImmediately(container.gameObject, skipElements: 1);
        TextMeshProUGUI template = container.GetChild(0).GetComponent<TextMeshProUGUI>();

        for (int i = 0; i < positions.Count; i++)
        {
            TextMeshProUGUI label = i == 0 ? template : Instantiate(template, container);
            label.text = texts[i];

            // Only the anchor on the axis of the container is set, so the offset to the graph can be changed in the prefab
            RectTransform rect = label.rectTransform;
            bool isVertical = container == EloLabelContainer;
            rect.anchorMin = isVertical ? new Vector2(rect.anchorMin.x, positions[i].y) : new Vector2(positions[i].x, rect.anchorMin.y);
            rect.anchorMax = isVertical ? new Vector2(rect.anchorMax.x, positions[i].y) : new Vector2(positions[i].x, rect.anchorMax.y);
        }
    }

    /// <summary>
    /// Returns the elo and match of the point closest to the mouse.
    /// </summary>
    private string GetTooltipText()
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Graphic.rectTransform, Input.mousePosition, null, out Vector2 localPosition);
        float x = Mathf.InverseLerp(Graphic.rectTransform.rect.xMin, Graphic.rectTransform.rect.xMax, localPosition.x);
        EloGraphPoint point = Points[Mathf.RoundToInt(x * (Points.Count - 1))];
        return $"<b>{point.Elo}</b>\n{point.Label}";
    }
}
