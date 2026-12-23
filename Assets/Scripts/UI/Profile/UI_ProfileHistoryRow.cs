using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row in a history list on a profile page, covering one or more seasons (like "S1 - S3 | Mohawks").
/// </summary>
public class UI_ProfileHistoryRow : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI SeasonText;
    public Image Icon;
    public TextMeshProUGUI LabelText;
    public TextMeshProUGUI ValueText;

    [Header("Colors")]
    public Color DefaultTextColor = Color.white;
    [Tooltip("Text color of the entry that is currently active.")]
    public Color ActiveTextColor = new Color(1f, 0.87f, 0.45f);

    public void Init(int startSeason, int endSeason, Sprite icon, string label, string value, bool isActive)
    {
        SeasonText.text = startSeason == endSeason ? $"S{startSeason}" : $"S{startSeason} - S{endSeason}";
        Icon.sprite = icon;
        Icon.enabled = icon != null; // Keeps its space so the labels stay aligned
        LabelText.text = label;
        ValueText.text = value;

        Color color = isActive ? ActiveTextColor : DefaultTextColor;
        SeasonText.color = color;
        LabelText.color = color;
        ValueText.color = color;
    }
}
