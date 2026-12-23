using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Format_WorldCup : Tournament
{
    private static int POINTS_FOR_WIN = 3;
    private static int POINTS_FOR_DRAW = 1;
    private static int POINTS_FOR_LOSS = 0;

    private static int START_QUARTER = 4;
    private static int START_DAY = 6;

    private List<int> TeamPointDistribution = new List<int>() { 1, 0 };

    private const int NUM_GROUPS = 4;
    private const int NUM_TEAMS_PER_GROUP = 4;
    private const int NUM_PARTICIPATING_TEAMS = NUM_GROUPS * NUM_TEAMS_PER_GROUP;

    // The group stage takes place in the country of last edition's runner-up, the playoffs (= tournament location) in the country of last edition's winner.
    // Only needed while creating the matches, afterwards each match knows its own location.
    private Country GroupStageLocation;

    // Continental qualification
    private const int NUM_SLOTS_PER_CONTINENT = Format_WorldCupQualifier.NUM_QUALIFIED_TEAMS;

    /// <summary>
    /// The continental qualifiers created together with this world cup. Only set for a newly created world cup, they need to be added to the database alongside it.
    /// </summary>
    public List<Format_WorldCupQualifier> Qualifiers { get; private set; } = new List<Format_WorldCupQualifier>();

    public Format_WorldCup(TournamentData data) : base(data) { }
    public Format_WorldCup(int season) : base(TournamentType.WorldCup, season)
    {
        NumPlayersPerTeam = GetTeamSize();
        Name = "S" + season + " World Cup (" + NumPlayersPerTeam + "v" + NumPlayersPerTeam + ")";

        DetermineParticipants();
        InitBracket();
    }

    /// <summary>
    /// Returns the biggest team size where at least as many national teams as there are world cup spots have that many players.
    /// </summary>
    private static int GetTeamSize()
    {
        int teamSize = 1;
        while (Database.GetNationalTeams(minPlayers: teamSize + 1).Count >= NUM_PARTICIPATING_TEAMS) teamSize++;
        return teamSize;
    }

    #region Qualification

    /// <summary>
    /// Decides which teams qualify directly and creates the continental qualifiers for the remaining spots:
    /// <br/>1. The defending champion (if still eligible).
    /// <br/>2. All teams of continents with at most 2 eligible teams.
    /// <br/>3. Elo spots: all spots not reserved for a continent go to the best remaining teams by elo. If a continent is left with fewer than 2 teams, its remaining teams qualify and its unused slots become additional elo spots.
    /// <br/>4. Continents with more than 2 remaining teams play a qualifier for their 2 slots. Continents with exactly 2 remaining teams send both.
    /// </summary>
    private void DetermineParticipants()
    {
        List<Team> remaining = Database.GetNationalTeams(minPlayers: NumPlayersPerTeam);
        Teams = new List<Team>();

        // 1. Defending champion
        Country lastWinnerCountry = GetLastEditionCountry(rank: 0);
        Team lastWinner = remaining.FirstOrDefault(t => t.Country == lastWinnerCountry);
        if (lastWinner != null) QualifyDirectly(lastWinner, remaining, "Defending champion");
        else if (lastWinnerCountry != null) Debug.Log($"The defending world champion {lastWinnerCountry.Name} is not eligible for the {Name}.");

        // 2. Small continents
        foreach (IGrouping<string, Team> continent in remaining.GroupBy(t => t.Country.Continent).Where(g => g.Count() <= NUM_SLOTS_PER_CONTINENT).ToList())
        {
            int numContinentTeams = continent.Count();
            foreach (Team team in continent.ToList()) QualifyDirectly(team, remaining, numContinentTeams == 1 ? $"Only eligible team of {continent.Key}" : $"Only {numContinentTeams} eligible teams in {continent.Key}");
        }

        // 3. Elo spots
        List<string> qualifierContinents = remaining.Select(t => t.Country.Continent).Distinct().ToList();
        int numEloSpots = NUM_PARTICIPATING_TEAMS - Teams.Count - (qualifierContinents.Count * NUM_SLOTS_PER_CONTINENT);
        if (numEloSpots < 0) throw new System.Exception($"Not enough world cup spots for all continents ({numEloSpots} elo spots).");
        QualifyByElo(numEloSpots, remaining);

        // Continents that are left with too few teams don't need a qualifier, their unused slots become additional elo spots
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (string continent in qualifierContinents.ToList())
            {
                List<Team> continentTeams = remaining.Where(t => t.Country.Continent == continent).ToList();
                if (continentTeams.Count > NUM_SLOTS_PER_CONTINENT) continue;

                foreach (Team team in continentTeams) QualifyDirectly(team, remaining, continentTeams.Count == 1 ? $"Last remaining team of {continent}" : $"Last {continentTeams.Count} remaining teams of {continent}");
                qualifierContinents.Remove(continent);
                QualifyByElo(NUM_SLOTS_PER_CONTINENT - continentTeams.Count, remaining);
                changed = true;
            }
        }

        // 4. Continental qualifiers
        foreach (string continent in qualifierContinents)
        {
            List<Team> continentTeams = OrderByStrength(remaining.Where(t => t.Country.Continent == continent)).ToList();
            Format_WorldCupQualifier qualifier = new Format_WorldCupQualifier(Season, continent, NumPlayersPerTeam, continentTeams);
            Qualifiers.Add(qualifier);
            Debug.Log($"{qualifier.Name} with {continentTeams.Count} teams: {string.Join(", ", continentTeams.Select(t => t.Name))}.");
        }

        int numTotal = Teams.Count + Qualifiers.Count * NUM_SLOTS_PER_CONTINENT;
        if (numTotal != NUM_PARTICIPATING_TEAMS) Debug.LogWarning($"{Name} will have {numTotal}/{NUM_PARTICIPATING_TEAMS} teams.");
    }

    private void QualifyDirectly(Team team, List<Team> remaining, string label)
    {
        remaining.Remove(team);
        AddQualifiedTeam(team, label);
    }

    private void QualifyByElo(int amount, List<Team> remaining)
    {
        if (amount <= 0) return;
        foreach (Team team in OrderByStrength(remaining).Take(amount).ToList()) QualifyDirectly(team, remaining, $"Elo spot (#{team.GetWorldRank()} in team Elo)");
    }

    /// <summary>
    /// Adds a team to the participants with a label of how it qualified (shown in the participants tab). Seeding into groups happens when the tournament starts.
    /// </summary>
    public void AddQualifiedTeam(Team team, string label)
    {
        if (Teams.Contains(team)) throw new System.Exception($"{team.Name} is already qualified for the {Name}.");
        Teams.Add(team);
        SetQualificationLabel(team.Id, label);
        Debug.Log($"{team.Name} qualifies for the {Name}: {label}.");
    }

    /// <summary>
    /// Orders teams by team elo, with the average elo of their best players as tiebreaker.
    /// </summary>
    private IOrderedEnumerable<Team> OrderByStrength(IEnumerable<Team> teams) => teams.OrderByDescending(t => t.Elo).ThenByDescending(t => t.GetAveragePlayerElo(NumPlayersPerTeam));

    #endregion

    // World cups before the continental qualification only qualified teams by elo and did not store any labels
    public override string GetQualificationLabel(Team t) => base.GetQualificationLabel(t) ?? "Qualified by Elo";

    protected override Country ChooseLocation()
    {
        Country playoffLocation = GetLastEditionCountry(rank: 0) ?? MatchLocation.GetRandomLocation();
        GroupStageLocation = GetLastEditionCountry(rank: 1) ?? MatchLocation.GetRandomLocation(excluded: new[] { playoffLocation });
        return playoffLocation;
    }

    public override Country GetLocationForMatch(int quarter, int day)
    {
        int groupsStartDay = Database.ToAbsoluteDay(Season, START_QUARTER, START_DAY);
        int playoffsStartDay = groupsStartDay + (NUM_TEAMS_PER_GROUP - 1);
        bool isGroupStage = Database.ToAbsoluteDay(Season, quarter, day) < playoffsStartDay;
        return isGroupStage ? GroupStageLocation : Location;
    }

    public override void OnTournamentStart()
    {
        // Fallback if a qualifier didn't produce its teams in time: fill up with the best remaining eligible teams by elo
        if (Teams.Count < NUM_PARTICIPATING_TEAMS)
        {
            Debug.LogWarning($"{Name} only has {Teams.Count}/{NUM_PARTICIPATING_TEAMS} qualified teams when starting. Filling up by elo.");
            List<Team> remaining = Database.GetNationalTeams(minPlayers: NumPlayersPerTeam).Except(Teams).ToList();
            QualifyByElo(NUM_PARTICIPATING_TEAMS - Teams.Count, remaining);
        }

        // Seed into groups by current elo
        Teams = OrderByStrength(Teams).ToList();
        Seeder.PotSeedTeamsIntoGroups(Teams, Groups);
    }

    public void InitBracket()
    {
        // Create groups and matches based on team amount
        Groups = new List<TournamentGroup>();
        Matches = new List<Match>();

        CreateWorldCup16();
    }

    private void CreateWorldCup16()
    {
        int groupsStartDayAbsolute = Database.ToAbsoluteDay(Season, START_QUARTER, START_DAY);

        // Group phase (match index 0-23)
        // Winner and runner-up of the same group are put into opposite halves of the bracket (they can only meet again in the final)
        List<List<int>> groupTargets = Seeder.GetGroupStageBracketTargets(NUM_GROUPS, firstMatchIndex: 24);
        for(int i = 0; i < NUM_GROUPS; i++)
        {
            List<int> targetMatchIndices = groupTargets[i];

            // Create group
            TournamentGroup group = new TournamentGroup(this, "Group " + HelperFunctions.GetIndexLetter(i), groupSize: NUM_TEAMS_PER_GROUP, POINTS_FOR_WIN, POINTS_FOR_DRAW, POINTS_FOR_LOSS, groupsStartDayAbsolute, targetMatchIndices);
            Groups.Add(group);
        }

        // Quarters (match index 24-27)
        int quartersStartDayAbsolute = groupsStartDayAbsolute + (NUM_TEAMS_PER_GROUP - 1);
        int quartersQuarter = Database.ToRelativeQuarter(quartersStartDayAbsolute);
        int quartersDay = Database.ToRelativeDay(quartersStartDayAbsolute);
        for (int i = 0; i < 4; i++)
        {
            TeamMatch quarterfinal = new TeamMatch("Quarterfinal " + (i + 1), this, quartersQuarter, quartersDay, new MatchMode_Classic(GetBasicPointDistribution(NumPlayersPerTeam * 2), TeamPointDistribution), numTeams: 2, NumPlayersPerTeam);
            Matches.Add(quarterfinal);
        }

        // Semis (match index 28-29)
        int semisStartDayAbsolute = quartersStartDayAbsolute + 1;
        int semisQuarter = Database.ToRelativeQuarter(semisStartDayAbsolute);
        int semisDay = Database.ToRelativeDay(semisStartDayAbsolute);
        for (int i = 0; i < 2; i++)
        {
            TeamMatch semifinal = new TeamMatch("Semifinal " + (i + 1), this, semisQuarter, semisDay, new MatchMode_Classic(GetBasicPointDistribution(NumPlayersPerTeam * 2), TeamPointDistribution), numTeams: 2, NumPlayersPerTeam);
            Matches.Add(semifinal);
        }

        // Final day
        int finalsDayAbsolute = semisStartDayAbsolute + 1;
        int finalsQuarter = Database.ToRelativeQuarter(finalsDayAbsolute);
        int finalsDay = Database.ToRelativeDay(finalsDayAbsolute);

        // Match for place 3
        Matches.Add(new TeamMatch("Match for place 3", this, finalsQuarter, finalsDay, new MatchMode_Classic(GetBasicPointDistribution(NumPlayersPerTeam * 2), TeamPointDistribution), numTeams: 2, NumPlayersPerTeam));

        // Final
        Matches.Add(new TeamMatch("Final", this, finalsQuarter, finalsDay, new MatchMode_Classic(GetBasicPointDistribution(NumPlayersPerTeam * 2), TeamPointDistribution), numTeams: 2, NumPlayersPerTeam));

        InitMatchAdvancements();
    }

    private void InitMatchAdvancements()
    {
        int globalIndex = 24; // 0-23 are group matches

        // Quarters (match index 24-27)
        for (int i = 0; i < 4; i++) Matches[globalIndex++].SetTargetMatches(new List<int>() { 28 + (i / 2) }, new List<int>() { i % 2 });

        // Semis (match index 28-29)
        for (int i = 0; i < 2; i++) Matches[globalIndex++].SetTargetMatches(new List<int>() { 31, 30 }, new List<int>() { i % 2, i % 2 });
    }

    public override void DisplayTournament(UI_Base baseUI, GameObject Container)
    {
        DisplayAsGroupAndTableau(baseUI, Container);
    }

    public override string GetMatchDayTitle(int index)
    {
        return index switch
        {
            0 => "Group Stage Round 1",
            1 => "Group Stage Round 2",
            2 => "Group Stage Round 3",
            3 => "Quarters",
            4 => "Semifinals",
            5 => "Finals",
            _ => ""
        };
    }


    public override Dictionary<int, List<Player>> PlayerRanking => TeamRanking.ToDictionary(x => x.Key, x => GetTeamPlayers(x.Value.First()));
    public override Dictionary<int, List<Team>> TeamRanking
    {
        get
        {
            Dictionary<int, List<Team>> ranking = new Dictionary<int, List<Team>>();
            ranking.Add(0, new List<Team>() { ((TeamMatch)Matches[Matches.Count - 1]).GetTeamRanking()[0].Team });
            ranking.Add(1, new List<Team>() { ((TeamMatch)Matches[Matches.Count - 1]).GetTeamRanking()[1].Team });
            ranking.Add(2, new List<Team>() { ((TeamMatch)Matches[Matches.Count - 2]).GetTeamRanking()[0].Team });
            ranking.Add(3, new List<Team>() { ((TeamMatch)Matches[Matches.Count - 2]).GetTeamRanking()[1].Team });
            return ranking;
        }
    }

    /// <summary>
    /// Returns how far the given team got in this world cup (or its qualification) and its final rank (starting at 1, 0 if it has none).
    /// <br/>The result is null if the team had nothing to do with this world cup.
    /// </summary>
    public (string result, int rank) GetResult(Team team)
    {
        if (!Teams.Contains(team))
        {
            Format_WorldCupQualifier qualifier = Database.AllTournaments.OfType<Format_WorldCupQualifier>().FirstOrDefault(t => t.Season == Season && t.Teams.Contains(team));
            if (qualifier == null) return (null, 0);
            return (qualifier.IsDone ? "Not qualified" : "In qualification", 0);
        }
        if (!IsDone) return (Matches.Any(m => m.IsDone) ? "Ongoing" : "Qualified", 0);

        foreach ((int index, List<Team> teams) in TeamRanking)
        {
            if (teams.Contains(team)) return (index switch { 0 => "Winner", 1 => "2nd place", 2 => "3rd place", _ => "4th place" }, index + 1);
        }
        bool reachedPlayoffs = Matches.Any(m => m.Group == null && ((TeamMatch)m).IncludesTeam(team));
        return (reachedPlayoffs ? "Quarterfinals" : "Group stage", 0);
    }
}
