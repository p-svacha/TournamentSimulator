using TMPro;
using UnityEngine;

/// <summary>
/// A row in the round list of a battle royale duel. Shows the skill of the round in the center and the score of each player on their side.
/// </summary>
public class UI_DuelRoundRow : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI SkillText;
    public TextMeshProUGUI Player1ScoreText;
    public TextMeshProUGUI Player2ScoreText;

    [Header("Colors")]
    public Color UpcomingColor = new Color(0.45f, 0.45f, 0.45f);
    public Color PlayedColor = new Color(0.75f, 0.75f, 0.75f);
    public Color CurrentColor = Color.white;
    public Color WinnerColor = new Color(1f, 0.8f, 0.2f);

    public void Init(SkillDef skill)
    {
        SkillText.text = skill.LabelCap;
        SkillText.color = UpcomingColor;
        foreach (TextMeshProUGUI text in new[] { Player1ScoreText, Player2ScoreText })
        {
            text.text = "";
            text.color = CurrentColor;
        }
    }

    /// <summary>
    /// Highlights this row as the round that is currently being played.
    /// </summary>
    public void SetAsCurrent() => SkillText.color = CurrentColor;

    public void ShowScore(bool isPlayer1, PlayerMatchRound result)
    {
        (isPlayer1 ? Player1ScoreText : Player2ScoreText).text = result.Score.ToString();
    }

    /// <summary>
    /// Marks the round as played and highlights the score of the player that won it.
    /// </summary>
    public void Conclude(PlayerMatchRound result1, PlayerMatchRound result2)
    {
        SkillText.color = PlayedColor;
        Player1ScoreText.color = result1.PointsGained > result2.PointsGained ? WinnerColor : PlayedColor;
        Player2ScoreText.color = result2.PointsGained > result1.PointsGained ? WinnerColor : PlayedColor;
    }
}
