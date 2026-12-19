using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class UI_1v1TeamGameSimulationScreen : UI_Screen
{
    private TeamMatch Match;

    [Header("Elements")]
    public UI_1v1ResultDisplay MatchHeader;

    public TextMeshProUGUI ProgressTitleText;
    public TextMeshProUGUI AttributeTitleText;

    public GameObject PlayerContainer;

    [Header("Prefabs")]
    public UI_MatchPlayer MatchPlayerPrefab;
    private Dictionary<Player, UI_MatchPlayer> PlayerRows;
    private UI_MatchPlayer SpacingRow;

    // Simulation
    private bool IsSimulating;
    private int SimPlayer;
    private float TimeElapsed;
    private float StepTime;

    private MatchRound CurrentRound;
    private Dictionary<Team, int> CurrentRoundTeamScores; // Team scores of the players that have been revealed so far in the current round

    public void DisplayAndSimulateMatch(TeamMatch match, float stepTime)
    {
        Match = match;
        StartSimulation(stepTime);
    }

    private void StartSimulation(float stepTime)
    {
        StepTime = stepTime;
        IsSimulating = true;
        SimPlayer = Match.NumPlayerParticipants + 1;
        TimeElapsed = 0;

        // Init UI
        ProgressTitleText.text = MatchLocation.GetLabel(Match);
        AttributeTitleText.text = "";

        // Teams
        MatchHeader.DisplayMatch(Match, Match.TeamParticipants[0], Match.TeamParticipants[1]);

        // Team colors
        Dictionary<Team, Color> teamColors = new Dictionary<Team, Color>();
        foreach(MatchParticipant_Team team in Match.TeamParticipants)
        {
            Color c = team.Team.Color1;
            if (teamColors.Values.Any(x => ColorManager.Singleton.AreColorsSimilar(x, c))) c = team.Team.Color2;
            teamColors.Add(team.Team, c);
        }

        // Players
        HelperFunctions.DestroyAllChildredImmediately(PlayerContainer, skipElements: 1);

        PlayerRows = new Dictionary<Player, UI_MatchPlayer>();
        foreach (MatchParticipant_Player p in Match.GetPlayerRanking())
        {
            UI_MatchPlayer row = Instantiate(MatchPlayerPrefab, PlayerContainer.transform);
            row.Init(p.Player, Match.GetPlayerMatchScore(p), isTeamLayout: true, MatchLocation.GetBonusSuffix(Match, p.Player));
            Color teamColor = teamColors[p.Team];
            row.Background.color = new Color(teamColor.r, teamColor.g, teamColor.b, 0.2f);
            PlayerRows.Add(p.Player, row);
        }

        // Add an empty player row that acts as spacing between players that have finished the current round and those that haven't
        SpacingRow = Instantiate(MatchPlayerPrefab, PlayerContainer.transform);
        SpacingRow.InitEmpty();
    }

    private void EndSimulation()
    {
        IsSimulating = false;
        Match.EndSimulation();
        BaseUI.DisplayMatchOverviewScreen(Match);
    }

    void Update()
    {
        TimeElapsed += Time.deltaTime;
        if (IsSimulating && TimeElapsed >= StepTime)
        {
            TimeElapsed = 0;

            if (SimPlayer == Match.NumPlayerParticipants)
            {
                EndRound();
                SimPlayer++;
            }
            else if (SimPlayer == Match.NumPlayerParticipants + 1)
            {
                if (Match.IsSimulationOver()) EndSimulation();
                else GoToNextSkill();
            }
            else
            {
                DisplayNextPlayerResult();
            }
        }
    }

    private void DisplayNextPlayerResult()
    {
        Player p = CurrentRound.PlayerRanking[CurrentRound.PlayerRanking.Count - SimPlayer - 1];
        PlayerRows[p].DisplayResult(CurrentRound.GetPlayerResult(p));

        PlayerRows[p].transform.SetSiblingIndex(1);

        // Update team scores of the current round
        CurrentRoundTeamScores[Match.GetTeamOf(p)] += CurrentRound.GetPlayerResult(p).PointsGained;
        DisplayMatchHeader(showRoundScores: true);

        SimPlayer++;
    }

    private void EndRound()
    {
        // Save round
        Match.ApplyRound(CurrentRound);

        // Clear row texts
        foreach (MatchParticipant_Player p in Match.PlayerParticipants)
        {
            PlayerRows[p.Player].HideResult();
        }

        // Update total scores
        foreach (MatchParticipant_Player participant in Match.PlayerParticipants)
        {
            PlayerRows[participant.Player].PlusPointsText.text = Match.GetPlayerMatchScore(participant).ToString();
        }

        // Update team scores
        DisplayMatchHeader(showRoundScores: false);
    }

    private void GoToNextSkill()
    {
        // Change attribute
        CurrentRound = Match.CreateNextRound();
        ProgressTitleText.text = (Match.Rounds.Count + 1) + "/" + Match.Skills.Count + LocationSuffix;
        AttributeTitleText.text = CurrentRound.Skill.LabelCap;
        SimPlayer = 0;
        CurrentRoundTeamScores = Match.TeamParticipants.ToDictionary(t => t.Team, t => 0);
        DisplayMatchHeader(showRoundScores: true);

        // Move spacing row to top and sort by player ranking
        List<Player> playerRanking = Match.PlayerRanking;
        for (int i = 0; i < playerRanking.Count; i++) PlayerRows[playerRanking[i]].transform.SetSiblingIndex(i + 1);

        SpacingRow.transform.SetSiblingIndex(1);
    }

    private string LocationSuffix => Match.Location == null ? "" : $"  <size=50%>{MatchLocation.GetLabel(Match)}</size>";

    private void DisplayMatchHeader(bool showRoundScores)
    {
        MatchParticipant_Team team1 = Match.TeamParticipants[0];
        MatchParticipant_Team team2 = Match.TeamParticipants[1];
        Vector2Int? roundScores = showRoundScores ? new Vector2Int(CurrentRoundTeamScores[team1.Team], CurrentRoundTeamScores[team2.Team]) : (Vector2Int?)null;
        MatchHeader.DisplayMatch(Match, team1, team2, roundScores);
    }
}
