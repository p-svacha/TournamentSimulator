using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Page showing everything about a single nation and its national team.
/// </summary>
public class UI_NationScreen : UI_TeamScreen
{
    [Header("Nation")]
    public GameObject RivalContainer;

    private const int MAX_RIVALS = 10;

    protected override void Refresh()
    {
        base.Refresh();
        RefreshRivals();
    }

    protected override void RefreshHeader()
    {
        Header.Init(Team.FlagBig, Team.Name, $"{Team.Country.Region} | {Team.Country.Continent}", onRename: null);
    }

    protected override void AddTeamStats()
    {
        AddStat("Active Players", Team.ActivePlayers.Count.ToString());
        AddStat("World Rank", GetRankText(Database.GetNationalTeamEloRanking(), Team));
        AddStat($"{Team.Country.Region} Rank", GetRankText(Database.GetRegionTeamRanking(Team.Country.Region).Keys.ToList(), Team));
        AddStat($"{Team.Country.Continent} Rank", GetRankText(Database.GetContinentTeamRanking(Team.Country.Continent).Keys.ToList(), Team));
        AddStat("Population", Team.Country.Population.ToString("N0"));
    }

    /// <summary>
    /// Shows all players from this nation, best ones first and retired ones at the end.
    /// </summary>
    protected override void AddPlayers()
    {
        Dictionary<Player, int> appearances = Database.GetTeamAppearances(Team);
        foreach (Player player in Database.AllPlayers.Where(p => p.Country == Team.Country).OrderBy(p => p.IsRetired).ThenByDescending(p => p.Elo))
        {
            appearances.TryGetValue(player, out int numAppearances);
            AddPlayer(player, numAppearances == 1 ? "1 match" : $"{numAppearances} matches", player.IsRetired ? "Retired" : player.Elo.ToString());
        }
    }

    protected override void AddTournamentResults()
    {
        foreach (Format_WorldCup worldCup in Database.AllTournaments.OfType<Format_WorldCup>().OrderByDescending(t => t.Season))
        {
            (string result, int rank) = worldCup.GetResult(Team);
            if (result != null) AddTournamentResult(worldCup.Season, result, rank, isActive: worldCup.Season == Database.Season);
        }
    }

    private void RefreshRivals()
    {
        HelperFunctions.DestroyAllChildredImmediately(RivalContainer);
        foreach ((Team rival, Vector3Int results) in Database.GetTeamRivals(Team, MAX_RIVALS))
        {
            int numMatches = results.x + results.y + results.z;
            Instantiate(ObjectRowPrefab, RivalContainer.transform).Init(rival, numMatches == 1 ? "1 match" : $"{numMatches} matches", $"{results.x}-{results.y}-{results.z}");
        }
    }
}
