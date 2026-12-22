using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_LeagueDashboard : UI_Dashboard
{
    [Header("Elements")]
    public UI_Leaderboard Leaderboard;
    public UI_Schedule Schedule;
    public UI_PlayerList GrandLeagueList;
    public UI_PlayerList ChallengeLeagueList;
    public UI_PlayerList OpenLeagueList;
    public Toggle TiebreakerToggle;

    [Header("Prefabs")]
    public UI_PlayerListElement PlayerListElement;

    // Current display settings
    private int Season;
    private bool IsShowingTiebreakers;

    public override string Label => "League Dashboard";

    public override void Init()
    {
        Leaderboard.Init();

        IsShowingTiebreakers = false;
        TiebreakerToggle.onValueChanged.AddListener(ShowTiebreakers);
    }

    public void ShowTiebreakers(bool value)
    {
        if (value == IsShowingTiebreakers) return;

        IsShowingTiebreakers = value;
        Refresh();
    }

    public override void Refresh(int season)
    {
        Season = season;
        Refresh();
    }

    public void Refresh()
    {
        Leaderboard.Refresh();

        UpdateSchedule(Season);

        TiebreakerToggle.isOn = IsShowingTiebreakers;
        UpdateLeagueRanking(Database.GetLeague(TournamentType.GrandLeague, Season), GrandLeagueList.ListContainer, IsShowingTiebreakers);
        UpdateLeagueRanking(Database.GetLeague(TournamentType.ChallengeLeague, Season), ChallengeLeagueList.ListContainer, IsShowingTiebreakers);
        UpdateLeagueRanking(Database.GetLeague(TournamentType.OpenLeague, Season), OpenLeagueList.ListContainer, IsShowingTiebreakers);
    }

    private void UpdateSchedule(int season)
    {
        Schedule.UpdateList(season);
    }

    private void UpdateLeagueRanking(League league, GameObject container, bool showTiebreakers)
    {
        HelperFunctions.DestroyAllChildredImmediately(container);
        int rank = 1;
        List<Player> ranking = league.Ranking;
        foreach (Player player in ranking)
        {
            UI_PlayerListElement elem = Instantiate(PlayerListElement, container.transform);

            Color backgroundColor = ColorManager.Singleton.DefaultColor;
            if (rank <= league.NumPromotions) backgroundColor = ColorManager.Singleton.AdvanceColor;
            if (rank > ranking.Count - league.NumRelegations) backgroundColor = ColorManager.Singleton.KoColor;

            elem.InitLeagueList_Player(rank, league, player, backgroundColor, showTiebreakers);
            rank++;
        }
    }
}
