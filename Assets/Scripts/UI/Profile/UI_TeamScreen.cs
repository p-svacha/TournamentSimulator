using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Base for the pages showing everything about a team (nation or club).
/// </summary>
public abstract class UI_TeamScreen : UI_ProfileScreen
{
    [Header("Team")]
    public GameObject PlayerContainer;
    [Tooltip("Contains one row per season with the result in the main tournament of this type of team.")]
    public GameObject TournamentContainer;
    public UI_ProfileObjectRow ObjectRowPrefab;

    protected Team Team { get; private set; }

    public void DisplayTeam(Team team, bool showHistory)
    {
        Team = team;
        Show(showHistory);
    }

    protected override void Refresh()
    {
        List<TeamMatch> matches = Team.GetCompletedMatches();
        List<EloGraphPoint> eloHistory = matches.Select(m => CreateEloPoint(m.GetParticipant(Team).EloBeforeMatch, m)).ToList();
        if (matches.Count > 0) eloHistory.Add(new EloGraphPoint(Team.Elo, matches.Last().Season, "Current"));

        RefreshHeader();

        HelperFunctions.DestroyAllChildredImmediately(StatContainer);
        AddStat("Elo", Team.Elo.ToString());
        AddStat("Peak Elo", GetPeakElo(eloHistory, Team.Elo).ToString());
        AddStat("Matches", matches.Count.ToString());
        AddTeamStats();

        HelperFunctions.DestroyAllChildredImmediately(PlayerContainer);
        AddPlayers();
        RefreshMedals(Database.GetTeamMedalInfos(Team));

        EloGraph.Init(eloHistory);
        HelperFunctions.DestroyAllChildredImmediately(TournamentContainer);
        AddTournamentResults();

        HelperFunctions.DestroyAllChildredImmediately(MatchContainer);
        foreach (TeamMatch match in Enumerable.Reverse(matches).Take(NUM_RECENT_MATCHES)) Instantiate(MatchRowPrefab, MatchContainer.transform).Init(match, Team);
    }

    protected abstract void RefreshHeader();
    protected abstract void AddTeamStats();
    protected abstract void AddPlayers();
    protected abstract void AddTournamentResults();

    protected void AddPlayer(Player player, string value1, string value2)
    {
        Instantiate(ObjectRowPrefab, PlayerContainer.transform).Init(player, value1, value2);
    }

    /// <summary>
    /// Adds the result of a season, with a medal if the rank (starting at 1) is good enough. A rank of 0 means that there is no final rank.
    /// </summary>
    protected void AddTournamentResult(int season, string result, int rank, bool isActive)
    {
        Sprite medal = rank switch
        {
            1 => ResourceManager.LoadSprite("Icons/medal_gold"),
            2 => ResourceManager.LoadSprite("Icons/medal_silver"),
            3 => ResourceManager.LoadSprite("Icons/medal_bronze"),
            _ => null
        };
        Instantiate(HistoryRowPrefab, TournamentContainer.transform).Init(season, season, medal, result, "", isActive);
    }
}
