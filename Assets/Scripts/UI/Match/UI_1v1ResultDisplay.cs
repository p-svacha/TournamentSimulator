using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_1v1ResultDisplay : MonoBehaviour
{
    [Header("Elements")]
    public Image Team1Flag;
    public TextMeshProUGUI Team1NameText;
    public Image Team2Flag;
    public TextMeshProUGUI Team2NameText;
    public TextMeshProUGUI ScoreText;

    private const float RoundScoreFontSizeRatio = 0.4f;
    private const float RoundScoreSpacing = 2f;
    private TextMeshProUGUI RoundScoreText; // Created at runtime the first time round scores are shown

    public void DisplayMatch(TeamMatch m)
    {
        if (m.TeamParticipants.Count == 0) InitEmpty();
        else if (m.TeamParticipants.Count == 1) DisplayMatch(m.TeamParticipants[0]);
        else DisplayMatch(m, m.TeamParticipants[0], m.TeamParticipants[1]);
    }

    /// <param name="roundScores">If set, the scores of both teams within the currently running round are shown below the match score.</param>
    public void DisplayMatch(TeamMatch match, MatchParticipant_Team team1, MatchParticipant_Team team2, Vector2Int? roundScores = null)
    {
        Team1Flag.enabled = true;
        Team1Flag.sprite = team1.Team.FlagBig;
        Team1NameText.text = team1.Team.Name;
        Team2Flag.enabled = true;
        Team2Flag.sprite = team2.Team.FlagBig;
        Team2NameText.text = team2.Team.Name;
        ScoreText.text = (match.IsDone || match.IsRunning) ? match.GetTeamMatchScore(team1) + " : " + match.GetTeamMatchScore(team2) : " : ";
        DisplayRoundScores(roundScores);
        SetTeamTooltips(team1.Team, team2.Team);
    }

    /// <summary>
    /// Displays a duel between two players, like in a battle royale match.
    /// </summary>
    /// <param name="roundScores">If set, the scores of both players within the currently running round are shown below the duel score.</param>
    public void DisplayDuel(Player player1, Player player2, int score1, int score2, Vector2Int? roundScores = null)
    {
        Team1Flag.enabled = true;
        Team1Flag.sprite = player1.FlagBig;
        Team1NameText.text = player1.Name;
        Team2Flag.enabled = true;
        Team2Flag.sprite = player2.FlagBig;
        Team2NameText.text = player2.Name;
        ScoreText.text = score1 + " : " + score2;
        DisplayRoundScores(roundScores);
        TeamTooltipTarget.Attach(Team1NameText, null);
        TeamTooltipTarget.Attach(Team2NameText, null);
        TeamTooltipTarget.AttachNationalTeam(Team1Flag, player1);
        TeamTooltipTarget.AttachNationalTeam(Team2Flag, player2);
    }

    /// <summary>
    /// Shows the scores within the currently running round in a small text fully below the score box, or hides it if null.
    /// </summary>
    private void DisplayRoundScores(Vector2Int? roundScores)
    {
        if (!roundScores.HasValue)
        {
            if (RoundScoreText != null) RoundScoreText.gameObject.SetActive(false);
            return;
        }

        if (RoundScoreText == null) CreateRoundScoreText();
        RoundScoreText.gameObject.SetActive(true);
        RoundScoreText.text = $"{roundScores.Value.x} : {roundScores.Value.y}";
    }

    /// <summary>
    /// Clones the score text so font and style match, and anchors the clone directly below the score box (the score text's parent).
    /// </summary>
    private void CreateRoundScoreText()
    {
        RectTransform scoreBox = (RectTransform)ScoreText.transform.parent;
        RoundScoreText = Instantiate(ScoreText, scoreBox);
        RoundScoreText.gameObject.name = "RoundScore";
        RoundScoreText.raycastTarget = false;
        RoundScoreText.enableAutoSizing = false;
        RoundScoreText.fontSize = ScoreText.fontSize * RoundScoreFontSizeRatio;
        RoundScoreText.alignment = TextAlignmentOptions.Top;
        RoundScoreText.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rect = RoundScoreText.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -RoundScoreSpacing);
        rect.sizeDelta = new Vector2(0f, RoundScoreText.fontSize * 1.3f);
    }

    private void InitEmpty()
    {
        Team1Flag.enabled = false;
        Team1NameText.text = "";
        Team2Flag.enabled = false;
        Team2NameText.text = "";
        ScoreText.text = " : ";
        DisplayRoundScores(null);
        SetTeamTooltips(null, null);
    }

    public void DisplayMatch(MatchParticipant_Team team1)
    {
        Team1Flag.enabled = true;
        Team1Flag.sprite = team1.Team.FlagBig;
        Team1NameText.text = team1.Team.Name;
        Team2Flag.enabled = false;
        Team2NameText.text = "";
        ScoreText.text = ":";
        DisplayRoundScores(null);
        SetTeamTooltips(team1.Team, null);
    }

    private void SetTeamTooltips(Team team1, Team team2)
    {
        TeamTooltipTarget.Attach(Team1NameText, team1);
        TeamTooltipTarget.Attach(Team1Flag, team1);
        TeamTooltipTarget.Attach(Team2NameText, team2);
        TeamTooltipTarget.Attach(Team2Flag, team2);
    }
}
