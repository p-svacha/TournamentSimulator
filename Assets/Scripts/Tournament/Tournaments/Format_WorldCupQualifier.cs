using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Continental qualifier for the world cup: all remaining eligible national teams of a continent play a single round robin group spread across autumn.
/// <br/>The best teams of the group qualify for the world cup of the same season. Not a medal tournament.
/// </summary>
public class Format_WorldCupQualifier : Tournament
{
    public const int NUM_QUALIFIED_TEAMS = 2;

    private const int POINTS_FOR_WIN = 3;
    private const int POINTS_FOR_DRAW = 1;
    private const int POINTS_FOR_LOSS = 0;

    private const int QUARTER = 3; // Autumn

    public string Continent => Teams.First().Country.Continent;
    public TournamentGroup Group => Groups[0];

    public Format_WorldCupQualifier(TournamentData data) : base(data) { }

    /// <summary>
    /// Creates a qualifier with the given teams, which all need to be from the given continent. Teams are seeded in the given order.
    /// </summary>
    public Format_WorldCupQualifier(int season, string continent, int numPlayersPerTeam, List<Team> teams) : base(TournamentType.WorldCupQualifier, season)
    {
        if (teams.Count <= NUM_QUALIFIED_TEAMS) throw new System.Exception($"A world cup qualifier needs more than {NUM_QUALIFIED_TEAMS} teams (got {teams.Count}).");
        if (teams.Any(t => t.Country.Continent != continent)) throw new System.Exception($"All teams of the {continent} world cup qualifier need to be from {continent}.");

        NumPlayersPerTeam = numPlayersPerTeam;
        Name = $"S{season} {continent} World Cup Qualifier ({numPlayersPerTeam}v{numPlayersPerTeam})";
        Teams = new List<Team>(teams);

        Groups = new List<TournamentGroup>();
        Matches = new List<Match>();

        TournamentGroup group = new TournamentGroup(this, continent, teams.Count, POINTS_FOR_WIN, POINTS_FOR_DRAW, POINTS_FOR_LOSS, GetRoundDays(season, teams.Count), targetMatchIndices: new List<int>(), numAdvancements: NUM_QUALIFIED_TEAMS);
        Groups.Add(group);
        group.SetParticipants(Teams);

        // Each match takes place in a random country of the continent that is not one of the two participants
        List<Country> continentCountries = Database.AllCountries.Where(c => c.Continent == continent).ToList();
        foreach (TeamMatch match in Matches.Cast<TeamMatch>())
        {
            List<Country> participantCountries = match.TeamParticipants.Select(t => t.Team.Country).ToList();
            match.SetLocation(MatchLocation.GetRandomLocation(excluded: participantCountries, candidateCountries: continentCountries));
        }
    }

    /// <summary>
    /// Returns the absolute day of each round, spread evenly across autumn. With more rounds than days, some days have multiple rounds.
    /// </summary>
    private static List<int> GetRoundDays(int season, int numTeams)
    {
        int numRounds = TournamentGroup.GetNumRounds(numTeams);
        List<int> days = new List<int>();
        for (int i = 0; i < numRounds; i++)
        {
            int day = Mathf.FloorToInt((i + 0.5f) * Database.DAYS_PER_QUARTER / numRounds) + 1;
            days.Add(Database.ToAbsoluteDay(season, QUARTER, day));
        }
        return days;
    }

    protected override Country ChooseLocation() => null; // Location differs per match

    public override Country GetLocationForMatch(int quarter, int day) => null; // Set per match once the participants are known

    public override string GetMatchDayTitle(int index) => $"Matchday {index + 1}";

    public override string GetQualificationLabel(Team t) => "Seed " + (Teams.IndexOf(t) + 1);

    /// <summary>
    /// Returns the teams that qualified for the world cup. Only valid once the qualifier is done.
    /// </summary>
    public List<Team> GetQualifiedTeams() => Group.GetGroupLeaderboard().Take(NUM_QUALIFIED_TEAMS).Select(p => p.Team).ToList();

    protected override void OnTournamentDone()
    {
        Format_WorldCup worldCup = Database.AllTournaments.OfType<Format_WorldCup>().FirstOrDefault(t => t.Season == Season);
        if (worldCup == null)
        {
            Debug.LogWarning($"{Name} is done, but there is no world cup in season {Season}.");
            return;
        }
        List<Team> qualifiedTeams = GetQualifiedTeams();
        for (int i = 0; i < qualifiedTeams.Count; i++)
        {
            int rank = i + 1;
            worldCup.AddQualifiedTeam(qualifiedTeams[i], $"{HelperFunctions.GetOrdinal(rank)} in {Continent} Qualifier");
        }
    }

    public override Dictionary<int, List<Team>> TeamRanking
    {
        get
        {
            List<TournamentGroupParticipant> leaderboard = Group.GetGroupLeaderboard();
            Dictionary<int, List<Team>> ranking = new Dictionary<int, List<Team>>();
            for (int i = 0; i < leaderboard.Count; i++) ranking.Add(i, new List<Team>() { leaderboard[i].Team });
            return ranking;
        }
    }

    public override Dictionary<int, List<Player>> PlayerRanking => TeamRanking.ToDictionary(x => x.Key, x => GetTeamPlayers(x.Value.First()));

    public override void DisplayTournament(UI_Base baseUI, GameObject container)
    {
        HelperFunctions.SetRectTransformMargins(container.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f); // Reset container size to fit screen size
        RectTransform containerRect = container.GetComponent<RectTransform>();

        UI_TGroup groupDisplay = GameObject.Instantiate(ResourceManager.Instance.TournamentGroupPrefab, container.transform);
        groupDisplay.Init(baseUI, Group);

        // Center horizontally at the top. The group prefab is anchored bottom-left like in the world cup display.
        RectTransform groupRect = groupDisplay.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(groupRect);
        float margin = 20;
        float requiredHeight = groupRect.rect.height + 2 * margin;
        if (requiredHeight > containerRect.rect.height) containerRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, requiredHeight);
        groupRect.anchoredPosition = new Vector2((containerRect.rect.width - groupRect.rect.width) / 2f, containerRect.rect.height - groupRect.rect.height - margin);
    }
}
