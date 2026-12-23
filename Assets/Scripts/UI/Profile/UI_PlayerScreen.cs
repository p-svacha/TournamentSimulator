using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Page showing everything about a single player.
/// </summary>
public class UI_PlayerScreen : UI_ProfileScreen
{
    [Header("Player")]
    public GameObject SkillContainer;
    public GameObject LeagueContainer;
    public GameObject ClubContainer;
    public UI_SkillRow SkillRowPrefab;

    public Player Player { get; private set; }

    public void DisplayPlayer(Player player, bool showHistory)
    {
        Player = player;
        Show(showHistory);
    }

    protected override void Refresh()
    {
        List<Match> matches = Player.GetCompletedMatches();
        List<EloGraphPoint> eloHistory = GetEloHistory(matches);

        RefreshHeader();

        RefreshStats(matches, eloHistory);
        RefreshSkills();
        RefreshMedals(Database.GetPlayerMedals(Player));

        EloGraph.Init(eloHistory);
        RefreshLeagues();
        RefreshClubs();
        RefreshMatches(matches);
    }

    private void RefreshHeader()
    {
        string subtitle = Player.IsRetired ? $"{Player.Country.Name} | Retired" : Player.Country.Name;
        Header.Init(Player.FlagBig, Player.Name, subtitle, OpenRenamePopup);
        TeamTooltipTarget.AttachNationalTeam(Header.Icon, Player);
    }

    private void OpenRenamePopup()
    {
        BaseUI.Popup.ShowRenamePopup("Rename Player", "First Name", Player.FirstName, "Last Name", Player.LastName, (firstName, lastName) =>
        {
            Player.Rename(firstName, lastName);
            RefreshHeader();
            return null;
        });
    }

    #region Overview

    private void RefreshStats(List<Match> matches, List<EloGraphPoint> eloHistory)
    {
        HelperFunctions.DestroyAllChildredImmediately(StatContainer);

        AddTeamStat("Nation", Player.Country.Name, Database.GetNationalTeam(Player.Country));
        AddStat("Elo", Player.Elo.ToString());
        AddStat("Peak Elo", GetPeakElo(eloHistory, Player.Elo).ToString());
        AddStat("Age", Player.Age.ToString());
        AddStat("Matches", matches.Count.ToString());

        League league = Player.League;
        AddStat("League", league == null ? "-" : $"{league.Name} (#{Player.LeagueRank}, {Player.CurrentLeaguePoints} points)", league == null ? null : league.Icon, Player.LeagueColor);

        Team club = Player.Club;
        if (club == null) AddStat("Club", "-");
        else AddTeamStat("Club", $"{club.Name} (until S{Player.ClubContractEndSeason})", club);

        AddStat("World Rank", GetRankText(Database.GetPlayerEloRanking(), Player));
        AddStat($"{Player.Country.Name} Rank", GetRankText(Database.GetCountryRanking(Player.Country.Name).Keys.ToList(), Player));
        AddStat($"{Player.Country.Region} Rank", GetRankText(Database.GetRegionPlayerRanking(Player.Country.Region).Keys.ToList(), Player));
        AddStat($"{Player.Country.Continent} Rank", GetRankText(Database.GetContinentPlayerRanking(Player.Country.Continent).Keys.ToList(), Player));
    }

    private void RefreshSkills()
    {
        HelperFunctions.DestroyAllChildredImmediately(SkillContainer);

        bool darkBackground = true;
        foreach (SkillDef skillDef in SkillDefs.DefaultTournamentSkills.Concat(DefDatabase<MatchModifierDef>.AllDefs.SelectMany(m => m.Skills)).Distinct())
        {
            UI_SkillRow row = Instantiate(SkillRowPrefab, SkillContainer.transform);
            row.Init(Player, Player.Skills[skillDef], darkBackground ? ColorManager.Singleton.TableListDarkColor : ColorManager.Singleton.TableListLightColor);
            row.LabelText.text = skillDef.LabelCap; // There is enough space for the full name here
            darkBackground = !darkBackground;
        }
    }

    #endregion

    #region History

    /// <summary>
    /// Returns the elo before each match, followed by the current elo.
    /// </summary>
    private List<EloGraphPoint> GetEloHistory(List<Match> matches)
    {
        List<EloGraphPoint> points = matches.Select(m => CreateEloPoint(m.GetParticipant(Player).EloBeforeMatch, m)).ToList();
        if (points.Count > 0) points.Add(new EloGraphPoint(Player.Elo, matches.Last().Season, "Current"));
        return points;
    }

    private void RefreshLeagues()
    {
        HelperFunctions.DestroyAllChildredImmediately(LeagueContainer);

        foreach (League league in Database.AllLeagues.Where(l => l.Standings.ContainsKey(Player)).OrderByDescending(l => l.Season))
        {
            UI_ProfileHistoryRow row = Instantiate(HistoryRowPrefab, LeagueContainer.transform);
            row.Init(league.Season, league.Season, league.Icon, league.Name, $"{league.GetRankOf(Player)} / {league.Standings.Count}", isActive: league.Season == Database.Season);
            row.Icon.color = league.Color;
        }
    }

    /// <summary>
    /// Shows one row for each uninterrupted time at a club.
    /// </summary>
    private void RefreshClubs()
    {
        HelperFunctions.DestroyAllChildredImmediately(ClubContainer);

        foreach ((_, Team club, int start, int end) in Enumerable.Reverse(GetClubStays(Player.GetContracts())))
        {
            UI_ProfileHistoryRow row = Instantiate(HistoryRowPrefab, ClubContainer.transform);
            row.Init(start, end, club.Logo, club.Name, "", isActive: club == Player.Club && end == Player.ClubContractEndSeason);
            TeamTooltipTarget.Attach(row.Icon, club);
            ClickTarget.Attach(row.GetComponent<UnityEngine.UI.Image>(), () => BaseUI.DisplayTeam(club));
        }
    }

    private void RefreshMatches(List<Match> matches)
    {
        HelperFunctions.DestroyAllChildredImmediately(MatchContainer);
        foreach (Match match in Enumerable.Reverse(matches).Take(NUM_RECENT_MATCHES)) Instantiate(MatchRowPrefab, MatchContainer.transform).Init(match, Player);
    }

    #endregion
}
