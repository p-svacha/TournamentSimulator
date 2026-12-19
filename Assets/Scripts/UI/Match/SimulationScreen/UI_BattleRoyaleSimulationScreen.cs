using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simulation screen for battle royale matches (solo and team).
/// <br/>Left: all participants ordered by their current match score, eliminated ones faded out. In team matches, squares show which players of a team are still alive.
/// <br/>Right: the current duel with the normal 1v1 simulation view.
/// </summary>
public class UI_BattleRoyaleSimulationScreen : UI_Screen
{
    private Match Match;
    private MatchMode_BattleRoyale Mode;

    [Header("Elements")]
    public RectTransform ParticipantContainer;
    public UI_1v1ResultDisplay DuelHeader;
    public TextMeshProUGUI ProgressTitleText;
    public TextMeshProUGUI AttributeTitleText;
    public GameObject PlayerContainer;

    [Header("Prefabs")]
    public UI_MatchPlayer MatchPlayerPrefab;

    private List<UI_BattleRoyaleParticipantRow> ParticipantRows;
    private Dictionary<Player, UI_MatchPlayer> DuelPlayerRows;

    private const float MAX_PARTICIPANT_ROW_HEIGHT = 36f;
    private const float MIN_PARTICIPANT_ROW_HEIGHT = 12f;
    private const float PARTICIPANT_ROW_SPACING = 2f;

    // Simulation
    private enum Phase { BetweenDuels, DuelRunning, RevealingRound, DuelEnded }
    private Phase CurrentPhase;
    private bool IsSimulating;
    private int SimPlayer;
    private float TimeElapsed;
    private float StepTime;

    private BattleRoyaleDuel CurrentDuel;
    private MatchRound CurrentRound;
    private Dictionary<Player, int> CurrentRoundPoints; // Round points of the players that have been revealed so far in the current round

    public void DisplayAndSimulateMatch(Match match, float stepTime)
    {
        Match = match;
        Mode = (MatchMode_BattleRoyale)match.Mode;

        InitParticipantList();
        ClearDuel();

        StepTime = stepTime;
        TimeElapsed = 0;
        CurrentPhase = Phase.BetweenDuels;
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

        int numRows = (Match.IsTeamMatch ? ((TeamMatch)Match).NumTeamParticipants : Match.NumPlayerParticipants) + 1; // +1 for title row
        float availableHeight = ParticipantContainer.rect.height;
        if (availableHeight <= 0) availableHeight = 900; // Layout not calculated yet
        float rowHeight = Mathf.Clamp((availableHeight / numRows) - PARTICIPANT_ROW_SPACING, MIN_PARTICIPANT_ROW_HEIGHT, MAX_PARTICIPANT_ROW_HEIGHT);

        TMP_FontAsset font = ProgressTitleText.font;
        ParticipantRows = new List<UI_BattleRoyaleParticipantRow>();
        UI_BattleRoyaleParticipantRow.CreateTitleRow(ParticipantContainer, Mode, rowHeight, font);
        if (Match.IsTeamMatch)
        {
            foreach (MatchParticipant_Team team in ((TeamMatch)Match).TeamParticipants)
                ParticipantRows.Add(UI_BattleRoyaleParticipantRow.CreateTeamRow(ParticipantContainer, Mode, team.Team, rowHeight, font));
        }
        else
        {
            foreach (MatchParticipant_Player player in Match.PlayerParticipants)
                ParticipantRows.Add(UI_BattleRoyaleParticipantRow.CreatePlayerRow(ParticipantContainer, Mode, player.Player, rowHeight, font));
        }

        RefreshParticipantList();
    }

    /// <summary>
    /// Updates all values in the participant list and sorts it by the current ranking.
    /// </summary>
    private void RefreshParticipantList()
    {
        List<UI_BattleRoyaleParticipantRow> orderedRows;
        if (Match.IsTeamMatch)
        {
            List<Team> ranking = ((TeamMatch)Match).GetTeamRanking().Select(t => t.Team).ToList();
            orderedRows = ParticipantRows.OrderBy(r => ranking.IndexOf(r.Team)).ToList();
        }
        else
        {
            List<Player> ranking = Match.PlayerRanking;
            orderedRows = ParticipantRows.OrderBy(r => ranking.IndexOf(r.Player)).ToList();
        }

        BattleRoyaleDuel runningDuel = (CurrentDuel != null && !CurrentDuel.IsDone) ? CurrentDuel : null;
        for (int i = 0; i < orderedRows.Count; i++)
        {
            orderedRows[i].Refresh(i, runningDuel);
            orderedRows[i].transform.SetSiblingIndex(i + 1); // Title row stays on top
        }
    }

    #endregion

    #region Duel

    private void ClearDuel()
    {
        CurrentDuel = null;
        CurrentRound = null;
        ProgressTitleText.text = MatchLocation.GetLabel(Match);
        AttributeTitleText.text = "";
        HelperFunctions.DestroyAllChildredImmediately(PlayerContainer, skipElements: 1);
        DuelPlayerRows = new Dictionary<Player, UI_MatchPlayer>();
        DuelHeader.gameObject.SetActive(false);
    }

    private void StartNextDuel()
    {
        ClearDuel();
        CurrentDuel = Mode.StartNextDuel();

        DuelHeader.gameObject.SetActive(true);
        ProgressTitleText.text = $"Duel {Mode.Duels.Count}" + LocationSuffix;
        AttributeTitleText.text = "";

        foreach (Player p in CurrentDuel.Players)
        {
            UI_MatchPlayer row = Instantiate(MatchPlayerPrefab, PlayerContainer.transform);
            row.Init(p, 0, isTeamLayout: false, MatchLocation.GetBonusSuffix(Match, p));
            Team team = Match.GetParticipant(p).Team;
            if (team != null) row.Background.color = new Color(team.Color1.r, team.Color1.g, team.Color1.b, 0.2f);
            DuelPlayerRows.Add(p, row);
        }

        DisplayDuelHeader(showRoundScores: false);
        RefreshParticipantList();
    }

    private void StartNextRound()
    {
        CurrentRound = Match.CreateNextRound();
        CurrentRoundPoints = CurrentDuel.Players.ToDictionary(p => p, p => 0);
        ProgressTitleText.text = $"Duel {Mode.Duels.Count} - Round {CurrentDuel.NumRounds + 1}/{Match.Skills.Count}" + LocationSuffix;
        AttributeTitleText.text = CurrentRound.Skill.LabelCap;
        SimPlayer = 0;
        DisplayDuelHeader(showRoundScores: true);
    }

    private void DisplayNextPlayerResult()
    {
        Player p = CurrentRound.PlayerRanking[CurrentRound.PlayerRanking.Count - SimPlayer - 1];
        PlayerMatchRound result = CurrentRound.GetPlayerResult(p);
        DuelPlayerRows[p].DisplayResult(result);
        CurrentRoundPoints[p] += result.PointsGained;
        DisplayDuelHeader(showRoundScores: true);
        SimPlayer++;
    }

    private void EndRound()
    {
        Match.ApplyRound(CurrentRound);

        foreach (KeyValuePair<Player, UI_MatchPlayer> kvp in DuelPlayerRows)
        {
            kvp.Value.HideResult();
            kvp.Value.PointsText.text = CurrentDuel.GetPoints(kvp.Key).ToString();
        }
        DisplayDuelHeader(showRoundScores: false);

        if (CurrentDuel.IsDone) OnDuelEnded();
    }

    private void OnDuelEnded()
    {
        if (CurrentDuel.IsTie)
        {
            AttributeTitleText.text = "Tie - nobody is eliminated";
        }
        else
        {
            AttributeTitleText.text = $"{CurrentDuel.Winner.Name} eliminates {CurrentDuel.Loser.Name}";
            DuelPlayerRows[CurrentDuel.Loser].NameText.color = new Color(1f, 1f, 1f, 0.35f);
        }
        RefreshParticipantList();
    }

    private string LocationSuffix => Match.Location == null ? "" : $"  <size=50%>{MatchLocation.GetLabel(Match)}</size>";

    private void DisplayDuelHeader(bool showRoundScores)
    {
        Player p1 = CurrentDuel.Player1;
        Player p2 = CurrentDuel.Player2;
        Vector2Int? roundScores = showRoundScores ? new Vector2Int(CurrentRoundPoints[p1], CurrentRoundPoints[p2]) : (Vector2Int?)null;
        DuelHeader.DisplayDuel(p1, p2, CurrentDuel.GetPoints(p1), CurrentDuel.GetPoints(p2), roundScores);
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
        if (TimeElapsed < StepTime) return;
        TimeElapsed = 0;

        switch (CurrentPhase)
        {
            case Phase.BetweenDuels:
            case Phase.DuelEnded:
                if (Match.IsSimulationOver()) EndSimulation();
                else
                {
                    StartNextDuel();
                    CurrentPhase = Phase.DuelRunning;
                }
                break;

            case Phase.DuelRunning:
                StartNextRound();
                CurrentPhase = Phase.RevealingRound;
                break;

            case Phase.RevealingRound:
                if (SimPlayer < CurrentRound.NumParticipants) DisplayNextPlayerResult();
                else
                {
                    EndRound();
                    CurrentPhase = CurrentDuel.IsDone ? Phase.DuelEnded : Phase.DuelRunning;
                }
                break;
        }
    }

    #endregion
}
