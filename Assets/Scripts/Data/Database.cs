using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>
/// Singleton class that acts as a central database that can be accessed from everywhere.
/// <br/>Provides logic to get readable data but does not change the data by itself in any way.
/// </summary>
public static class Database
{
    private static string BasePath = "Assets/Resources/Database/";
    private static string CountryDbPath = BasePath + "Countries.txt";

    private static int NextPlayerId;
    private static int NextTeamId;
    private static int NextMatchId;
    private static int NextTournamentId;
    private static int NextLeagueId;

    private static Dictionary<int, Country> Countries;
    private static Dictionary<int, Player> Players;
    private static Dictionary<int, Team> Teams;

    private static Dictionary<int, League> Leagues;
    private static Dictionary<int, Tournament> Tournaments;
    private static Dictionary<int, Match> Matches;
    private static List<Contract> Contracts; // All club contracts ever signed, including past ones
    private static Dictionary<int, List<Match>> MatchesByAbsoluteDay; // Index for fast lookup of the matches of a day

    public const int DAYS_PER_QUARTER = 15;
    public const int QUARTERS_PER_SEASON = 4;

    public static int Season;
    public static int Quarter;
    public static int Day;

    public static int ToAbsoluteDay(int season, int quarter, int day) => ((season - 1) * QUARTERS_PER_SEASON * DAYS_PER_QUARTER) + ((quarter - 1) * DAYS_PER_QUARTER) + (day - 1);
    public static int CurrentDayAbsolute => ToAbsoluteDay(Season, Quarter, Day);
    public static int ToRelativeSeason(int absoluteDay) => (absoluteDay / (QUARTERS_PER_SEASON * DAYS_PER_QUARTER)) + 1;
    public static int ToRelativeQuarter(int absoluteDay) => ((absoluteDay % (QUARTERS_PER_SEASON * DAYS_PER_QUARTER)) / DAYS_PER_QUARTER) + 1;
    public static int ToRelativeDay(int absoluteDay) => (absoluteDay % (DAYS_PER_QUARTER)) + 1;
    public static string GetDateString(int season, int quarter, int day) => GetQuarterName(quarter) + " " + day + ", Season " + season;

    #region Init

    public static void LoadData()
    {
        System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
        Countries = ReadCountries();

        SimulationData data = JsonUtilities.LoadData<SimulationData>("simulation_data");

        Season = data.CurrentSeason;
        Quarter = data.CurrentQuarter;
        Day = data.CurrentDay;
        Players = data.Players.Select(x => new Player(x)).ToDictionary(x => x.Id, x => x);
        Teams = data.Teams == null ? new Dictionary<int, Team>() : data.Teams.Select(x => new Team(x)).ToDictionary(x => x.Id, x => x);
        LoadContracts(data.Contracts);
        Leagues = data.Leagues.Select(x => new League(x)).ToDictionary(x => x.Id, x => x);
        Tournaments = data.Tournaments.Select(x => Tournament.LoadTournament(x)).ToDictionary(x => x.Id, x => x);
        Matches = data.Matches.Select(x => Match.LoadMatch(x)).ToDictionary(x => x.Id, x => x);
        MatchesByAbsoluteDay = new Dictionary<int, List<Match>>();
        MedalList = null;
        MedalsByType = null;
        foreach (Match m in Matches.Values) AddToDayIndex(m);

        NextPlayerId = Players.Count == 0 ? 1 :         Players.Values.Max(x => x.Id) + 1;
        NextTeamId = Teams.Count == 0 ? 1 :             Teams.Values.Max(x => x.Id) + 1;
        NextLeagueId = Leagues.Count == 0 ? 1 :         Leagues.Values.Max(x => x.Id) + 1;
        NextTournamentId = Tournaments.Count == 0 ? 1 : Tournaments.Values.Max(x => x.Id) + 1;
        NextMatchId = Matches.Count == 0 ? 1 :          Matches.Values.Max(x => x.Id) + 1;

        Debug.Log("Loaded simulation state at " + GetQuarterName(Quarter) + " " + Day + ", Season " + Season);

        // Call OnLoadingDone
        foreach (Match m in Matches.Values) m.OnLoadingDone();

        Debug.Log($"Loading the database took {stopwatch.ElapsedMilliseconds} ms in total (incl. reading the file and building all objects).");
    }

    #endregion

    #region Save

    public static void AddCountry(Country c) => Countries.Add(c.Id, c);
    public static void AddPlayer(Player p) => Players.Add(p.Id, p);
    public static void AddTeam(Team t) => Teams.Add(t.Id, t);
    public static void AddLeague(League l) => Leagues.Add(l.Id, l);
    public static void AddTournament(Tournament t) => Tournaments.Add(t.Id, t);
    public static void AddContract(Contract c) => Contracts.Add(c);
    public static void RemoveContract(Contract c) => Contracts.Remove(c);

    /// <summary>
    /// Loads all contracts and restores the current club of every player (and the current players of every club) from the contracts covering the current season.
    /// </summary>
    private static void LoadContracts(List<ContractData> data)
    {
        Contracts = data == null ? new List<Contract>() : data.Select(x => new Contract(x)).ToList();

        foreach (Contract contract in Contracts.Where(c => c.Covers(Season)))
        {
            if (contract.Player.CurrentContract != null) throw new System.Exception($"{contract.Player} has more than one contract covering season {Season}: {contract.Player.CurrentContract} and {contract}.");
            contract.Player.SetCurrentContract(contract);
            contract.Club.Players.Add(contract.Player);
        }
    }

    public static void AddMatch(Match m)
    {
        Matches.Add(m.Id, m);
        AddToDayIndex(m);
    }
    private static void AddToDayIndex(Match m)
    {
        int day = m.AbsoluteDay;
        if (!MatchesByAbsoluteDay.TryGetValue(day, out List<Match> matches))
        {
            matches = new List<Match>();
            MatchesByAbsoluteDay.Add(day, matches);
        }
        matches.Add(m);
    }

    #endregion

    #region Read

    public static Dictionary<int, Country> ReadCountries()
    {
        Dictionary<int, Country> countries = new Dictionary<int, Country>();
        int counter = 0;
        string line;

        System.IO.StreamReader file = new System.IO.StreamReader(CountryDbPath);
        while ((line = file.ReadLine()) != null)
        {
            if(counter > 0)
            {
                string[] fields = line.Split(';');

                int id = int.Parse(fields[0]);
                string name = fields[1];
                int population = int.Parse(fields[2]);
                string region = fields[3];
                string continent = fields[4];
                string fifaCode = fields[5];

                countries.Add(id, new Country(id, name, population, region, continent, fifaCode));

                if (!File.Exists("Assets/Resources/Icons/Flags/180x120/" + fifaCode + ".png")) Debug.LogWarning("No big (180x120) flag icon found for " + name + " (" + fifaCode + ")");
                if (!File.Exists("Assets/Resources/Icons/Flags/48x32/" + fifaCode + ".png")) Debug.LogWarning("No small (48x32) flag icon found for " + name + " (" + fifaCode + ")");
            }
            counter++;
        }

        file.Close();
        Debug.Log("Read " + countries.Count + " countries from database");
        return countries;
    }

    #endregion

    #region Id

    public static int GetNewPlayerId() => NextPlayerId++;
    public static int GetNewTeamId() => NextTeamId++;
    public static int GetNewMatchId() => NextMatchId++;
    public static int GetNewTournamentId() => NextTournamentId++;
    public static int GetNewLeagueId() => NextLeagueId++;

    #endregion

    #region Getters / Stats

    // Read full tables
    public static List<Country> AllCountries => Countries.Values.ToList();
    public static List<Player> AllPlayers => Players.Values.ToList();
    public static List<Player> ActivePlayers => Players.Values.Where(x => !x.IsRetired).ToList();
    public static List<Team> AllTeams => Teams.Values.ToList();
    public static List<League> AllLeagues => Leagues.Values.ToList();
    public static List<Tournament> AllTournaments => Tournaments.Values.ToList();
    public static List<Match> AllMatches => Matches.Values.ToList();
    public static List<Contract> AllContracts => Contracts.ToList();

    /// <summary>
    /// Returns all contracts the given player has ever had, oldest first.
    /// </summary>
    public static List<Contract> GetContracts(Player player) => Contracts.Where(c => c.Player == player).OrderBy(c => c.StartSeason).ToList();
    /// <summary>
    /// Returns all contracts the given club has ever signed, oldest first.
    /// </summary>
    public static List<Contract> GetContracts(Team club) => Contracts.Where(c => c.Club == club).OrderBy(c => c.StartSeason).ToList();
    /// <summary>
    /// Returns all players that were contracted to the given club in the given season.
    /// </summary>
    public static List<Player> GetClubPlayers(Team club, int season) => Contracts.Where(c => c.Club == club && c.Covers(season)).Select(c => c.Player).ToList();

    // Read single entries by id
    public static Country GetCountry(int id) => Countries[id];
    public static Player GetPlayer(int id) => Players[id];
    public static Team GetTeam(int id) => Teams[id];
    public static League GetLeague(int id) => Leagues[id];
    public static Tournament GetTournament(int id) => Tournaments[id];
    public static Match GetMatch(int id) => Matches[id];

    /// <summary>
    /// Returns all matches that take place on the given day (fast, uses an index).
    /// </summary>
    public static List<Match> GetMatchesOn(int season, int quarter, int day) => MatchesByAbsoluteDay.TryGetValue(ToAbsoluteDay(season, quarter, day), out List<Match> matches) ? new List<Match>(matches) : new List<Match>();
    public static List<Match> TodaysMatches => GetMatchesOn(Season, Quarter, Day);

    public static int LatestSeason => Leagues.Values.Max(x => x.Season);

    public static string GetQuarterName(int quarter)
    {
        if (quarter == 1) return "Spring";
        if (quarter == 2) return "Summer";
        if (quarter == 3) return "Autumn";
        if (quarter == 4) return "Winter";
        return "???";
    }

    public static Country GetCountry(string name) => Database.Countries.Values.First(x => x.Name == name);

    public static League GetLeague(TournamentType type, int season) => Leagues.Values.FirstOrDefault(x => x.LeagueType == type && x.Season == season);
    public static League GetCurrentLeague(TournamentType type) => GetLeague(type, Season);
    public static League CurrentGrandLeague => GetLeague(TournamentType.GrandLeague, Season);
    public static League CurrentChallengeLeague => GetLeague(TournamentType.ChallengeLeague, Season);
    public static League CurrentOpenLeague => GetLeague(TournamentType.OpenLeague, Season);

    public static List<Tournament> GetTournaments(int season) => Tournaments.Values.Where(x => x.Season == season).ToList();

    public static Team GetNationalTeam(Country c) => Teams.Values.FirstOrDefault(x => x.Country == c);
    public static List<Team> GetClubs() => Teams.Values.Where(x => x.IsClub).ToList();
    public static List<Team> GetNationalTeams(int minPlayers = 9999999) => Teams.Values.Where(x => x.IsCountryTeam && x.ActivePlayers.Count >= minPlayers).ToList();

    public static List<Player> GetPlayerEloRanking()
    {
        return ActivePlayers.OrderByDescending(x => x.Elo).ToList();
    }
    public static List<Team> GetNationalTeamEloRanking()
    {
        return Teams.Values.Where(x => x.IsCountryTeam && x.GetMatches().Count > 0).OrderByDescending(x => x.Elo).ThenByDescending(x => x.GetAveragePlayerElo()).ToList();
    }
    /// <summary>
    /// Returns all clubs ordered by elo, with the average elo of their players as tiebreaker (so clubs without matches are ranked too).
    /// </summary>
    public static List<Team> GetClubEloRanking()
    {
        return Teams.Values.Where(x => x.IsClub).OrderByDescending(x => x.Elo).ThenByDescending(x => x.GetAveragePlayerElo()).ToList();
    }

    /// <summary>
    /// Returns an ordered dictionary representing the country leaderboard of a given country based on elo rating.
    /// </summary>
    public static Dictionary<Player, int> GetCountryRanking(string country)
    {
        return ActivePlayers.Where(x => x.Country.Name == country).OrderByDescending(x => x.Elo).ToDictionary(x => x, x => x.Elo);
    }
    /// <summary>
    /// Returns an ordered dictionary representing the region leaderboard of a given region based on elo rating.
    /// </summary>
    public static Dictionary<Player, int> GetRegionPlayerRanking(string region)
    {
        return ActivePlayers.Where(x => x.Country.Region == region).OrderByDescending(x => x.Elo).ToDictionary(x => x, x => x.Elo);
    }
    /// <summary>
    /// Returns an ordered dictionary representing the region leaderboard of a given region based on elo rating.
    /// </summary>
    public static Dictionary<Player, int> GetContinentPlayerRanking(string continent)
    {
        return ActivePlayers.Where(x => x.Country.Continent == continent).OrderByDescending(x => x.Elo).ToDictionary(x => x, x => x.Elo);
    }

    /// <summary>
    /// Returns an ordered dictionary representing the region leaderboard of a given region based on elo rating for teams.
    /// </summary>
    public static Dictionary<Team, int> GetRegionTeamRanking(string region)
    {
        return Teams.Values.Where(x => x.IsCountryTeam && x.GetMatches().Count > 0 && x.Country.Region == region).OrderByDescending(x => x.Elo).ToDictionary(x => x, x => x.Elo);
    }
    /// <summary>
    /// Returns an ordered dictionary representing the region leaderboard of a given region based on elo rating for teams.
    /// </summary>
    public static Dictionary<Team, int> GetContinentTeamRanking(string continent)
    {
        return Teams.Values.Where(x => x.IsCountryTeam && x.GetMatches().Count > 0 && x.Country.Continent == continent).OrderByDescending(x => x.Elo).ToDictionary(x => x, x => x.Elo);
    }

    
    public static Dictionary<Country, List<Player>> GetPlayersByCountry() => Players.Values.GroupBy(x => x.Country).OrderByDescending(x => x.Count()).ToDictionary(x => x.Key, x => x.ToList());

    public static Dictionary<Player, int> GetTeamAppearances(Team team)
    {
        Dictionary<Player, int> appearances = new Dictionary<Player, int>();

        foreach(TeamMatch m in team.GetMatches().Where(x => x.IsDone))
        {
            if (m.IsWrapper) continue; // Its engagements are counted instead
            List<Player> players = m.GetTeamMembersOf(team);
            foreach (Player p in players) appearances.Increment(p);
        }

        return appearances;
    }

    /// <summary>
    /// Returns the x most played teams of a specific team, and returns the results as a Vector3 (x = wins, y = draws, z = losses)
    /// </summary>
    public static Dictionary<Team, Vector3Int> GetTeamRivals(Team team, int maxAmount = 5)
    {
        Dictionary<Team, Vector3Int> rivals = new Dictionary<Team, Vector3Int>();

        // Get all rivals
        foreach(TeamMatch m in team.GetMatches().Where(x => x.IsDone))
        {
            if (m.TeamParticipants.Count != 2 || m.IsWrapper) continue; // Rivalries only exist in 1v1 matches

            Team opponent = m.TeamParticipants.First(p => p.Team != team).Team;
            if (!rivals.ContainsKey(opponent)) rivals.Add(opponent, Vector3Int.zero);

            if (m.IsWinner(team)) rivals[opponent] += new Vector3Int(1, 0, 0);
            else if (m.IsDraw()) rivals[opponent] += new Vector3Int(0, 1, 0);
            else rivals[opponent] += new Vector3Int(0, 0, 1);
        }

        // Sort by amount of matches
        rivals = rivals.OrderByDescending(x => x.Value.x + x.Value.y + x.Value.z).ToDictionary(x => x.Key, x => x.Value);

        // Limit by maxAmount
        rivals = rivals.Take(maxAmount).ToDictionary(x => x.Key, x => x.Value);

        return rivals;
    }

    #endregion

    #region Medals

    private static List<MedalInfo> MedalList;
    /// <summary>
    /// All medals won so far. Always up to date, since accessing it adds the medals of newly finished competitions.
    /// </summary>
    private static List<MedalInfo> Medals
    {
        get
        {
            RefreshMedals();
            return MedalList;
        }
    }

    public static Dictionary<Team, Vector3Int> GetTeamMedalLeaderboard(TournamentType filter, bool clubs)
    {
        Dictionary<Team, Vector3Int> medals = new Dictionary<Team, Vector3Int>();

        // Aggregate
        foreach (MedalInfo info in Medals.Where(m => m.Team != null && m.Team.IsClub == clubs))
        {
            if (filter != TournamentType.None && info.TournamentType != filter) continue;

            if (!medals.ContainsKey(info.Team)) medals.Add(info.Team, Vector3Int.zero);
            if (info.Medal == Medal.Gold) medals[info.Team] += new Vector3Int(1, 0, 0);
            if (info.Medal == Medal.Silver) medals[info.Team] += new Vector3Int(0, 1, 0);
            if (info.Medal == Medal.Bronze) medals[info.Team] += new Vector3Int(0, 0, 1);
        }

        // Order
        medals = medals.OrderByDescending(x => 3 * x.Value.x + 2 * x.Value.y + x.Value.z).ThenByDescending(x => x.Value.x).ThenByDescending(x => x.Value.y).ThenByDescending(x => x.Value.z).ToDictionary(x => x.Key, x => x.Value);

        return medals;
    }

    public static Dictionary<Player, Vector3Int> GetPlayerMedalLeaderboard(TournamentType filter)
    {
        Dictionary<Player, Vector3Int> medals = new Dictionary<Player, Vector3Int>();

        // Aggregate
        foreach (MedalInfo info in Medals.Where(m => m.Player != null))
        {
            if (filter != TournamentType.None && info.TournamentType != filter) continue;

            if (!medals.ContainsKey(info.Player)) medals.Add(info.Player, Vector3Int.zero);
            if (info.Medal == Medal.Gold) medals[info.Player] += new Vector3Int(1, 0, 0);
            if (info.Medal == Medal.Silver) medals[info.Player] += new Vector3Int(0, 1, 0);
            if (info.Medal == Medal.Bronze) medals[info.Player] += new Vector3Int(0, 0, 1);
        }

        // Order
        medals = medals.OrderByDescending(x => 3 * x.Value.x + 2 * x.Value.y + x.Value.z).ThenByDescending(x => x.Value.x).ThenByDescending(x => x.Value.y).ThenByDescending(x => x.Value.z).ToDictionary(x => x.Key, x => x.Value);

        return medals;
    }

    public static List<MedalInfo> GetPlayerMedals(Player player) => Medals.Where(m => m.Player == player).ToList();
    /// <summary>
    /// All medals of a team as they are counted in the medal leaderboard. For nations this includes the ones won by their players in individual competitions.
    /// </summary>
    public static List<MedalInfo> GetTeamMedalInfos(Team team) => Medals.Where(m => m.Team == team).ToList();

    /// <summary>
    /// The order in which medal types are listed (e.g. in the player tooltip).
    /// </summary>
    private static readonly List<TournamentType> MedalTypeOrder = new List<TournamentType>() { TournamentType.GrandLeague, TournamentType.SeasonCup, TournamentType.WorldCup, TournamentType.BIGCup, TournamentType.BRCC };
    private static Dictionary<TournamentType, List<MedalInfo>> MedalsByType;
    private static HashSet<League> MedalProcessedLeagues;
    private static HashSet<Tournament> MedalProcessedTournaments;

    /// <summary>
    /// Adds the medals of all leagues and tournaments that have finished since the last refresh. Results of finished competitions never change, so each one is only processed once.
    /// </summary>
    public static void RefreshMedals()
    {
        if (MedalsByType == null)
        {
            MedalsByType = MedalTypeOrder.ToDictionary(t => t, t => new List<MedalInfo>());
            MedalProcessedLeagues = new HashSet<League>();
            MedalProcessedTournaments = new HashSet<Tournament>();
        }

        bool changed = false;

        // Grand League
        foreach (League league in Leagues.Values)
        {
            if (league.LeagueType != TournamentType.GrandLeague || league.Tournaments.Count == 0 || !league.IsDone) continue;
            if (!MedalProcessedLeagues.Add(league)) continue;

            GeneratePlayerMedalInfos(TournamentType.GrandLeague, "GL\nS" + league.Season, league.PlayerRanking);
            GenerateTeamMedalInfos(TournamentType.GrandLeague, "GL\nS" + league.Season, league.TeamRanking);
            changed = true;
        }

        // Tournaments
        foreach (Tournament tournament in Tournaments.Values)
        {
            if (!tournament.IsDone || !MedalsByType.ContainsKey(tournament.Format) || tournament.Format == TournamentType.GrandLeague) continue;
            if (!MedalProcessedTournaments.Add(tournament)) continue;

            string text = GetMedalPrefix(tournament.Format) + "\nS" + tournament.Season;
            GeneratePlayerMedalInfos(tournament.Format, text, tournament.PlayerRanking);
            GenerateTeamMedalInfos(tournament.Format, text, tournament.TeamRanking);
            changed = true;
        }

        if (changed || MedalList == null) MedalList = MedalTypeOrder.SelectMany(t => MedalsByType[t]).ToList();
    }

    private static string GetMedalPrefix(TournamentType type)
    {
        if (type == TournamentType.SeasonCup) return "SC";
        if (type == TournamentType.WorldCup) return "WC";
        if (type == TournamentType.BIGCup) return "BIG";
        if (type == TournamentType.BRCC) return "BRCC";
        throw new System.Exception("No medal prefix defined for " + type.ToString());
    }

    private static void GeneratePlayerMedalInfos(TournamentType type, string text, Dictionary<int, List<Player>> ranking)
    {
        List<MedalInfo> medals = MedalsByType[type];
        foreach (Player p in ranking[0]) medals.Add(new MedalInfo(p, Medal.Gold, type, text));
        foreach (Player p in ranking[1]) medals.Add(new MedalInfo(p, Medal.Silver, type, text));
        foreach (Player p in ranking[2]) medals.Add(new MedalInfo(p, Medal.Bronze, type, text));
    }

    private static void GenerateTeamMedalInfos(TournamentType type, string text, Dictionary<int, List<Team>> ranking)
    {
        List<MedalInfo> medals = MedalsByType[type];
        foreach (Team t in ranking[0]) medals.Add(new MedalInfo(t, Medal.Gold, type, text));
        foreach (Team t in ranking[1]) medals.Add(new MedalInfo(t, Medal.Silver, type, text));
        foreach (Team t in ranking[2]) medals.Add(new MedalInfo(t, Medal.Bronze, type, text));
    }

    /// <summary>
    /// Returns the amount of gold/silver/bronze medals a team has won in team tournaments only.
    /// </summary>
    public static Vector3Int GetTeamMedals(Team team)
    {
        Vector3Int medals = Vector3Int.zero;

        foreach (Tournament tournament in AllTournaments.Where(t => t.IsTeamTournament && t.IsDone))
        {
            Dictionary<int, List<Team>> teamRanking = tournament.TeamRanking;

            if (teamRanking[0].Contains(team)) medals += new Vector3Int(1, 0, 0);
            if (teamRanking[1].Contains(team)) medals += new Vector3Int(0, 1, 0);
            if (teamRanking[2].Contains(team)) medals += new Vector3Int(0, 0, 1);
        }

        return medals;
    }

    #endregion

    #region Debug / Log

    public static void ListCountriesByPlayerAmount()
    {
        string s = "Countries by amount of players:";
        int rank = 1;
        foreach(var x in GetPlayersByCountry())
        {
            s += "\n" + rank + ". " +  x.Key.Name + ": " + x.Value.Count;
            rank++;
        }
        Debug.Log(s);
    }

    #endregion
}
