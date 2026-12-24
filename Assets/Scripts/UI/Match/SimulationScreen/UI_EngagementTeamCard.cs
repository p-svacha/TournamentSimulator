using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Card of a team that takes part in a battle royale engagement: logo, name, score and a chip for each participating player.
/// </summary>
public class UI_EngagementTeamCard : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public Image Logo;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI RoundScoreText; // Sum of the player points in the current round
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI StatusText; // Outcome of the engagement
    public GameObject PlayerContainer;

    [Header("Prefabs")]
    public UI_EngagementPlayer PlayerPrefab;

    [Header("Colors")]
    public Color BaseColor = new Color(0.1725f, 0.1725f, 0.1725f); // Backgrounds are a blend of this and the team color
    public Color EliminatedColor = new Color(0.2f, 0.2f, 0.2f);
    public Color EliminatedPlayerColor = new Color(0.23f, 0.23f, 0.23f);
    public Color EliminatedTextColor = new Color(0.55f, 0.55f, 0.55f);
    public Color EliminatedLogoColor = new Color(0.4f, 0.4f, 0.4f);
    public Color SurvivedTextColor = new Color(1f, 0.8f, 0.2f);

    private const float CARD_COLOR_STRENGTH = 0.4f;
    private const float PLAYER_COLOR_STRENGTH = 0.18f;

    private Dictionary<Player, UI_EngagementPlayer> PlayerChips;

    public void Init(TeamMatch engagement, Team team, Color teamColor, bool useShortPlayerNames)
    {
        Background.color = Color.Lerp(BaseColor, teamColor, CARD_COLOR_STRENGTH);
        Logo.sprite = team.FlagBig;
        NameText.text = team.Name;
        StatusText.text = "";
        TeamTooltipTarget.Attach(Logo, team);
        TeamTooltipTarget.Attach(NameText, team);
        DisplayScore(0, roundScore: null);

        HelperFunctions.DestroyAllChildredImmediately(PlayerContainer);
        PlayerChips = new Dictionary<Player, UI_EngagementPlayer>();
        foreach (Player player in engagement.GetTeamMembersOf(team))
        {
            UI_EngagementPlayer chip = Instantiate(PlayerPrefab, PlayerContainer.transform);
            chip.Init(engagement, player, Color.Lerp(BaseColor, teamColor, PLAYER_COLOR_STRENGTH), useShortPlayerNames);
            PlayerChips.Add(player, chip);
        }
    }

    /// <param name="roundScore">Points the players have made in the current round, or null if no round is running.</param>
    public void DisplayScore(int score, int? roundScore)
    {
        ScoreText.text = score.ToString();
        RoundScoreText.text = roundScore.HasValue ? "+" + roundScore.Value : "";
    }

    public void DisplayPlayerResult(PlayerMatchRound result) => PlayerChips[result.Player].DisplayResult(result);

    public void HidePlayerResults()
    {
        foreach (UI_EngagementPlayer chip in PlayerChips.Values) chip.HideResult();
    }

    /// <summary>
    /// Shows that the team has won the engagement (or tied for the win).
    /// </summary>
    public void DisplaySurvived(int eliminationPoints)
    {
        StatusText.color = SurvivedTextColor;
        StatusText.text = eliminationPoints == 0 ? "Survived" : $"+{eliminationPoints} {(eliminationPoints == 1 ? "elimination" : "eliminations")}";
    }

    public void DisplayEliminated()
    {
        Background.color = EliminatedColor;
        Logo.color = EliminatedLogoColor;
        StatusText.color = EliminatedTextColor;
        StatusText.text = "Eliminated";
        foreach (TextMeshProUGUI text in new[] { ScoreText, NameText }) text.color = EliminatedTextColor;
        foreach (UI_EngagementPlayer chip in PlayerChips.Values) chip.SetEliminated(EliminatedPlayerColor);
    }
}
