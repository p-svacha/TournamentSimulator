using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Page showing everything about a single club.
/// </summary>
public class UI_ClubScreen : UI_TeamScreen
{
    [Header("Club")]
    public GameObject PlayerHistoryContainer;

    private const int MAX_ACRONYM_LENGTH = 5;

    protected override void Refresh()
    {
        base.Refresh();
        RefreshPlayerHistory();
    }

    protected override void RefreshHeader()
    {
        Header.Init(Team.Logo, Team.Name, $"[{Team.Acronym}] | {Team.ClubBaseLocationLabel}", OpenRenamePopup);
    }

    private void OpenRenamePopup()
    {
        BaseUI.Popup.ShowRenamePopup("Rename Club", "Name", Team.Name, "Acronym", Team.Acronym, (name, acronym) =>
        {
            List<Team> otherClubs = Database.GetClubs().Where(c => c != Team).ToList();
            if (otherClubs.Any(c => string.Equals(c.Name, name, System.StringComparison.OrdinalIgnoreCase))) return "Another club already has this name.";
            if (acronym.Length > MAX_ACRONYM_LENGTH) return $"The acronym can't be longer than {MAX_ACRONYM_LENGTH}.";
            if (otherClubs.Any(c => string.Equals(c.Acronym, acronym, System.StringComparison.OrdinalIgnoreCase))) return "Another club already has this acronym.";

            Team.RenameClub(name, acronym);
            RefreshHeader();
            return null;
        });
    }

    protected override void AddTeamStats()
    {
        AddStat("Club Rank", GetRankText(Database.GetClubEloRanking(), Team));
        AddStat("Based in", Team.ClubBaseLocationLabel);
        AddStat("Local Player Bias", Team.ClubBaseType == ClubBaseType.World ? "-" : $"{Mathf.RoundToInt(Team.ClubLocationBias * 100)}%");
        AddStat("Average Player Elo", Team.GetAveragePlayerElo().ToString());
    }

    protected override void AddPlayers()
    {
        foreach (Player player in Team.Players.OrderByDescending(p => p.Elo)) AddPlayer(player, $"until S{player.ClubContractEndSeason}", player.Elo.ToString());
    }

    protected override void AddTournamentResults()
    {
        foreach (Format_BRCC brcc in Database.AllTournaments.OfType<Format_BRCC>().Where(t => t.Teams.Contains(Team)).OrderByDescending(t => t.Season))
        {
            int rank = brcc.GetStandings().FindIndex(s => s.Team == Team) + 1;
            bool hasStarted = brcc.Matches.Any(m => m.IsDone);
            AddTournamentResult(brcc.Season, hasStarted ? $"{rank} / {brcc.Teams.Count}" : "Not started", brcc.IsDone ? rank : 0, isActive: brcc.Season == Database.Season);
        }
    }

    /// <summary>
    /// Shows everyone who has ever played for this club, with one row for each uninterrupted stay.
    /// </summary>
    private void RefreshPlayerHistory()
    {
        HelperFunctions.DestroyAllChildredImmediately(PlayerHistoryContainer);
        foreach ((Player player, _, int start, int end) in GetClubStays(Database.GetContracts(Team)).OrderByDescending(s => s.end).ThenByDescending(s => s.start))
        {
            UI_ProfileHistoryRow row = Instantiate(HistoryRowPrefab, PlayerHistoryContainer.transform);
            row.Init(start, end, player.FlagBig, player.Name, "", isActive: player.Club == Team && end == player.ClubContractEndSeason);
            row.gameObject.AddComponent<PlayerTooltipTarget>().Init(player);
            ClickTarget.Attach(row.GetComponent<Image>(), () => BaseUI.DisplayPlayer(player));
        }
    }
}
