using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simulation screen for battle royale matches.
/// <br/>Left: all teams with their current score, eliminated ones faded out. Squares show which players of a team are still alive. Ordered by total tournament score in tournaments with standings over all matches, otherwise by match score.
/// <br/>Right: the current engagement. A card for each participating team shows its score and players, below are the results of all rounds with a column for each team.
/// </summary>
public class UI_BattleRoyaleSimulationScreen : UI_Screen
{
    private TeamMatch Match;
    private MatchMode_BattleRoyale Mode;

    [Header("Elements")]
    public RectTransform ParticipantContainer;

    [Header("Engagement Elements")]
    public TextMeshProUGUI ProgressTitleText;
    public TextMeshProUGUI AttributeTitleText;
    public GameObject TeamPanel; // Contains the format and the cards of all teams
    public TextMeshProUGUI FormatText; // Team sizes, like "2v1"
    public GameObject TeamCardContainer;
    public GameObject RoundContainer;

    [Header("Prefabs")]
    public UI_EngagementTeamCard TeamCardPrefab;
    public UI_EngagementRoundRow RoundRowPrefab;

    private List<UI_BattleRoyaleParticipantRow> ParticipantRows;
    private Dictionary<Team, UI_EngagementTeamCard> TeamCards;
    private List<UI_EngagementRoundRow> RoundRows;
    private Format_BRCC StandingsTournament; // Set if the match counts towards tournament standings, which are then shown in the participant list

    private const float MAX_PARTICIPANT_ROW_HEIGHT = 36f;
    private const float MIN_PARTICIPANT_ROW_HEIGHT = 12f;
    private const float PARTICIPANT_ROW_SPACING = 2f;
    private const int MIN_TEAMS_FOR_SHORT_NAMES = 4; // Cards are too narrow for full player names from this amount of teams on

    // Simulation
    private enum Phase { BetweenEngagements, EngagementRunning, RevealingRound, EngagementEnded }
    private Phase CurrentPhase;
    private bool IsSimulating;
    private int SimPlayer;
    private float TimeElapsed;

    private TeamMatch CurrentEngagement;
    private MatchRound CurrentRound;
    private Dictionary<Team, int> CurrentRoundTeamScores; // Points of the players that have been revealed so far in the current round

    public void DisplayAndSimulateMatch(TeamMatch match)
    {
        Match = match;
        Mode = (MatchMode_BattleRoyale)match.Mode;
        StandingsTournament = match.Tournament is Format_BRCC brcc && brcc.Matches.Contains(match) ? brcc : null;

        InitParticipantList();
        ClearEngagement();

        TimeElapsed = 0;
        CurrentPhase = Phase.BetweenEngagements;
        IsSimulating = true;
    }

    #region Participant list

    private void InitParticipantList()
    {
        HelperFunctions.DestroyAllChildredImmediately(ParticipantContainer.gameObject);

        VerticalLayoutGroup layout = ParticipantContainer.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = ParticipantContainer.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = PARTICIPANT_ROW_SPACING;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        int numRows = Match.NumTeamParticipants + 1; // +1 for title row
        float availableHeight = ParticipantContainer.rect.height;
        if (availableHeight <= 0) availableHeight = 900; // Layout not calculated yet
        float rowHeight = Mathf.Clamp((availableHeight / numRows) - PARTICIPANT_ROW_SPACING, MIN_PARTICIPANT_ROW_HEIGHT, MAX_PARTICIPANT_ROW_HEIGHT);

        TMP_FontAsset font = ProgressTitleText.font;
        ParticipantRows = new List<UI_BattleRoyaleParticipantRow>();
        UI_BattleRoyaleParticipantRow.CreateTitleRow(ParticipantContainer, Mode, rowHeight, font, showTotalScore: StandingsTournament != null);
        foreach (MatchParticipant_Team team in Match.TeamParticipants)
            ParticipantRows.Add(UI_BattleRoyaleParticipantRow.CreateTeamRow(ParticipantContainer, Mode, team.Team, rowHeight, font, showTotalScore: StandingsTournament != null));

        RefreshParticipantList();
    }

    /// <summary>
    /// Updates all values in the participant list and sorts it by the current ranking.
    /// </summary>
    private void RefreshParticipantList()
    {
        List<UI_BattleRoyaleParticipantRow> orderedRows;
        Dictionary<Team, int> totalScores = null;
        if (StandingsTournament != null)
        {
            List<Format_BRCC.Standing> standings = StandingsTournament.GetStandings(includeRunningMatch: true);
            totalScores = standings.ToDictionary(s => s.Team, s => s.Score);
            orderedRows = ParticipantRows.OrderBy(r => standings.FindIndex(s => s.Team == r.Team)).ToList();
        }
        else
        {
            List<Team> ranking = Match.GetTeamRanking().Select(t => t.Team).ToList();
            orderedRows = ParticipantRows.OrderBy(r => ranking.IndexOf(r.Team)).ToList();
        }

        for (int i = 0; i < orderedRows.Count; i++)
        {
            orderedRows[i].Refresh(i, Mode.CurrentEngagement, totalScores == null ? 0 : totalScores[orderedRows[i].Team]);
            orderedRows[i].transform.SetSiblingIndex(i + 1); // Title row stays on top
        }
    }

    #endregion

    #region Engagement

    private void ClearEngagement()
    {
        CurrentEngagement = null;
        CurrentRound = null;
        ProgressTitleText.text = MatchLocation.GetLabel(Match); // Only visible until the first engagement starts
        AttributeTitleText.text = "";
        TeamCards = new Dictionary<Team, UI_EngagementTeamCard>();
        RoundRows = new List<UI_EngagementRoundRow>();
        HelperFunctions.DestroyAllChildredImmediately(TeamCardContainer);
        HelperFunctions.DestroyAllChildredImmediately(RoundContainer);
        SetEngagementElementsVisible(false);
    }

    private void SetEngagementElementsVisible(bool visible)
    {
        TeamPanel.SetActive(visible);
        RoundContainer.SetActive(visible);
    }

    private void StartNextEngagement()
    {
        ClearEngagement();
        CurrentEngagement = Mode.StartNextEngagement();
        List<Team> teams = CurrentEngagement.TeamParticipants.Select(t => t.Team).ToList();

        SetEngagementElementsVisible(true);
        ProgressTitleText.text = $"Engagement {Mode.Engagements.Count}";
        AttributeTitleText.text = "";
        FormatText.text = string.Join("v", teams.Select(t => CurrentEngagement.GetTeamMembersOf(t).Count));

        // Teams
        Dictionary<Team, Color> teamColors = ColorManager.Singleton.GetDistinctTeamColors(teams);
        foreach (Team team in teams)
        {
            UI_EngagementTeamCard card = Instantiate(TeamCardPrefab, TeamCardContainer.transform);
            card.Init(CurrentEngagement, team, teamColors[team], useShortPlayerNames: teams.Count >= MIN_TEAMS_FOR_SHORT_NAMES);
            TeamCards.Add(team, card);
        }

        // Rounds
        foreach (SkillDef skill in CurrentEngagement.Skills)
        {
            UI_EngagementRoundRow row = Instantiate(RoundRowPrefab, RoundContainer.transform);
            row.Init(skill, teams);
            RoundRows.Add(row);
        }

        RefreshParticipantList();
    }

    private UI_EngagementRoundRow CurrentRoundRow => RoundRows[CurrentEngagement.Rounds.Count];

    private void StartNextRound()
    {
        CurrentRound = CurrentEngagement.CreateNextRound();
        CurrentRoundTeamScores = TeamCards.Keys.ToDictionary(t => t, t => 0);
        ProgressTitleText.text = $"Engagement {Mode.Engagements.Count} - Round {CurrentEngagement.Rounds.Count + 1}/{CurrentEngagement.Skills.Count}";
        AttributeTitleText.text = CurrentRound.Skill.LabelCap;
        CurrentRoundRow.SetAsCurrent();
        SimPlayer = 0;
        DisplayTeamScores(showRoundScores: true);
    }

    private void DisplayNextPlayerResult()
    {
        Player p = CurrentRound.PlayerRanking[CurrentRound.PlayerRanking.Count - SimPlayer - 1];
        PlayerMatchRound result = CurrentRound.GetPlayerResult(p);
        Team team = CurrentEngagement.GetTeamOf(p);
        TeamCards[team].DisplayPlayerResult(result);
        CurrentRoundRow.AddResult(team, result);
        CurrentRoundTeamScores[team] += result.PointsGained;
        DisplayTeamScores(showRoundScores: true);
        SimPlayer++;
    }

    private void EndRound()
    {
        Dictionary<Team, int> teamPoints = ((MatchMode_Classic)CurrentEngagement.Mode).GetRoundTeamPoints(CurrentRound).ToDictionary(x => x.Key.Team, x => x.Value);
        CurrentRoundRow.Conclude(teamPoints);
        CurrentEngagement.ApplyRound(CurrentRound);

        foreach (UI_EngagementTeamCard card in TeamCards.Values) card.HidePlayerResults();
        DisplayTeamScores(showRoundScores: false);

        if (CurrentEngagement.IsSimulationOver()) EndEngagement();
    }

    private void DisplayTeamScores(bool showRoundScores)
    {
        foreach (KeyValuePair<Team, UI_EngagementTeamCard> kvp in TeamCards)
            kvp.Value.DisplayScore(CurrentEngagement.GetTeamMatchScore(kvp.Key), showRoundScores ? CurrentRoundTeamScores[kvp.Key] : (int?)null);
    }

    /// <summary>
    /// Concludes the current engagement and shows which teams have survived it.
    /// </summary>
    private void EndEngagement()
    {
        CurrentEngagement.EndSimulation();
        MatchMode_BattleRoyale.FightResult result = MatchMode_BattleRoyale.GetEngagementResult(CurrentEngagement);

        ProgressTitleText.text = $"Engagement {Mode.Engagements.Count}";
        if (result.EliminatedPlayers.Count == 0) AttributeTitleText.text = "Tie - nobody is eliminated";
        else if (result.Survivors.Count == 1) AttributeTitleText.text = $"{result.Survivors[0].Name} wins";
        else AttributeTitleText.text = $"{result.Survivors.Count} teams survive";

        foreach (KeyValuePair<Team, UI_EngagementTeamCard> kvp in TeamCards)
        {
            if (result.Survivors.Contains(kvp.Key)) kvp.Value.DisplaySurvived(result.PointsPerSurvivor);
            else kvp.Value.DisplayEliminated();
        }
        RefreshParticipantList();
    }

    #endregion

    #region Simulation

    private void EndSimulation()
    {
        IsSimulating = false;
        UI_SimpleTooltip.HideTooltip();
        Match.EndSimulation();
        BaseUI.DisplayMatchOverviewScreen(Match);
    }

    void Update()
    {
        if (!IsSimulating) return;

        TimeElapsed += Time.deltaTime;
        if (TimeElapsed < BaseUI.Header.SimulationSpeedControl.StepTime) return;
        TimeElapsed = 0;

        SimulateNextStep();
    }

    private void SimulateNextStep()
    {
        switch (CurrentPhase)
        {
            case Phase.BetweenEngagements:
            case Phase.EngagementEnded:
                if (Match.IsSimulationOver()) EndSimulation();
                else
                {
                    StartNextEngagement();
                    CurrentPhase = Phase.EngagementRunning;
                }
                break;

            case Phase.EngagementRunning:
                StartNextRound();
                CurrentPhase = Phase.RevealingRound;
                break;

            case Phase.RevealingRound:
                if (SimPlayer < CurrentRound.NumParticipants) DisplayNextPlayerResult();
                else
                {
                    EndRound();
                    CurrentPhase = CurrentEngagement.IsDone ? Phase.EngagementEnded : Phase.EngagementRunning;
                }
                break;
        }
    }

    #endregion
}
