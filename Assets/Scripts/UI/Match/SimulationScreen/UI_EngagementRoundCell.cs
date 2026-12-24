using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// The result of a team in a single round of a battle royale engagement: the scores of its players and the team points it got.
/// </summary>
public class UI_EngagementRoundCell : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI ScoresText;
    public TextMeshProUGUI PointsText;

    [Header("Colors")]
    public Color CurrentColor = Color.white;
    public Color PlayedColor = new Color(0.75f, 0.75f, 0.75f);
    public Color WinnerColor = new Color(1f, 0.8f, 0.2f);
    public Color MistakeColor = Color.red;

    private List<PlayerMatchRound> Results = new List<PlayerMatchRound>();

    public void Init()
    {
        ScoresText.text = "";
        ScoresText.color = CurrentColor;
        PointsText.text = "";
    }

    /// <summary>
    /// Adds the score of a player, best scores first.
    /// </summary>
    public void AddResult(PlayerMatchRound result)
    {
        Results.Add(result);
        ScoresText.text = string.Join("   ", Results.OrderByDescending(r => r.Score).Select(GetScoreText));
    }

    private string GetScoreText(PlayerMatchRound result)
    {
        if (!result.Modifiers.Contains(Player.MISTAKE_MODIFIER)) return result.Score.ToString();
        return $"<color=#{ColorUtility.ToHtmlStringRGB(MistakeColor)}>{result.Score}</color>";
    }

    public void Conclude(int teamPoints, bool isWinner)
    {
        ScoresText.color = isWinner ? WinnerColor : PlayedColor;
        PointsText.color = isWinner ? WinnerColor : PlayedColor;
        PointsText.text = "+" + teamPoints;
    }
}
