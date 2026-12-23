using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row on a profile page summarizing a completed match. Clicking it opens the overview of the match.
/// </summary>
public class UI_ProfileMatchRow : MonoBehaviour
{
    [Header("Elements")]
    public TextMeshProUGUI DateText;
    public TextMeshProUGUI MatchText;
    public TextMeshProUGUI ResultText;
    public TextMeshProUGUI EloChangeText;

    /// <summary>
    /// Shows the result of a player. In team matches the rank is the one of their team.
    /// </summary>
    public void Init(Match match, Player player)
    {
        int rank;
        if (match is TeamMatch teamMatch)
        {
            Team team = teamMatch.GetTeamOf(player);
            rank = teamMatch.GetTeamRanking().FindIndex(p => p.Team == team) + 1;
        }
        else rank = match.PlayerRanking.IndexOf(player) + 1;

        Init(match, match.Name, $"{rank} / {match.NumParticipants}", match.GetParticipant(player).EloChange);
    }

    /// <summary>
    /// Shows the result of a team. In 1v1 matches this is the opponent and score, otherwise the rank.
    /// </summary>
    public void Init(TeamMatch match, Team team)
    {
        MatchParticipant_Team participant = match.GetParticipant(team);
        int eloChange = participant.EloAfterMatch - participant.EloBeforeMatch;

        if (match.NumTeamParticipants == 2)
        {
            Team opponent = match.GetOpponent(team).Team;
            Init(match, $"{match.Name} vs {opponent.Name}", $"{match.GetTeamMatchScore(team)} : {match.GetTeamMatchScore(opponent)}", eloChange);
        }
        else Init(match, match.Name, $"{match.GetTeamRanking().IndexOf(participant) + 1} / {match.NumParticipants}", eloChange);
    }

    private void Init(Match match, string matchText, string result, int eloChange)
    {
        ClickTarget.Attach(GetComponent<Image>(), () => UI_Base.Instance.DisplayMatchFromProfile(match));

        DateText.text = match.DateString;
        MatchText.text = $"{match.Tournament.Name} | {matchText}";
        ResultText.text = result;

        EloChangeText.text = eloChange > 0 ? $"+{eloChange}" : eloChange.ToString();
        EloChangeText.color = eloChange == 0 ? Color.white : (eloChange > 0 ? ColorManager.Singleton.GreenTextColor : ColorManager.Singleton.RedTextColor);
    }
}
