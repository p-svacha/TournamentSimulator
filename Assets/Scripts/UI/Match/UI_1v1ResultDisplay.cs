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
        if (roundScores.HasValue) ScoreText.text += $"\n<size=40%>{roundScores.Value.x} : {roundScores.Value.y}</size>";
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
        if (roundScores.HasValue) ScoreText.text += $"\n<size=40%>{roundScores.Value.x} : {roundScores.Value.y}</size>";
        TeamTooltipTarget.Attach(Team1NameText, null);
        TeamTooltipTarget.Attach(Team2NameText, null);
        TeamTooltipTarget.AttachNationalTeam(Team1Flag, player1);
        TeamTooltipTarget.AttachNationalTeam(Team2Flag, player2);
    }

    private void InitEmpty()
    {
        Team1Flag.enabled = false;
        Team1NameText.text = "";
        Team2Flag.enabled = false;
        Team2NameText.text = "";
        ScoreText.text = " : ";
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
