using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A team within a row of the engagement list, with its score in that engagement.
/// </summary>
public class UI_EngagementRowTeam : MonoBehaviour
{
    [Header("Elements")]
    public Image Logo;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI EliminationsText;

    [Header("Colors")]
    public Color SurvivedColor = Color.white;
    public Color EliminatedColor = new Color(0.55f, 0.55f, 0.55f);

    public void Init(Team team, int score, bool hasSurvived, int eliminationPoints)
    {
        Logo.sprite = team.FlagBig;
        NameText.text = team.Name;
        ScoreText.text = score.ToString();
        EliminationsText.text = eliminationPoints > 0 ? "+" + eliminationPoints : "";
        NameText.color = hasSurvived ? SurvivedColor : EliminatedColor;
        ScoreText.color = hasSurvived ? SurvivedColor : EliminatedColor;
    }
}
