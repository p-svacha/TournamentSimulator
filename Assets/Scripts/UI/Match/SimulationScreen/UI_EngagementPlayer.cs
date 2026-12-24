using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chip of a player within the team card of a battle royale engagement. Shows the result of the player in the current round.
/// </summary>
public class UI_EngagementPlayer : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public Image FlagIcon;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI PointsText;
    public TextMeshProUGUI ScoreText;

    [Header("Colors")]
    public Color EliminatedTextColor = new Color(0.55f, 0.55f, 0.55f);
    public Color MistakeColor = Color.red;

    /// <param name="useShortName">If true, only the last name is shown to save space.</param>
    public void Init(Match match, Player player, Color backgroundColor, bool useShortName)
    {
        Background.color = backgroundColor;
        FlagIcon.sprite = player.FlagBig;
        NameText.text = (useShortName ? player.LastName : player.Name) + MatchLocation.GetBonusSuffix(match, player);
        HideResult();

        GetComponent<PlayerTooltipTarget>().Init(player);
        TeamTooltipTarget.AttachNationalTeam(FlagIcon, player);
    }

    public void DisplayResult(PlayerMatchRound result)
    {
        ScoreText.text = result.Score.ToString();
        ScoreText.color = result.Modifiers.Contains(Player.MISTAKE_MODIFIER) ? MistakeColor : Color.white;
        PointsText.text = "+" + result.PointsGained;
    }

    public void HideResult()
    {
        ScoreText.text = "";
        PointsText.text = "";
    }

    public void SetEliminated(Color backgroundColor)
    {
        Background.color = backgroundColor;
        NameText.color = EliminatedTextColor;
    }
}
